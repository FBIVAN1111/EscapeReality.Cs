using System.IO;
using System.Text.Json;

namespace EscapeReality.Agent;

public static class Audit
{
#if VERIFICATION
    public static string Dir {get;set;} = "";
#else
    public static string Dir =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EscapeReality", "artifacts");

#endif
    public static string Write(object entry, byte[]? png = null)
    {
        Directory.CreateDirectory(Dir);
        string ts = DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffffffZ");
        if (png is { Length: > 0 })
            File.WriteAllBytes(Path.Combine(Dir, ts + ".png"), png);
        File.AppendAllText(Path.Combine(Dir, "audit.jsonl"), JsonSerializer.Serialize(new { ts, entry }) + Environment.NewLine);
        return ts;
    }
}