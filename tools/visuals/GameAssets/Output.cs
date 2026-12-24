using System.Text;
using System.Text.Json;
using System.Text.Encodings.Web;

namespace GameAssets;

internal static class Json
{
    public static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static void Write(string output, string name, object value) =>
        Output.Write(Path.Combine(output, name), Encoding.UTF8.GetBytes(JsonSerializer.Serialize(value, Options) + "\n"));
}

/// <summary>
/// Writes a file only when its content changes, through a temporary file moved into place: an image build reading
/// work/game-assets/ meanwhile sees the old file or the new one, never half of one.
/// </summary>
internal static class Output
{
    public static void Write(string path, byte[] content)
    {
        if (File.Exists(path) && File.ReadAllBytes(path).AsSpan().SequenceEqual(content))
        {
            return;
        }
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var temp = path + ".tmp";
        File.WriteAllBytes(temp, content);
        File.Move(temp, path, overwrite: true);
    }
}
