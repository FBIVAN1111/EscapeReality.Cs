using System.Runtime.InteropServices;
using System.Windows;

namespace EscapeReality.Cs;

public partial class App : System.Windows.Application
{
    [DllImport("user32.dll")]
    private static extern bool SetProcessDpiAwarenessContext(IntPtr dpiFlag);

    private static readonly IntPtr DpiAwarenessContextPerMonitorAwareV2 = new(-4);

    protected override void OnStartup(StartupEventArgs e)
    {
        if (!EscapeReality.Agent.MutexGuard.Acquire()) { Shutdown(); return; }

        SetProcessDpiAwarenessContext(DpiAwarenessContextPerMonitorAwareV2);
        base.OnStartup(e);
    }
}