using System;
using System.Collections.Generic;

public sealed class EnvScope : IDisposable
{
    static readonly string[] Names = ["ER_AUTONOMY", "ER_PROFILE", "ER_ALLOW_DESTRUCTIVE", "ER_AUTONOMY_MINUTES"];
    readonly Dictionary<string, string?> _prior = new();

    public EnvScope()
    {
        foreach (var n in Names) { _prior[n] = Environment.GetEnvironmentVariable(n); Environment.SetEnvironmentVariable(n, null); }
    }
    public EnvScope Set(string name, string? value) { Environment.SetEnvironmentVariable(name, value); return this; }
    public void Dispose() { foreach (var kv in _prior) Environment.SetEnvironmentVariable(kv.Key, kv.Value); }
}