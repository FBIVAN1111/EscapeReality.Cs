using System.ComponentModel;
using System.Runtime.InteropServices;

namespace EscapeReality.Agent;

public static class Input
{
    private const uint InputMouse = 0, InputKeyboard = 1;
    private const uint LeftDown = 0x0002, LeftUp = 0x0004, RightDown = 0x0008, RightUp = 0x0010, Wheel = 0x0800;
    private const uint KeyUp = 0x0002, Unicode = 0x0004;

    [StructLayout(LayoutKind.Sequential)] public struct Point { public int X; public int Y; }
    [StructLayout(LayoutKind.Sequential)] private struct MouseInput { public int Dx, Dy; public uint MouseData, DwFlags, Time; public IntPtr Extra; }
    [StructLayout(LayoutKind.Sequential)] private struct KeyBdInput { public ushort Vk, Scan; public uint Flags, Time; public IntPtr Extra; }
    [StructLayout(LayoutKind.Explicit)] private struct InputUnion { [FieldOffset(0)] public MouseInput Mi; [FieldOffset(0)] public KeyBdInput Ki; }
    [StructLayout(LayoutKind.Sequential)] private struct InputRecord { public uint Type; public InputUnion U; }

    [DllImport("user32.dll")] public static extern bool GetCursorPos(out Point p);
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll", SetLastError = true)] private static extern uint SendInput(uint n, InputRecord[] p, int cb);

    private static void Send(params InputRecord[] seq)
    {
        if (seq.Length == 0) return;
        if (SendInput((uint)seq.Length, seq, Marshal.SizeOf<InputRecord>()) != (uint)seq.Length)
            throw new Win32Exception(Marshal.GetLastWin32Error());
    }

    private static InputRecord Mouse(uint flags, int data = 0) =>
        new() { Type = InputMouse, U = new InputUnion { Mi = new MouseInput { DwFlags = flags, MouseData = unchecked((uint)data) } } };

    public static void Move(int x, int y) => SetCursorPos(x, y);
    internal static void ClickHere(int x,int y){
        if(!GetCursorPos(out var p)||p.X!=x||p.Y!=y)throw new InvalidOperationException("Pointer moved.");
        Send(Mouse(LeftDown),Mouse(LeftUp));
    }
    public static void Click(int x, int y) { SetCursorPos(x, y); Send(Mouse(LeftDown), Mouse(LeftUp)); }
    public static void RightClick(int x, int y) { SetCursorPos(x, y); Send(Mouse(RightDown), Mouse(RightUp)); }
    public static void DoubleClick(int x, int y) { SetCursorPos(x, y); Send(Mouse(LeftDown), Mouse(LeftUp), Mouse(LeftDown), Mouse(LeftUp)); }
    public static void Scroll(int notches) => Send(Mouse(Wheel, notches * 120));

    public static void Drag(int x1, int y1, int x2, int y2)
    {
        int steps = Math.Clamp(Math.Max(Math.Abs(x2 - x1), Math.Abs(y2 - y1)) / 24, 4, 25);
        SetCursorPos(x1, y1);
        Send(Mouse(LeftDown));
        for (int s = 1; s <= steps; s++)
            SetCursorPos(x1 + (x2 - x1) * s / steps, y1 + (y2 - y1) * s / steps);
        Send(Mouse(LeftUp));
    }

    public static void TypeUnicode(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        var seq = new List<InputRecord>(text.Length * 2);
        foreach (char ch in text)
        {
            seq.Add(new InputRecord { Type = InputKeyboard, U = new InputUnion { Ki = new KeyBdInput { Scan = ch, Flags = Unicode } } });
            seq.Add(new InputRecord { Type = InputKeyboard, U = new InputUnion { Ki = new KeyBdInput { Scan = ch, Flags = Unicode | KeyUp } } });
        }
        Send(seq.ToArray());
    }

    private static readonly Dictionary<string, ushort> Vk = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ctrl"] = 0x11, ["control"] = 0x11, ["alt"] = 0x12, ["shift"] = 0x10, ["win"] = 0x5B,
        ["enter"] = 0x0D, ["tab"] = 0x09, ["esc"] = 0x1B, ["escape"] = 0x1B, ["space"] = 0x20,
        ["backspace"] = 0x08, ["delete"] = 0x2E, ["home"] = 0x24, ["end"] = 0x23,
        ["left"] = 0x25, ["up"] = 0x26, ["right"] = 0x27, ["down"] = 0x28,
        ["f1"] = 0x70, ["f2"] = 0x71, ["f3"] = 0x72, ["f4"] = 0x73, ["f5"] = 0x74
    };

    public static void Hotkey(string[] keys)
    {
        var codes = new List<ushort>();
        foreach (var k in keys)
        {
            string n = k.Trim().ToLowerInvariant();
            if (Vk.TryGetValue(n, out var c)) codes.Add(c);
            else if (n.Length == 1) codes.Add((ushort)char.ToUpperInvariant(n[0]));
        }
        if (codes.Count == 0) return;
        var seq = new List<InputRecord>();
        foreach (var c in codes) seq.Add(new InputRecord { Type = InputKeyboard, U = new InputUnion { Ki = new KeyBdInput { Vk = c } } });
        for (int i = codes.Count - 1; i >= 0; i--)
            seq.Add(new InputRecord { Type = InputKeyboard, U = new InputUnion { Ki = new KeyBdInput { Vk = codes[i], Flags = KeyUp } } });
        Send(seq.ToArray());
    }

    private static int _hits;
    public static bool CursorInCorner()
    {
        if (!GetCursorPos(out var p) || p.X < 0 || p.Y < 0 || p.X > 2 || p.Y > 2) { _hits = 0; return false; }
        return ++_hits >= 2;
    }
}