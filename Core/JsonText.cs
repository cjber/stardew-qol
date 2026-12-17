using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace StardewQol.Core;

/// <summary>Reads the lenient JSON SMAPI accepts: comments and trailing commas.</summary>
internal static class JsonText
{
    private static readonly JsonLoadSettings Settings = new()
    {
        CommentHandling = CommentHandling.Ignore,
        DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Replace,
    };

    public static JObject ParseObject(string json)
    {
        using var reader = new JsonTextReader(new System.IO.StringReader(json));
        return JObject.Load(reader, Settings);
    }
}
