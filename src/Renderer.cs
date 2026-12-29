using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

/// A picture in memory that both the GPU copy and GDI+ can write to. Premultiplied, top row first.
sealed class Surface : IDisposable
{
    public readonly int w, h; public readonly IntPtr bits, dc; public readonly Bitmap bmp;
    readonly IntPtr dib, old;
    public Surface(int w, int h)
    {
        this.w = w; this.h = h; dc = Native.CreateCompatibleDC(IntPtr.Zero);
        var bi = new Native.BITMAPINFO { size = 40, w = w, h = -h, planes = 1, bpp = 32 };
        dib = Native.CreateDIBSection(dc, ref bi, 0, out bits, IntPtr.Zero, 0);
        if (dib == IntPtr.Zero) throw new InvalidOperationException("Windows could not make a picture of " + w + " x " + h);
        old = Native.SelectObject(dc, dib); bmp = new Bitmap(w, h, w * 4, PixelFormat.Format32bppPArgb, bits);
    }
    public unsafe void Clear() { var p = (uint*)bits; for (int i = 0; i < w * h; i++) p[i] = 0; }
    public void Dispose() { bmp.Dispose(); Native.SelectObject(dc, old); Native.DeleteObject(dib); Native.DeleteDC(dc); }
}

/// Draws the character with Direct3D 11, which every Windows 10 and 11 has. Without a graphics card it falls back to the processor.
sealed unsafe class Renderer
{
    static Renderer shared; static readonly object gate = new object();
    public static Renderer Shared { get { lock (gate) return shared ?? (shared = new Renderer()); } }
    public bool Software { get; private set; }
    public int TargetAllocations { get; private set; }

    static readonly byte[] ShaderSrc = LoadShaderSource();
    static readonly string ShaderHash = ComputeShortHash(ShaderSrc);

    IntPtr dev, ctx, vs, ps, psAmiya, cbU, cbP;
    sealed class Target { public int w, h; public IntPtr tex, rtv, staging; public long used; }
    readonly List<Target> targets = new List<Target>(); long clock;

    [StructLayout(LayoutKind.Sequential)] struct Tex2D { public int w, h, mips, array, format, sampleCount, sampleQuality, usage, bind, cpu, misc; }
    [StructLayout(LayoutKind.Sequential)] struct Buf { public int size, usage, bind, cpu, misc, stride; }
    [StructLayout(LayoutKind.Sequential)] struct Mapped { public IntPtr data; public int row, depth; }
    [StructLayout(LayoutKind.Sequential)] struct Viewport { public float x, y, w, h, min, max; }
    [StructLayout(LayoutKind.Sequential)] struct Box { public uint left, top, front, right, bottom, back; }

    [DllImport("d3d11.dll")] static extern int D3D11CreateDevice(IntPtr adapter, int type, IntPtr sw, uint flags, IntPtr levels, uint nLevels, uint sdk, out IntPtr dev, out int level, out IntPtr ctx);
    [DllImport("d3dcompiler_47.dll")] static extern int D3DCompile(byte[] src, IntPtr n, string name, IntPtr defines, IntPtr include, string entry, string target, uint f1, uint f2, out IntPtr code, out IntPtr errors);

    static void* Fn(IntPtr o, int i) => (*(void***)o)[i];
    static void Ok(int hr, string what) { if (hr < 0) throw new InvalidOperationException(what + " failed (0x" + hr.ToString("X8") + ")"); }
    static void Release(ref IntPtr p) { if (p != IntPtr.Zero) { Marshal.Release(p); p = IntPtr.Zero; } }

    static byte[] LoadShaderSource()
    {
        using (var r = Assembly.GetExecutingAssembly().GetManifestResourceStream("cat.hlsl"))
        using (var m = new MemoryStream()) { r.CopyTo(m); return m.ToArray(); }
    }
    static string ComputeShortHash(byte[] data)
    {
        byte[] h = SHA256.HashData(data);
        return BitConverter.ToString(h, 0, 8).Replace("-", "").ToLowerInvariant();
    }

    Renderer() { Create(); }
    void Create()
    {
        // 1 = graphics card, 5 = WARP, Windows' own software renderer
        int hr = D3D11CreateDevice(IntPtr.Zero, 1, IntPtr.Zero, 0x20, IntPtr.Zero, 0, 7, out dev, out _, out ctx);
        Software = hr < 0;
        if (hr < 0) Ok(D3D11CreateDevice(IntPtr.Zero, 5, IntPtr.Zero, 0x20, IntPtr.Zero, 0, 7, out dev, out _, out ctx), "Starting Direct3D 11");
        vs = MakeVertexShader("vs", "vs_4_0");
        cbU = Buffer(sizeof(Uniforms)); cbP = Buffer(sizeof(Prim) * 100);
    }
    void Reset()        // the graphics driver was updated or crashed: start over
    {
        foreach (var t in targets) Free(t);
        targets.Clear(); Release(ref cbU); Release(ref cbP); Release(ref vs); Release(ref ps); Release(ref psAmiya); Release(ref ctx); Release(ref dev); Create();
    }
    static IntPtr Ptr(IntPtr blob) => ((delegate* unmanaged[Stdcall]<IntPtr, IntPtr>)Fn(blob, 3))(blob);
    static IntPtr Size(IntPtr blob) => ((delegate* unmanaged[Stdcall]<IntPtr, IntPtr>)Fn(blob, 4))(blob);

    static byte[] CompileBytes(string entry, string target)
    {
        string cacheFile = null;
        try
        {
            cacheFile = Path.Combine(Path.GetTempPath(), $"amiya-dxbc-{ShaderHash}-{entry}.bin");
            if (File.Exists(cacheFile))
            {
                var cached = File.ReadAllBytes(cacheFile);
                if (cached.Length > 32) return cached;
            }
        }
        catch { cacheFile = null; }

        // f1 = 1 << 14 -> D3DCOMPILE_OPTIMIZATION_LEVEL0 (sub-second cold compile + DXBC disk cache)
        int hr = D3DCompile(ShaderSrc, (IntPtr)ShaderSrc.Length, "cat.hlsl", IntPtr.Zero, IntPtr.Zero, entry, target, 1 << 14, 0, out var code, out var err);
        if (hr < 0)
        {
            string msg = err == IntPtr.Zero ? hr.ToString("X8") : Marshal.PtrToStringAnsi(Ptr(err));
            Release(ref err);
            throw new InvalidOperationException("Shader(" + entry + "): " + msg);
        }
        Release(ref err);
        try
        {
            int len = (int)Size(code);
            var bytes = new byte[len];
            Marshal.Copy(Ptr(code), bytes, 0, len);
            if (cacheFile != null)
            {
                try
                {
                    string tmp = cacheFile + "." + Environment.ProcessId + ".tmp";
                    File.WriteAllBytes(tmp, bytes);
                    File.Move(tmp, cacheFile, true);
                }
                catch { }
            }
            return bytes;
        }
        finally { Release(ref code); }
    }

    IntPtr MakeVertexShader(string entry, string target)
    {
        var bytes = CompileBytes(entry, target); IntPtr s;
        fixed (byte* p = bytes)
            Ok(((delegate* unmanaged[Stdcall]<IntPtr, byte*, IntPtr, IntPtr, IntPtr*, int>)Fn(dev, 12))(dev, p, (IntPtr)bytes.Length, IntPtr.Zero, &s), "Vertex shader");
        return s;
    }
    IntPtr MakePixelShader(string entry, string target)
    {
        var bytes = CompileBytes(entry, target); IntPtr s;
        fixed (byte* p = bytes)
            Ok(((delegate* unmanaged[Stdcall]<IntPtr, byte*, IntPtr, IntPtr, IntPtr*, int>)Fn(dev, 15))(dev, p, (IntPtr)bytes.Length, IntPtr.Zero, &s), "Pixel shader");
        return s;
    }
    IntPtr PixelShaderFor(bool amiya)
    {
        if (amiya) { if (psAmiya == IntPtr.Zero) psAmiya = MakePixelShader("fsAmiya", "ps_4_0"); return psAmiya; }
        if (ps == IntPtr.Zero) ps = MakePixelShader("fs", "ps_4_0");
        return ps;
    }

    IntPtr Buffer(int size)
    {
        var d = new Buf { size = (size + 15) / 16 * 16, bind = 4 }; IntPtr p;
        Ok(((delegate* unmanaged[Stdcall]<IntPtr, Buf*, IntPtr, IntPtr*, int>)Fn(dev, 3))(dev, &d, IntPtr.Zero, &p), "Buffer"); return p;
    }
    static int Bucket(int n) => Math.Max(64, (n + 63) & ~63);
    static void Free(Target t) { Release(ref t.rtv); Release(ref t.tex); Release(ref t.staging); }
    Target For(int w, int h)
    {
        int bw = Bucket(w), bh = Bucket(h);
        Target best = null;
        foreach (var x in targets)
        {
            if (x.w >= bw && x.h >= bh && x.w <= bw + 128 && x.h <= bh + 128)
            {
                if (best == null || (long)x.w * x.h < (long)best.w * best.h) best = x;
            }
        }
        var t = best;
        if (t == null)
        {
            if (targets.Count >= 8) { targets.Sort((a, b) => a.used.CompareTo(b.used)); Free(targets[0]); targets.RemoveAt(0); }
            t = new Target { w = bw, h = bh }; IntPtr p;
            var make = (delegate* unmanaged[Stdcall]<IntPtr, Tex2D*, IntPtr, IntPtr*, int>)Fn(dev, 5);
            var d = new Tex2D { w = bw, h = bh, mips = 1, array = 1, format = 87, sampleCount = 1, bind = 0x20 };       // BGRA, render target
            Ok(make(dev, &d, IntPtr.Zero, &p), "Texture"); t.tex = p;
            d.usage = 3; d.bind = 0; d.cpu = 0x20000;                                                                   // staging, readable
            Ok(make(dev, &d, IntPtr.Zero, &p), "Readback texture"); t.staging = p;
            Ok(((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, IntPtr*, int>)Fn(dev, 9))(dev, t.tex, IntPtr.Zero, &p), "Render target"); t.rtv = p;
            targets.Add(t);
            TargetAllocations++;
        }
        t.used = ++clock; return t;
    }

    /// Fills the surface with one frame (optionally only the top-left [drawW x drawH] sub-region). `ox`, `oy` is the canvas point at the bottom left corner.
    public void Draw(RigFrame f, Surface to, float scale, float ox = 0, float oy = 0, int drawW = 0, int drawH = 0)
    {
        int aw = Math.Max(1, drawW > 0 ? Math.Min(drawW, to.w) : to.w);
        int ah = Math.Max(1, drawH > 0 ? Math.Min(drawH, to.h) : to.h);
        lock (this)
        {
            if (!Try(f, to, scale, ox, oy, aw, ah)) { Reset(); if (!Try(f, to, scale, ox, oy, aw, ah)) throw new InvalidOperationException("The graphics driver stopped responding"); }
        }
    }
    bool Try(RigFrame f, Surface to, float scale, float ox, float oy, int aw, int ah)
    {
        var u = f.u; int n = Math.Min(100, f.prims.Count);
        u.view.x = scale; u.view.y = ah; u.view.z = n; u.headC.x -= ox; u.headC.y -= oy;
        Prim* pr = stackalloc Prim[100];
        for (int i = 0; i < n; i++)
        {
            var q = f.prims[i];
            q.a.x -= ox; q.a.y -= oy; q.b.x -= ox; q.b.y -= oy; q.sh.x -= ox; q.sh.y -= oy; q.sh.z -= ox; q.sh.w -= oy; pr[i] = q;
        }
        Target t; IntPtr activePs;
        try { t = For(aw, ah); activePs = PixelShaderFor(u.p3.z > 5.5f); } catch (InvalidOperationException) { return false; }
        var update = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, IntPtr, void*, uint, uint, void>)Fn(ctx, 48);
        update(ctx, cbU, 0, IntPtr.Zero, &u, 0, 0); update(ctx, cbP, 0, IntPtr.Zero, pr, 0, 0);
        IntPtr rtv = t.rtv; IntPtr* cbs = stackalloc IntPtr[2]; cbs[0] = cbU; cbs[1] = cbP;
        var v = new Viewport { x = 0, y = 0, w = aw, h = ah, min = 0, max = 1 };
        ((delegate* unmanaged[Stdcall]<IntPtr, uint, IntPtr*, IntPtr, void>)Fn(ctx, 33))(ctx, 1, &rtv, IntPtr.Zero);
        ((delegate* unmanaged[Stdcall]<IntPtr, uint, Viewport*, void>)Fn(ctx, 44))(ctx, 1, &v);
        ((delegate* unmanaged[Stdcall]<IntPtr, int, void>)Fn(ctx, 24))(ctx, 4);
        ((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, uint, void>)Fn(ctx, 11))(ctx, vs, IntPtr.Zero, 0);
        ((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, uint, void>)Fn(ctx, 9))(ctx, activePs, IntPtr.Zero, 0);
        ((delegate* unmanaged[Stdcall]<IntPtr, uint, uint, IntPtr*, void>)Fn(ctx, 16))(ctx, 0, 2, cbs);
        ((delegate* unmanaged[Stdcall]<IntPtr, uint, uint, void>)Fn(ctx, 13))(ctx, 3, 0);
        var box = new Box { left = 0, top = 0, front = 0, right = (uint)aw, bottom = (uint)ah, back = 1 };
        ((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, uint, uint, uint, IntPtr, uint, Box*, void>)Fn(ctx, 46))(ctx, t.staging, 0, 0, 0, 0, t.tex, 0, &box);
        Mapped m;
        if (((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, int, uint, Mapped*, int>)Fn(ctx, 14))(ctx, t.staging, 0, 1, 0, &m) < 0) return false;
        long rowBytes = (long)aw * 4;
        for (int y = 0; y < ah; y++) System.Buffer.MemoryCopy((byte*)m.data + y * m.row, (byte*)to.bits + y * to.w * 4, rowBytes, rowBytes);
        ((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, void>)Fn(ctx, 15))(ctx, t.staging, 0);
        return true;
    }
}
