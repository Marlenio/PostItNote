// MakeIcon.cs - genera "postit.ico" identica all'icona disegnata per la
// tray bar (quadrato giallo con angoli arrotondati, angolo piegato in
// basso a destra e due righe di "scrittura").
// Uso: csc MakeIcon.cs && MakeIcon.exe postit.ico
// Il file .ico va poi passato al compilatore dell'app con /win32icon:postit.ico
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;

static class MakeIcon
{
    static Bitmap Draw(int size)
    {
        var bmp = new Bitmap(size, size);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            float s = size;
            float m = s * 0.08f;      // margine
            float fold = s * 0.30f;   // dimensione dell'angolo piegato
            float r = s * 0.10f;      // raggio angoli arrotondati

            using (var body = new GraphicsPath())
            {
                body.AddLines(new[]
                {
                    new PointF(m + r, m),
                    new PointF(s - m - r, m),
                    new PointF(s - m, m + r),
                    new PointF(s - m, s - m - fold),
                    new PointF(s - m - fold, s - m),
                    new PointF(m, s - m),
                    new PointF(m, m + r),
                    new PointF(m + r, m),
                });
                body.CloseFigure();

                using (var yellow = new SolidBrush(Color.FromArgb(255, 224, 72)))
                    g.FillPath(yellow, body);

                using (var darker = new SolidBrush(Color.FromArgb(222, 186, 38)))
                    g.FillPolygon(darker, new[]
                    {
                        new PointF(s - m, s - m - fold),
                        new PointF(s - m - fold, s - m - fold),
                        new PointF(s - m - fold, s - m),
                    });

                using (var pen = new Pen(Color.FromArgb(170, 140, 20), Math.Max(1f, s / 16f)))
                {
                    float x1 = m + s * 0.20f;
                    float x2 = s - m - s * 0.14f;
                    g.DrawLine(pen, x1, m + s * 0.32f, x2, m + s * 0.32f);
                    g.DrawLine(pen, x1, m + s * 0.52f, x2, m + s * 0.52f);
                }
            }
        }
        return bmp;
    }

    // BITMAPINFOHEADER + pixel BGRA bottom-up + AND mask (tutta zero:
    // la trasparenza viene dal canale alpha)
    static byte[] Dib(Bitmap bmp)
    {
        int w = bmp.Width, h = bmp.Height;
        var ms = new MemoryStream();
        var bw = new BinaryWriter(ms);
        bw.Write((uint)40);                 // biSize
        bw.Write((int)w);                   // biWidth
        bw.Write((int)(h * 2));             // biHeight = XOR + AND
        bw.Write((ushort)1);                // biPlanes
        bw.Write((ushort)32);               // biBitCount
        bw.Write((uint)0);                  // biCompression = BI_RGB
        bw.Write((uint)0); bw.Write((uint)0);
        bw.Write((uint)0); bw.Write((uint)0);
        bw.Write((uint)0); bw.Write((uint)0);
        for (int y = h - 1; y >= 0; y--)    // bottom-up
            for (int x = 0; x < w; x++)
            {
                var c = bmp.GetPixel(x, y);
                bw.Write(c.B); bw.Write(c.G); bw.Write(c.R); bw.Write(c.A);
            }
        int maskRow = ((w + 31) / 32) * 4;  // AND mask: righe di zeri
        for (int i = 0; i < maskRow * h; i++) bw.Write((byte)0);
        bw.Flush();
        return ms.ToArray();
    }

    static void Main(string[] args)
    {
        string outPath = args.Length > 0 ? args[0] : "postit.ico";
        int[] sizes = { 16, 24, 32, 48, 64, 128, 256 };
        var images = new List<byte[]>();
        foreach (int s in sizes)
            using (var bmp = Draw(s))
                images.Add(Dib(bmp));

        var ms = new MemoryStream();
        var bw = new BinaryWriter(ms);
        bw.Write((ushort)0); bw.Write((ushort)1);            // tipo icona
        bw.Write((ushort)images.Count);
        int offset = 6 + 16 * images.Count;
        for (int i = 0; i < images.Count; i++)
        {
            int s = sizes[i];
            bw.Write((byte)(s >= 256 ? 0 : s));              // bWidth
            bw.Write((byte)(s >= 256 ? 0 : s));              // bHeight
            bw.Write((byte)0); bw.Write((byte)0);
            bw.Write((ushort)1); bw.Write((ushort)32);
            bw.Write((uint)images[i].Length);
            bw.Write((uint)offset);
            offset += images[i].Length;
        }
        foreach (var img in images) bw.Write(img);
        bw.Flush();
        File.WriteAllBytes(outPath, ms.ToArray());
        Console.WriteLine("scritto " + outPath + " (" + ms.Length + " byte, " + images.Count + " dimensioni)");
    }
}
