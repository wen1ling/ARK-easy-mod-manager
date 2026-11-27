using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;

internal static class IconGenerator
{
    private static readonly Color TopColor = Color.FromArgb(232, 243, 251);
    private static readonly Color TopTextColor = Color.FromArgb(31, 111, 168);
    private static readonly Color BottomColor = Color.FromArgb(31, 111, 168);
    private static readonly Color BottomTextColor = Color.White;
    private static readonly Color BorderColor = Color.FromArgb(181, 197, 210);
    private static readonly int[] Sizes = new int[]
    {
        16, 24, 32, 48, 64, 128, 256
    };

    private static void Main(string[] args)
    {
        if (args.Length != 2)
        {
            Console.Error.WriteLine("Usage: IconGenerator.exe output.ico preview.png");
            Environment.Exit(1);
        }

        List<byte[]> images = new List<byte[]>();
        foreach (int size in Sizes)
        {
            using (Bitmap bitmap = DrawIcon(size))
            using (MemoryStream stream = new MemoryStream())
            {
                bitmap.Save(stream, ImageFormat.Png);
                images.Add(stream.ToArray());
            }
        }

        using (FileStream stream = File.Create(args[0]))
        using (BinaryWriter writer = new BinaryWriter(stream))
        {
            writer.Write((ushort)0);
            writer.Write((ushort)1);
            writer.Write((ushort)Sizes.Length);
            int offset = 6 + Sizes.Length * 16;
            for (int index = 0; index < Sizes.Length; index++)
            {
                int size = Sizes[index];
                byte dimension = (byte)(size >= 256 ? 0 : size);
                writer.Write(dimension);
                writer.Write(dimension);
                writer.Write((byte)0);
                writer.Write((byte)0);
                writer.Write((ushort)1);
                writer.Write((ushort)32);
                writer.Write(images[index].Length);
                writer.Write(offset);
                offset += images[index].Length;
            }
            foreach (byte[] image in images)
            {
                writer.Write(image);
            }
        }

        using (Bitmap preview = DrawIcon(256))
        {
            preview.Save(args[1], ImageFormat.Png);
        }
    }

    private static Bitmap DrawIcon(int size)
    {
        Bitmap bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (Graphics graphics = Graphics.FromImage(bitmap))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            graphics.Clear(Color.Transparent);

            float inset = Math.Max(0.5F, size * 0.025F);
            RectangleF bounds = new RectangleF(
                inset,
                inset,
                size - inset * 2,
                size - inset * 2);
            using (GraphicsPath path = RoundedRectangle(bounds, size * 0.16F))
            using (SolidBrush background = new SolidBrush(Color.White))
            using (Pen border = new Pen(BorderColor, Math.Max(1F, size * 0.018F)))
            {
                graphics.FillPath(background, path);

                float splitY = bounds.Top + bounds.Height * 0.58F;
                Region oldClip = graphics.Clip;
                graphics.SetClip(path);
                using (SolidBrush top = new SolidBrush(TopColor))
                using (SolidBrush bottom = new SolidBrush(BottomColor))
                {
                    graphics.FillRectangle(
                        top,
                        bounds.Left,
                        bounds.Top,
                        bounds.Width,
                        splitY - bounds.Top);
                    graphics.FillRectangle(
                        bottom,
                        bounds.Left,
                        splitY,
                        bounds.Width,
                        bounds.Bottom - splitY);
                }
                graphics.Clip = oldClip;
                graphics.DrawPath(border, path);
            }

            if (size >= 64)
            {
                DrawCenteredText(
                    graphics,
                    "easy",
                    new RectangleF(0, size * 0.09F, size, size * 0.24F),
                    TopTextColor,
                    FontStyle.Bold,
                    size * 0.20F);
                DrawCenteredText(
                    graphics,
                    "manager",
                    new RectangleF(0, size * 0.31F, size, size * 0.19F),
                    TopTextColor,
                    FontStyle.Bold,
                    size * 0.145F);
            }
            else if (size >= 32)
            {
                DrawCenteredText(
                    graphics,
                    "easy",
                    new RectangleF(0, size * 0.11F, size, size * 0.25F),
                    TopTextColor,
                    FontStyle.Bold,
                    size * 0.19F);
            }

            float arkTop = size * (size >= 64 ? 0.63F : 0.53F);
            DrawCenteredText(
                graphics,
                "ARK",
                new RectangleF(0, arkTop, size, size * 0.30F),
                BottomTextColor,
                FontStyle.Bold,
                size * (size >= 64 ? 0.28F : 0.31F));
        }
        return bitmap;
    }

    private static void DrawCenteredText(
        Graphics graphics,
        string text,
        RectangleF bounds,
        Color color,
        FontStyle style,
        float maximumSize)
    {
        float fontSize = Math.Max(6F, maximumSize);
        using (StringFormat format = new StringFormat())
        {
            format.Alignment = StringAlignment.Center;
            format.LineAlignment = StringAlignment.Center;
            while (fontSize > 5F)
            {
                using (Font font = new Font(
                    "Segoe UI",
                    fontSize,
                    style,
                    GraphicsUnit.Pixel))
                using (SolidBrush brush = new SolidBrush(color))
                {
                    SizeF measured = graphics.MeasureString(text, font);
                    if (measured.Width <= bounds.Width * 0.88F)
                    {
                        graphics.DrawString(
                            text,
                            font,
                            brush,
                            bounds,
                            format);
                        return;
                    }
                }
                fontSize -= 1F;
            }
        }
    }

    private static GraphicsPath RoundedRectangle(RectangleF bounds, float radius)
    {
        float diameter = radius * 2;
        GraphicsPath path = new GraphicsPath();
        path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
        path.AddArc(
            bounds.Right - diameter,
            bounds.Top,
            diameter,
            diameter,
            270,
            90);
        path.AddArc(
            bounds.Right - diameter,
            bounds.Bottom - diameter,
            diameter,
            diameter,
            0,
            90);
        path.AddArc(
            bounds.Left,
            bounds.Bottom - diameter,
            diameter,
            diameter,
            90,
            90);
        path.CloseFigure();
        return path;
    }
}
