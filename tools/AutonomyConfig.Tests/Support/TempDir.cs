using System;
using System.IO;
using IOPath = System.IO.Path;

public sealed class TempDir : IDisposable
{
    public string Path { get; } = IOPath.Combine(IOPath.GetTempPath(), "er-cfg-" + Guid.NewGuid().ToString("N"));
    public TempDir() => Directory.CreateDirectory(Path);
    public string File(string name = "config.json") => IOPath.Combine(Path, name);
    public void Dispose() { try { Directory.Delete(Path, true); } catch { } }
}