using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ArkModOrder
{
    internal static class Theme
    {
        public static readonly Color Background = Color.FromArgb(244, 247, 250);
        public static readonly Color Band = Color.FromArgb(255, 255, 255);
        public static readonly Color Surface = Color.FromArgb(255, 255, 255);
        public static readonly Color SurfaceHover = Color.FromArgb(239, 246, 251);
        public static readonly Color SurfaceSoft = Color.FromArgb(248, 250, 252);
        public static readonly Color Border = Color.FromArgb(216, 225, 233);
        public static readonly Color BorderStrong = Color.FromArgb(181, 197, 210);
        public static readonly Color Text = Color.FromArgb(31, 41, 51);
        public static readonly Color Muted = Color.FromArgb(91, 108, 123);
        public static readonly Color Faint = Color.FromArgb(128, 144, 158);
        public static readonly Color Accent = Color.FromArgb(31, 111, 168);
        public static readonly Color AccentStrong = Color.FromArgb(42, 132, 196);
        public static readonly Color AccentSoft = Color.FromArgb(232, 243, 251);
        public static readonly Color AccentInk = Color.FromArgb(255, 255, 255);
        public static readonly Color DisabledSurface = Color.FromArgb(222, 231, 238);
        public static readonly Color Green = Color.FromArgb(38, 145, 103);
        public static readonly Color Red = Color.FromArgb(190, 55, 48);
        public static readonly Color RedSoft = Color.FromArgb(255, 239, 238);
        public static readonly Color RedBorder = Color.FromArgb(232, 174, 170);
        public static readonly Color Selection = Color.FromArgb(225, 240, 251);
        public static readonly Color Link = Color.FromArgb(27, 108, 173);
        public static readonly Color LinkHover = Color.FromArgb(15, 86, 145);
        public static readonly Color NoticeBack = Color.FromArgb(255, 248, 230);
        public static readonly Color NoticeText = Color.FromArgb(115, 77, 0);
        public static readonly Color NoticeBorder = Color.FromArgb(234, 208, 151);
        public static readonly Color WarningText = Color.FromArgb(177, 105, 0);

        public static Font UiFont(float size, FontStyle style)
        {
            return new Font("Microsoft YaHei UI", size, style, GraphicsUnit.Point);
        }

        public static Font MonoFont(float size, FontStyle style)
        {
            return new Font("Consolas", size, style, GraphicsUnit.Point);
        }

        public static Icon LoadApplicationIcon()
        {
            try
            {
                return Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch
            {
                return null;
            }
        }

        public static GraphicsPath RoundedRectangle(Rectangle bounds, int radius)
        {
            int diameter = Math.Max(2, radius * 2);
            GraphicsPath path = new GraphicsPath();
            path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
            path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static Button MakeButton(string text, bool primary)
        {
            Button button = new Button();
            button.Text = text;
            button.AutoSize = false;
            button.Size = new Size(108, 36);
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.BorderColor = primary
                ? Color.FromArgb(23, 89, 137)
                : Border;
            button.BackColor = primary ? Accent : Surface;
            button.ForeColor = primary ? AccentInk : Text;
            button.Font = UiFont(9F, primary ? FontStyle.Bold : FontStyle.Regular);
            button.Cursor = Cursors.Hand;
            button.UseVisualStyleBackColor = false;
            return button;
        }

        public static Button MakeSmallButton(string text)
        {
            Button button = new Button();
            button.Text = text;
            button.AutoSize = false;
            button.Size = new Size(30, 28);
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.BorderColor = Border;
            button.FlatAppearance.MouseOverBackColor = SurfaceHover;
            button.FlatAppearance.MouseDownBackColor = Selection;
            button.BackColor = SurfaceSoft;
            button.ForeColor = Text;
            button.Font = UiFont(9F, FontStyle.Bold);
            button.Cursor = Cursors.Hand;
            button.UseVisualStyleBackColor = false;
            return button;
        }

        public static void EnableButton(Button button, bool enabled)
        {
            button.Enabled = enabled;
            bool primary = button.Tag != null && (bool)button.Tag;
            button.ForeColor = primary
                ? (enabled ? AccentInk : Faint)
                : (enabled ? Text : Faint);
            if (primary)
            {
                button.BackColor = enabled ? Accent : DisabledSurface;
            }
        }
    }
}
