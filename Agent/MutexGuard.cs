using System.Threading;

namespace EscapeReality.Agent;

// Static single-instance guard. The static field keeps the Mutex alive for the
// process lifetime; the OS releases it on exit.
public static class MutexGuard
{
    const string Name = @"Local\EscapeReality.SingleInstance";
    static Mutex? _mutex;

    public static bool Acquire()
    {
        _mutex = new Mutex(true, Name, out var acquired);
        return acquired;
    }
}
