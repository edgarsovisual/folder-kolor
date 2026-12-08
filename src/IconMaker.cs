using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace FolderKolor
{
    /// <summary>Dibuja los iconos de carpeta (diseño propio) y los guarda como .ico.</summary>
    static class IconMaker
    {
        static readonly int[] Sizes = { 16, 20, 24, 32, 40, 48, 64, 96, 128, 256 };

        public static void ExportAll(string dir)
        {
            Directory.CreateDirectory(dir);
            foreach (KolorColor c in Palette.All)
                WriteIco(Path.Combine(dir, c.Id + ".ico"), c.Value, null);
            WriteIco(Path.Combine(dir, "app.ico"), Color.FromArgb(84, 110, 122), AppStripes());
        }

        /// <summary>Logos PNG que exige el paquete MSIX.</summary>
        public static void ExportPackageAssets(string dir)
        {
            Directory.CreateDirectory(dir);
            SavePng(Path.Combine(dir, "StoreLogo.png"), 50);
            SavePng(Path.Combine(dir, "Square44x44Logo.png"), 44);
            SavePng(Path.Combine(dir, "Square150x150Logo.png"), 150);
        }

        static void SavePng(string path, int size)
        {
            using (Bitmap b = RenderApp(size)) b.Save(path, ImageFormat.Png);
        }

        /// <summary>Devuelve la ruta del icono instalado, creándolo si falta.</summary>
        public static string EnsureIcon(KolorColor c)
        {
            string path = AppPaths.IconFor(c.Id);
            if (!File.Exists(path))
            {
                Directory.CreateDirectory(AppPaths.IconsDir);
                WriteIco(path, c.Value, null);
            }
            return path;
        }

        static Color[] AppStripes()
        {
            return new Color[] { Palette.All[0].Value, Palette.All[1].Value, Palette.All[2].Value,
                                 Palette.All[3].Value, Palette.All[4].Value };
        }

        public static Bitmap RenderApp(int size) { return Render(Color.FromArgb(84, 110, 122), size, AppStripes()); }

        public static Bitmap Render(Color main, int size) { return Render(main, size, null); }

        static Bitmap Render(Color main, int size, Color[] stripes)
        {
            Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.Clear(Color.Transparent);

                float k = size / 256f;
                g.ScaleTransform(k, k);
                bool small = size <= 24;
                float onePx = 1f / k;

                Color edge = Color.FromArgb(small ? 150 : 90, Shade(main, -0.45f));

                // Panel trasero con pestaña
                using (GraphicsPath back = BackPath())
                {
                    using (SolidBrush b = new SolidBrush(Shade(main, -0.22f))) g.FillPath(b, back);
                    using (Pen p = new Pen(edge, onePx)) g.DrawPath(p, back);
                }

                // Hoja de papel asomando
                if (!small)
                    using (GraphicsPath paper = RoundRect(36, 64, 184, 60, 6))
                    using (SolidBrush pb = new SolidBrush(Color.FromArgb(248, 250, 250, 250)))
                        g.FillPath(pb, paper);

                // Panel frontal
                using (GraphicsPath front = RoundRect(16, 86, 224, 130, 14))
                {
                    if (stripes == null)
                    {
                        using (LinearGradientBrush fb = new LinearGradientBrush(
                                   new RectangleF(16, 84, 224, 134), Shade(main, 0.16f), main, 90f))
                            g.FillPath(fb, front);
                    }
                    else
                    {
                        g.SetClip(front);
                        float h = 130f / stripes.Length;
                        for (int i = 0; i < stripes.Length; i++)
                            using (SolidBrush sb = new SolidBrush(stripes[i]))
                                g.FillRectangle(sb, 16, 86 + i * h, 224, h + 1);
                        g.ResetClip();
                    }

                    if (!small)
                        using (Pen hl = new Pen(Color.FromArgb(80, 255, 255, 255), 3f))
                            g.DrawLine(hl, 28, 89.5f, 228, 89.5f);

                    using (Pen p = new Pen(edge, onePx)) g.DrawPath(p, front);
                }
            }
            return bmp;
        }

        static GraphicsPath BackPath()
        {
            GraphicsPath p = new GraphicsPath();
            p.AddArc(16, 32, 24, 24, 180, 90);
            p.AddLine(28, 32, 92, 32);
            p.AddLine(92, 32, 112, 52);
            p.AddLine(112, 52, 228, 52);
            p.AddArc(216, 52, 24, 24, 270, 90);
            p.AddLine(240, 64, 240, 204);
            p.AddArc(216, 192, 24, 24, 0, 90);
            p.AddArc(16, 192, 24, 24, 90, 90);
            p.CloseFigure();
            return p;
        }

        static GraphicsPath RoundRect(float x, float y, float w, float h, float r)
        {
            GraphicsPath p = new GraphicsPath();
            float d = r * 2;
            p.AddArc(x, y, d, d, 180, 90);
            p.AddArc(x + w - d, y, d, d, 270, 90);
            p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            p.AddArc(x, y + h - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        /// <summary>amount &gt; 0 aclara hacia blanco, &lt; 0 oscurece hacia negro.</summary>
        static Color Shade(Color c, float amount)
        {
            float t = Math.Abs(amount);
            int target = amount > 0 ? 255 : 0;
            return Color.FromArgb(c.A,
                (int)(c.R + (target - c.R) * t),
                (int)(c.G + (target - c.G) * t),
                (int)(c.B + (target - c.B) * t));
        }

        static byte[] ToPng(Bitmap b)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                b.Save(ms, ImageFormat.Png);
                return ms.ToArray();
            }
        }

        /// <summary>Imagen de icono clásica: BITMAPINFOHEADER + BGRA de abajo a arriba + máscara AND.</summary>
        static byte[] ToDib(Bitmap b)
        {
            int w = b.Width, h = b.Height;
            int maskStride = ((w + 31) / 32) * 4;
            using (MemoryStream ms = new MemoryStream())
            using (BinaryWriter wr = new BinaryWriter(ms))
            {
                wr.Write(40); wr.Write(w); wr.Write(h * 2);
                wr.Write((short)1); wr.Write((short)32);
                wr.Write(0); wr.Write(w * h * 4 + maskStride * h);
                wr.Write(0); wr.Write(0); wr.Write(0); wr.Write(0);

                BitmapData data = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                try
                {
                    byte[] row = new byte[w * 4];
                    for (int y = h - 1; y >= 0; y--)
                    {
                        System.Runtime.InteropServices.Marshal.Copy(new IntPtr(data.Scan0.ToInt64() + (long)y * data.Stride), row, 0, row.Length);
                        wr.Write(row);
                    }
                }
                finally { b.UnlockBits(data); }

                wr.Write(new byte[maskStride * h]); // máscara vacía: la transparencia la da el canal alfa
                wr.Flush();
                return ms.ToArray();
            }
        }

        static void WriteIco(string path, Color main, Color[] stripes)
        {
            List<byte[]> images = new List<byte[]>();
            foreach (int s in Sizes)
                using (Bitmap b = Render(main, s, stripes))
                    images.Add(s >= 256 ? ToPng(b) : ToDib(b)); // PNG solo para 256 px: máxima compatibilidad

            using (FileStream fs = new FileStream(path, FileMode.Create, FileAccess.Write))
            using (BinaryWriter w = new BinaryWriter(fs))
            {
                w.Write((short)0);              // reservado
                w.Write((short)1);              // tipo: icono
                w.Write((short)Sizes.Length);
                int offset = 6 + 16 * Sizes.Length;
                for (int i = 0; i < Sizes.Length; i++)
                {
                    byte dim = (byte)(Sizes[i] >= 256 ? 0 : Sizes[i]);
                    w.Write(dim); w.Write(dim);
                    w.Write((byte)0); w.Write((byte)0);
                    w.Write((short)1); w.Write((short)32);
                    w.Write(images[i].Length);
                    w.Write(offset);
                    offset += images[i].Length;
                }
                foreach (byte[] img in images) w.Write(img);
            }
        }
    }
}
