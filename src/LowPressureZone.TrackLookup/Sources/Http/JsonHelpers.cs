using System.Text.Json.Nodes;

namespace LowPressureZone.TrackLookup.Sources.Http;

internal static class JsonHelpers
{
    public static JsonNode? TryParse(string? text)
    {
        try { return string.IsNullOrWhiteSpace(text) ? null : JsonNode.Parse(text); }
        catch (System.Text.Json.JsonException) { return null; }     
    }

    public static string Str(this JsonNode? node, string key) =>
        node is JsonObject o && o[key] is JsonValue v && v.TryGetValue<string>(out var s) ? s : "";

    public static JsonNode? Child(this JsonNode? node, string key) => node is JsonObject o ? o[key] : null;

    public static IEnumerable<JsonNode> Items(this JsonNode? node) =>
        node is JsonArray a ? a.OfType<JsonNode>() : [];

    /// <summary>Every object anywhere inside the JSON, depth first.</summary>
    public static IEnumerable<JsonObject> Descendants(JsonNode? root)
    {
        var stack = new Stack<JsonNode?>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            switch (stack.Pop())
            {
                case JsonObject o:
                    yield return o;
                    foreach (var child in o.Select(kv => kv.Value).Reverse()) stack.Push(child);
                    break;
                case JsonArray a:
                    foreach (var child in a.Reverse()) stack.Push(child);
                    break;
            }
        }
    }

    /// <summary>Strings from a JSON value or an array of names ({"name": ..} objects or plain strings).</summary>
    public static IEnumerable<string> Names(JsonNode? node, params string[] keys)
    {
        foreach (var x in node.Items())
        {
            if (x is JsonValue v && v.TryGetValue<string>(out var s)) yield return s;
            else if (keys.Select(k => x.Str(k)).FirstOrDefault(t => t.Length > 0) is { } name) yield return name;
        }
    }
}
