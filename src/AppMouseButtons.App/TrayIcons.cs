using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace AppMouseButtons.App;

/// <summary>Draws the tray icon (a mouse) at run time, so the repo needs no image files.</summary>
internal static class TrayIcons
{
    [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr handle);

    public static Icon Make(Color body)
    {
        var size = SystemInformation.SmallIconSize.Width;
        using var bmp = new Bitmap(size, size);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var w = size * 0.62f;
            var r = new RectangleF((size - w) / 2, 1, w, size - 2);
            using var path = new GraphicsPath();
            path.AddEllipse(r);
            using var brush = new SolidBrush(body);
            g.FillPath(brush, path);
            using var pen = new Pen(Color.White, Math.Max(1, size / 12f));
            var cx = r.Left + r.Width / 2;
            g.DrawLine(pen, cx, r.Top + 1, cx, r.Top + r.Height * 0.42f);
            g.DrawLine(pen, r.Left + 1, r.Top + r.Height * 0.42f, r.Right - 1, r.Top + r.Height * 0.42f);
        }
        var handle = bmp.GetHicon();
        try { return (Icon)Icon.FromHandle(handle).Clone(); }
        finally { DestroyIcon(handle); }
    }
}
