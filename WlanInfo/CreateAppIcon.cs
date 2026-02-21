// One-time run to generate app.ico: dotnet run --project WlanInfo -- --write-icon
using System.Drawing;
using System.Runtime.InteropServices;

namespace WlanInfo;

internal static class CreateAppIcon
{
    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr hIcon);

    public static void WriteIfRequested(string[] args)
    {
        if (args.Length == 0 || args[0] != "--write-icon") return;
        // From bin/Debug/net8.0-windows/win-x64/ go up to project dir
        string path = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "app.ico");
        path = Path.GetFullPath(path);
        const int size = 32;
        using var bmp = new Bitmap(size, size);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            using var brush = new SolidBrush(Color.FromArgb(0, 120, 215));
            float cx = size / 2f, cy = size / 2f, r = 3f;
            g.FillEllipse(brush, cx - r, cy - r, r * 2, r * 2);
            for (int i = 0; i < 3; i++)
            {
                float radius = 6f + i * 6f;
                using var pen = new Pen(Color.FromArgb(0, 120, 215), 2.5f);
                g.DrawArc(pen, cx - radius, cy - radius - 4f, radius * 2, radius * 2, 225, 90);
            }
        }
        IntPtr hIcon = bmp.GetHicon();
        try
        {
            using (var ico = (Icon)Icon.FromHandle(hIcon).Clone())
            {
                using var fs = File.Create(path);
                ico.Save(fs);
            }
        }
        finally
        {
            DestroyIcon(hIcon);
        }
        Console.WriteLine("Written: " + path);
        Environment.Exit(0);
    }
}
