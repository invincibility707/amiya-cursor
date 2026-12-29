using System;
using System.Collections.Generic;
using System.Text.Encodings.Web;
using System.Text.Json;

/// Minimal System.Text.Json replacement for .NET Framework's JavaScriptSerializer.
static class JsonCompat
{
    static readonly JsonSerializerOptions Options = new JsonSerializerOptions
    {
        IncludeFields = true,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static string Serialize(object value) => JsonSerializer.Serialize(value, Options);

    public static T Deserialize<T>(string json) => JsonSerializer.Deserialize<T>(json, Options);

    public static Dictionary<string, object> DeserializeDict(string json)
    {
        using (var doc = JsonDocument.Parse(json))
            return doc.RootElement.ValueKind == JsonValueKind.Object ? ToDict(doc.RootElement) : null;
    }

    public static List<Dictionary<string, object>> DeserializeDictList(string json)
    {
        using (var doc = JsonDocument.Parse(json))
        {
            if (doc.RootElement.ValueKind != JsonValueKind.Array)
                throw new JsonException("Expected JSON array.");
            var list = new List<Dictionary<string, object>>();
            foreach (var item in doc.RootElement.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object)
                    throw new JsonException("Expected JSON object in array.");
                list.Add(ToDict(item));
            }
            return list;
        }
    }

    static Dictionary<string, object> ToDict(JsonElement element)
    {
        var d = new Dictionary<string, object>();
        foreach (var prop in element.EnumerateObject())
            d[prop.Name] = ToObject(prop.Value);
        return d;
    }

    static object ToObject(JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object: return ToDict(element);
            case JsonValueKind.Array:
            {
                var list = new List<object>();
                foreach (var item in element.EnumerateArray()) list.Add(ToObject(item));
                return list.ToArray();
            }
            case JsonValueKind.String: return element.GetString();
            case JsonValueKind.True: return true;
            case JsonValueKind.False: return false;
            case JsonValueKind.Null:
            case JsonValueKind.Undefined: return null;
            case JsonValueKind.Number:
                if (element.TryGetInt32(out int i)) return i;
                if (element.TryGetInt64(out long l)) return l;
                return element.GetDouble();
            default: return null;
        }
    }
}
