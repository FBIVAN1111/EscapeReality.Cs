using System.Diagnostics;
using System.Runtime.InteropServices;
using System.IO;

namespace EscapeReality.Agent;

internal static class Telemetry
{
    [StructLayout(LayoutKind.Sequential)]
    private struct Memory {
        public uint Length, Load;
        public ulong Total, Available, Page, FreePage, Virtual, FreeVirtual, Extended;
    }
    [DllImport("kernel32.dll")]
    private static extern bool GlobalMemoryStatusEx(ref Memory status);

    public static async Task<object> ReadAsync()
    {
        var mem = new Memory { Length = (uint)Marshal.SizeOf<Memory>() };
        string ram = GlobalMemoryStatusEx(ref mem) ? $"RAM {mem.Load}%" : "RAM —";
        double? free=null;
        string gpu = "GPU —   VRAM —";
        try {
            using var p = Process.Start(new ProcessStartInfo(
                Path.Combine(Environment.SystemDirectory, "nvidia-smi.exe"),
                "--query-gpu=utilization.gpu,memory.used,memory.total --format=csv,noheader,nounits")
                { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true });
            if (p != null) {
                using var timeout = new CancellationTokenSource(1800);
                try {
                    var output = await p.StandardOutput.ReadToEndAsync(timeout.Token);
                    await p.WaitForExitAsync(timeout.Token);
                    var values = output.Split('\n')[0].Split(',', StringSplitOptions.TrimEntries);
                    if (values.Length == 3 && int.TryParse(values[0], out var load) &&
                        int.TryParse(values[1], out var used) && int.TryParse(values[2], out var total))
                    {
                        free=Math.Round((total-used)/1024.0,1);
                        gpu = $"GPU {load}%   VRAM {used/1024.0:F1}/{total/1024.0:F1} GiB";
                    }
                } catch (OperationCanceledException) { if (!p.HasExited) p.Kill(); }
            }
        } catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException or InvalidOperationException) { }
        return new { gpu, ram, free };
    }
}
