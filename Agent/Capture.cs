using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace EscapeReality.Agent;

public static class Capture
{
    public sealed record Display(string Name, Rectangle Bounds, bool Primary)
    {
        public void Verify()
        {
            if (!Displays().Contains(this)) throw new InvalidOperationException("Display layout changed. Refresh displays before running.");
        }
    }
    public static Display[] Displays() => Screen.AllScreens.OrderByDescending(s => s.Primary)
        .Select(s => new Display(s.DeviceName,s.Bounds,s.Primary)).ToArray();

    public static (byte[] Png, int Sw, int Sh, int Tw, int Th) ScreenPng(Display display, int targetWidth = 960)
    {
        display.Verify();
        var bounds = display.Bounds;
        int sw = Math.Max(1, bounds.Width);
        int sh = Math.Max(1, bounds.Height);
        int tw = Math.Max(1, targetWidth);
        int th = Math.Max(1, (int)Math.Round(tw * (sh / (double)sw)));

        using var full = new Bitmap(sw, sh, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(full))
            g.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size, CopyPixelOperation.SourceCopy);

        using var thumb = new Bitmap(full, new Size(tw, th));
        using var ms = new MemoryStream();
        thumb.Save(ms, ImageFormat.Png);
        return (ms.ToArray(), sw, sh, tw, th);
    }
}