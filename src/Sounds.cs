using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

/// Short sounds for what the cat does. Built-in files live inside the .exe; custom voices live in Store.Folder.
static class Sounds
{
    static string Voice(Animal n) => n == Animal.fatBunny ? "voice-amiya" : "voice-" + n;
    public static readonly string[] Names = new[] { "tap", "tap2", "roll", "purr", "fall" }.Concat(Enum.GetValues(typeof(Animal)).Cast<Animal>().Select(Voice)).ToArray();
    static string Name(Act a, Animal n)
    {
        switch (a)
        {
            case Act.leftPaw: case Act.bothPaws: return "tap";
            case Act.rightPaw: return "tap2";
            case Act.roll: case Act.purr: case Act.fall: return a.ToString();
            case Act.meow: return Voice(n);
            default: return null;
        }
    }
    [StructLayout(LayoutKind.Sequential, Pack = 2)] struct Format { public ushort tag, channels; public uint rate, bytes; public ushort align, bits, extra; }
    [StructLayout(LayoutKind.Sequential)] struct Header { public IntPtr data; public uint length, recorded; public IntPtr user; public uint flags, loops; public IntPtr next, reserved; }
    [DllImport("winmm.dll")] static extern int waveOutOpen(out IntPtr h, int device, ref Format f, IntPtr cb, IntPtr inst, int flags);
    [DllImport("winmm.dll")] static extern int waveOutPrepareHeader(IntPtr h, IntPtr hdr, int size);
    [DllImport("winmm.dll")] static extern int waveOutUnprepareHeader(IntPtr h, IntPtr hdr, int size);
    [DllImport("winmm.dll")] static extern int waveOutWrite(IntPtr h, IntPtr hdr, int size);
    [DllImport("winmm.dll")] static extern int waveOutReset(IntPtr h);
    [DllImport("winmm.dll")] static extern int waveOutClose(IntPtr h);

    sealed class Wave { public Format f; public short[] samples; }
    static readonly Dictionary<string, Wave> cache = new Dictionary<string, Wave>();
    static readonly Dictionary<string, Wave> fileCache = new Dictionary<string, Wave>();
    static readonly Dictionary<string, DateTime> began = new Dictionary<string, DateTime>();
    static int playing;
    const long MaxCustomBytes = 5L * 1024 * 1024;

    static bool TryParseWav(Stream stream, out Wave wave, out string error)
    {
        wave = null; error = null;
        try
        {
            using (var r = new BinaryReader(stream, Encoding.ASCII, leaveOpen: true))
            {
                if (stream.Length < 44) { error = Lang.L("voice.bad"); return false; }
                string riff = new string(r.ReadChars(4));
                r.ReadInt32();
                string fmtId = new string(r.ReadChars(4));
                if (riff != "RIFF" || fmtId != "WAVE") { error = Lang.L("voice.bad"); return false; }

                bool hasFmt = false;
                var w = new Wave();
                while (stream.Position + 8 <= stream.Length)
                {
                    string id = new string(r.ReadChars(4));
                    int size = r.ReadInt32();
                    if (size < 0 || stream.Position + size > stream.Length) { error = Lang.L("voice.bad"); return false; }
                    if (id == "fmt ")
                    {
                        if (size < 16) { error = Lang.L("voice.bad"); return false; }
                        w.f = new Format
                        {
                            tag = r.ReadUInt16(),
                            channels = r.ReadUInt16(),
                            rate = r.ReadUInt32(),
                            bytes = r.ReadUInt32(),
                            align = r.ReadUInt16(),
                            bits = r.ReadUInt16(),
                        };
                        if (size > 16) r.ReadBytes(size - 16);
                        hasFmt = true;
                    }
                    else if (id == "data")
                    {
                        var b = r.ReadBytes(size);
                        w.samples = new short[b.Length / 2];
                        Buffer.BlockCopy(b, 0, w.samples, 0, w.samples.Length * 2);
                    }
                    else
                    {
                        stream.Position += size;
                    }
                    if ((size & 1) != 0 && stream.Position < stream.Length) stream.Position++;
                    if (hasFmt && w.samples != null) break;
                }
                if (!hasFmt || w.samples == null || w.f.tag != 1 || w.f.bits != 16 || w.f.channels < 1 || w.f.channels > 2 || w.f.rate < 8000 || w.f.rate > 192000 || w.samples.Length < 1000)
                {
                    error = Lang.L("voice.bad");
                    return false;
                }
                wave = w;
                return true;
            }
        }
        catch (Exception e) when (e is IOException || e is EndOfStreamException || e is UnauthorizedAccessException)
        {
            error = Lang.L("voice.bad");
            return false;
        }
    }

    /// Validates an external .wav file: <= 5 MB, RIFF/WAVE, 16-bit PCM, 1-2 channels, valid sample rate, >= 1000 samples.
    public static bool ValidateWav(string path, out string error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) { error = Lang.L("voice.bad"); return false; }
        try
        {
            var info = new FileInfo(path);
            if (info.Length > MaxCustomBytes) { error = Lang.L("voice.tooLarge"); return false; }
            using (var fs = File.OpenRead(path)) return TryParseWav(fs, out _, out error);
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            error = Lang.L("voice.bad");
            return false;
        }
    }

    static Wave Load(string n)
    {
        lock (cache)
        {
            if (cache.TryGetValue(n, out var hit)) return hit;
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(n + ".wav") ?? throw new FileNotFoundException(n))
            {
                if (!TryParseWav(s, out var w, out _)) throw new IOException("Invalid embedded sound: " + n);
                return cache[n] = w;
            }
        }
    }

    static Wave LoadFile(string path)
    {
        try
        {
            if (!File.Exists(path)) return null;
            var info = new FileInfo(path);
            if (info.Length > MaxCustomBytes) return null;
            string key = path + "|" + info.LastWriteTimeUtc.Ticks;
            lock (fileCache)
            {
                if (fileCache.TryGetValue(key, out var hit)) return hit;
                if (fileCache.Count > 24) fileCache.Clear();
                using (var fs = File.OpenRead(path))
                    if (TryParseWav(fs, out var w, out _)) return fileCache[key] = w;
                return null;
            }
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return null; }
    }

    public static void Play(Act a, Style style, double volume)
    {
        if (a == Act.meow && style != null && !string.IsNullOrWhiteSpace(style.voiceFile))
        {
            string full = Path.Combine(Store.Folder, Path.GetFileName(style.voiceFile));
            var custom = LoadFile(full);
            if (custom != null)
            {
                Queue("file:" + style.voiceFile, () => custom, volume, throttle: true);
                return;
            }
        }
        Play(a, style != null ? style.animal : Animal.fatBunny, volume);
    }

    public static void Play(Act a, Animal animal, double volume)
    {
        var n = Name(a, animal); if (n == null) return;
        Queue(n, () => Load(n), volume, throttle: !n.StartsWith("tap"));
    }

    static void Queue(string key, Func<Wave> getWave, double volume, bool throttle)
    {
        lock (began)    // holding a volume key must not stutter
        {
            if (throttle && began.TryGetValue(key, out var t) && (DateTime.UtcNow - t).TotalSeconds < 0.45) return;
            if (playing >= 6) return;
            began[key] = DateTime.UtcNow; playing++;
        }
        ThreadPool.QueueUserWorkItem(_ => { try { var w = getWave(); if (w != null) Out(w, volume); } catch (IOException) { } finally { lock (began) playing--; } });      // waking the speakers must never stall the cat
    }

    static bool Out(Wave w, double volume)
    {
        var f = w.f; var s = Array.ConvertAll(w.samples, x => (short)(x * volume));
        if (waveOutOpen(out var h, -1, ref f, IntPtr.Zero, IntPtr.Zero, 0) != 0) return false;      // no speakers
        var pin = GCHandle.Alloc(s, GCHandleType.Pinned); int size = Marshal.SizeOf(typeof(Header)); var hdr = Marshal.AllocHGlobal(size);
        try
        {
            Marshal.StructureToPtr(new Header { data = pin.AddrOfPinnedObject(), length = (uint)s.Length * 2 }, hdr, false);
            if (waveOutPrepareHeader(h, hdr, size) != 0 || waveOutWrite(h, hdr, size) != 0) return false;
            var end = DateTime.UtcNow.AddSeconds((double)s.Length / f.channels / f.rate + 2);
            while ((((Header)Marshal.PtrToStructure(hdr, typeof(Header))).flags & 1) == 0 && DateTime.UtcNow < end) Thread.Sleep(15);
            return true;
        }
        finally { waveOutReset(h); waveOutUnprepareHeader(h, hdr, size); waveOutClose(h); pin.Free(); Marshal.FreeHGlobal(hdr); }
    }
    /// For the tests: the sounds that are missing or empty.
    public static string[] Broken() => Names.Where(n => { try { var w = Load(n); return w.samples.Length < 1000 || w.f.bits != 16; } catch (IOException) { return true; } }).ToArray();
}
