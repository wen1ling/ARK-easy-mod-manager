using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace ArkModOrder
{
    internal sealed class ModRowControl : Panel
    {
        private readonly Label dragLabel;
        private readonly Label priorityLabel;
        private readonly PictureBox picture;
        private readonly Label placeholderLabel;
        private readonly Label titleLabel;
        private readonly Label badgeLabel;
        private readonly Label descriptionLabel;
        private readonly Label metaLabel;
        private readonly Button upButton;
        private readonly Button downButton;
        private readonly CheckBox enabledCheck;
        private readonly ToolTip titleToolTip;
        private readonly bool active;
        private readonly bool isTop;
        private Point dragStart;
        private bool mouseDown;
        private bool hover;
        private bool dropBefore;
        private bool dropVisible;
        private Image previewImage;

        public event Action<ModInfo> MoveUpRequested;
        public event Action<ModInfo> MoveDownRequested;
        public event Action<ModInfo> ToggleRequested;
        public event Action<string, ModInfo, bool> DropRequested;

        public ModInfo Mod { get; private set; }

        public ModRowControl(
            ModInfo mod,
            bool isActive,
            bool isTop,
            bool isFirst,
            bool isLast,
            int number)
        {
            Mod = mod;
            active = isActive;
            this.isTop = isTop;
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.UserPaint,
                true);
            BackColor = Theme.Background;
            Margin = new Padding(0, 0, 0, 7);
            Height = 96;
            Cursor = Cursors.Default;
            AllowDrop = true;

            dragLabel = new Label();
            dragLabel.Text = active ? "⋮⋮" : string.Empty;
            dragLabel.ForeColor = active ? Theme.Faint : Theme.Border;
            dragLabel.Font = Theme.UiFont(12F, FontStyle.Bold);
            dragLabel.TextAlign = ContentAlignment.MiddleCenter;
            dragLabel.Cursor = active ? Cursors.SizeAll : Cursors.Default;
            dragLabel.MouseDown += DragLabelMouseDown;
            dragLabel.MouseMove += DragLabelMouseMove;
            dragLabel.MouseUp += delegate { mouseDown = false; };
            Controls.Add(dragLabel);

            priorityLabel = new Label();
            priorityLabel.Text = active ? number.ToString() : "–";
            priorityLabel.TextAlign = ContentAlignment.MiddleCenter;
            priorityLabel.Font = Theme.UiFont(8.5F, FontStyle.Bold);
            priorityLabel.ForeColor = isTop ? Theme.Accent : Theme.Muted;
            priorityLabel.BackColor = isTop
                ? Theme.AccentSoft
                : Theme.Surface;
            Controls.Add(priorityLabel);

            picture = new PictureBox();
            picture.SizeMode = PictureBoxSizeMode.Zoom;
            picture.BackColor = Theme.SurfaceSoft;
            picture.BorderStyle = BorderStyle.FixedSingle;
            picture.ErrorImage = null;
            picture.InitialImage = null;
            Controls.Add(picture);

            placeholderLabel = new Label();
            placeholderLabel.TextAlign = ContentAlignment.MiddleCenter;
            placeholderLabel.ForeColor = Theme.Muted;
            placeholderLabel.Font = Theme.UiFont(17F, FontStyle.Bold);
            placeholderLabel.Text = string.IsNullOrWhiteSpace(mod.Title)
                ? "?"
                : mod.Title.Substring(0, 1).ToUpperInvariant();
            Controls.Add(placeholderLabel);

            titleLabel = new Label();
            titleLabel.Text = mod.Title;
            titleLabel.ForeColor = mod.WorkshopInstalled
                ? Theme.Link
                : Theme.Text;
            titleLabel.Font = Theme.UiFont(9.5F, FontStyle.Bold);
            titleLabel.AutoEllipsis = true;
            titleLabel.UseMnemonic = false;
            titleLabel.TextAlign = ContentAlignment.MiddleLeft;
            titleLabel.Cursor = mod.WorkshopInstalled
                ? Cursors.Hand
                : Cursors.Default;
            if (mod.WorkshopInstalled)
            {
                titleLabel.Click += delegate { OpenWorkshopPage(); };
                titleLabel.MouseEnter += delegate
                {
                    titleLabel.ForeColor = Theme.LinkHover;
                };
                titleLabel.MouseLeave += delegate
                {
                    titleLabel.ForeColor = Theme.Link;
                };
            }
            Controls.Add(titleLabel);
            titleToolTip = new ToolTip();
            titleToolTip.SetToolTip(
                titleLabel,
                mod.WorkshopInstalled
                    ? "在 Steam 客户端中打开创意工坊页面"
                    : "本地安装模组");

            badgeLabel = new Label();
            badgeLabel.Text = "最高优先级";
            badgeLabel.ForeColor = Theme.AccentStrong;
            badgeLabel.BackColor = Theme.AccentSoft;
            badgeLabel.Font = Theme.UiFont(7.2F, FontStyle.Bold);
            badgeLabel.TextAlign = ContentAlignment.MiddleCenter;
            badgeLabel.Visible = active && isTop;
            Controls.Add(badgeLabel);

            descriptionLabel = new Label();
            descriptionLabel.Text = Summarize(mod.Description);
            descriptionLabel.ForeColor = Theme.Muted;
            descriptionLabel.Font = Theme.UiFont(8.2F, FontStyle.Regular);
            descriptionLabel.AutoEllipsis = true;
            descriptionLabel.UseMnemonic = false;
            descriptionLabel.TextAlign = ContentAlignment.TopLeft;
            Controls.Add(descriptionLabel);

            metaLabel = new Label();
            metaLabel.Text = BuildMeta(mod);
            metaLabel.ForeColor = Theme.Faint;
            metaLabel.Font = Theme.UiFont(7.8F, FontStyle.Regular);
            metaLabel.UseMnemonic = false;
            metaLabel.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(metaLabel);

            upButton = Theme.MakeSmallButton("▲");
            upButton.TabStop = false;
            upButton.Visible = active;
            upButton.Enabled = active && !isFirst;
            upButton.Click += delegate
            {
                if (MoveUpRequested != null)
                {
                    MoveUpRequested(Mod);
                }
            };
            Controls.Add(upButton);

            downButton = Theme.MakeSmallButton("▼");
            downButton.TabStop = false;
            downButton.Visible = active;
            downButton.Enabled = active && !isLast;
            downButton.Click += delegate
            {
                if (MoveDownRequested != null)
                {
                    MoveDownRequested(Mod);
                }
            };
            Controls.Add(downButton);
            titleToolTip.SetToolTip(upButton, "上移");
            titleToolTip.SetToolTip(downButton, "下移");

            enabledCheck = new CheckBox();
            enabledCheck.TabStop = false;
            enabledCheck.Text = "启用";
            enabledCheck.Checked = active;
            enabledCheck.AutoSize = false;
            enabledCheck.ForeColor = Theme.Muted;
            enabledCheck.Font = Theme.UiFont(8.2F, FontStyle.Regular);
            enabledCheck.BackColor = Theme.Surface;
            enabledCheck.Cursor = Cursors.Hand;
            enabledCheck.CheckedChanged += delegate
            {
                if (ToggleRequested != null)
                {
                    ToggleRequested(Mod);
                }
            };
            Controls.Add(enabledCheck);

            LoadPreview();
            RegisterDropTarget(this);
            RegisterDropTarget(dragLabel);
            RegisterDropTarget(priorityLabel);
            RegisterDropTarget(picture);
            RegisterDropTarget(placeholderLabel);
            RegisterDropTarget(titleLabel);
            RegisterDropTarget(descriptionLabel);
            RegisterDropTarget(metaLabel);
            MouseEnter += delegate { hover = true; Invalidate(); };
            MouseLeave += delegate { hover = false; Invalidate(); };
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            LayoutChildren();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && previewImage != null)
            {
                previewImage.Dispose();
                previewImage = null;
            }
            if (disposing && titleToolTip != null)
            {
                titleToolTip.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs eventargs)
        {
            eventargs.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Theme.RoundedRectangle(bounds, 8))
            {
                Color fill = hover ? Theme.SurfaceHover : Theme.Surface;
                using (SolidBrush brush = new SolidBrush(fill))
                {
                    eventargs.Graphics.FillPath(brush, path);
                }
                using (Pen pen = new Pen(Theme.Border))
                {
                    eventargs.Graphics.DrawPath(pen, path);
                }
            }

            if (dropVisible)
            {
                using (Pen line = new Pen(Theme.Accent, 2F))
                {
                    int y = dropBefore ? 1 : Height - 2;
                    eventargs.Graphics.DrawLine(line, 8, y, Width - 8, y);
                }
            }
        }

        private void LayoutChildren()
        {
            if (Width <= 0 ||
                dragLabel == null ||
                priorityLabel == null ||
                picture == null)
            {
                return;
            }
            SuspendLayout();
            int actionsWidth = active ? 184 : 96;
            int copyX = 213;
            int actionsX = Math.Max(copyX + 120, Width - actionsWidth - 12);
            dragLabel.SetBounds(4, 31, 26, 32);
            priorityLabel.SetBounds(33, 32, 42, 28);
            picture.SetBounds(82, 9, 122, 76);
            placeholderLabel.SetBounds(82, 9, 122, 76);
            int copyWidth = Math.Max(80, actionsX - copyX - 8);
            int titleWidth = isTop ? Math.Max(80, copyWidth - 86) : copyWidth;
            titleLabel.SetBounds(copyX, 9, titleWidth, 24);
            badgeLabel.SetBounds(copyX + titleWidth + 8, 11, 76, 20);
            descriptionLabel.SetBounds(
                copyX,
                36,
                copyWidth,
                33);
            metaLabel.SetBounds(
                copyX,
                73,
                Math.Max(80, actionsX - copyX - 8),
                18);

            int y = 33;
            upButton.SetBounds(actionsX, y, 36, 30);
            downButton.SetBounds(actionsX + 40, y, 36, 30);
            enabledCheck.SetBounds(
                actionsX + (active ? 84 : 0),
                y + 3,
                80,
                24);
            badgeLabel.Visible = active && isTop;
            ResumeLayout();
        }

        private void LoadPreview()
        {
            if (string.IsNullOrWhiteSpace(Mod.PreviewPath) ||
                !File.Exists(Mod.PreviewPath))
            {
                picture.Visible = false;
                placeholderLabel.Visible = true;
                return;
            }
            try
            {
                byte[] bytes = File.ReadAllBytes(Mod.PreviewPath);
                using (MemoryStream memory = new MemoryStream(bytes))
                {
                    previewImage = Image.FromStream(memory);
                    picture.Image = previewImage;
                }
                picture.Visible = true;
                placeholderLabel.Visible = false;
            }
            catch
            {
                picture.Visible = false;
                placeholderLabel.Visible = true;
            }
        }

        private void OpenWorkshopPage()
        {
            if (!Mod.WorkshopInstalled ||
                !Regex.IsMatch(Mod.Id ?? string.Empty, @"^\d+$"))
            {
                return;
            }
            string steamUrl = "steam://url/CommunityFilePage/" + Mod.Id;
            string webUrl =
                "https://steamcommunity.com/sharedfiles/filedetails/?id=" +
                Mod.Id;
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = steamUrl,
                    UseShellExecute = true
                });
            }
            catch
            {
                try
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = webUrl,
                        UseShellExecute = true
                    });
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        "无法打开 Steam 创意工坊页面：\r\n" + ex.Message,
                        "ARK简易模组管理工具-ARK easy mod manager",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
        }

        private static string Summarize(string description)
        {
            if (string.IsNullOrWhiteSpace(description))
            {
                return "Steam 创意工坊模组";
            }
            string text = Regex.Replace(description, @"\[\/?[^\]]+\]", " ");
            text = Regex.Replace(text, @"https?://\S+", " ");
            text = Regex.Replace(text, @"\s+", " ").Trim();
            return text.Length > 170 ? text.Substring(0, 169) + "…" : text;
        }

        private static string BuildMeta(ModInfo mod)
        {
            string subscriptions = mod.Subscriptions > 0
                ? " · " + FormatCount(mod.Subscriptions) + " 订阅"
                : string.Empty;
            string source;
            if (mod.LocalInstalled && mod.WorkshopInstalled)
            {
                source = " · 本地 + 创意工坊";
            }
            else if (mod.LocalInstalled)
            {
                source = " · 本地模组";
            }
            else if (mod.WorkshopInstalled)
            {
                source = " · 创意工坊";
            }
            else
            {
                source = " · 未安装";
            }
            return "ID " + mod.Id + subscriptions + source;
        }

        private static string FormatCount(int value)
        {
            if (value >= 1000000)
            {
                return (value / 10000).ToString("0.#", CultureInfo.CurrentCulture) + "万";
            }
            if (value >= 10000)
            {
                return (value / 10000D).ToString("0.#", CultureInfo.CurrentCulture) + "万";
            }
            return value.ToString("N0", CultureInfo.CurrentCulture);
        }

        private void DragLabelMouseDown(object sender, MouseEventArgs eventargs)
        {
            if (!active || eventargs.Button != MouseButtons.Left)
            {
                return;
            }
            mouseDown = true;
            dragStart = eventargs.Location;
        }

        private void DragLabelMouseMove(object sender, MouseEventArgs eventargs)
        {
            if (!active || !mouseDown || eventargs.Button != MouseButtons.Left)
            {
                return;
            }
            Size delta = new Size(
                Math.Abs(eventargs.X - dragStart.X),
                Math.Abs(eventargs.Y - dragStart.Y));
            if (delta.Width < SystemInformation.DragSize.Width &&
                delta.Height < SystemInformation.DragSize.Height)
            {
                return;
            }
            mouseDown = false;
            DoDragDrop(Mod.Id, DragDropEffects.Move);
        }

        private void RegisterDropTarget(Control control)
        {
            control.AllowDrop = true;
            control.DragEnter += delegate(object sender, DragEventArgs eventargs)
            {
                if (active && eventargs.Data.GetDataPresent(typeof(string)))
                {
                    eventargs.Effect = DragDropEffects.Move;
                }
            };
            control.DragOver += delegate(object sender, DragEventArgs eventargs)
            {
                if (!active || !eventargs.Data.GetDataPresent(typeof(string)))
                {
                    return;
                }
                eventargs.Effect = DragDropEffects.Move;
                Point point = PointToClient(new Point(eventargs.X, eventargs.Y));
                dropBefore = point.Y < Height / 2;
                dropVisible = true;
                Invalidate();
            };
            control.DragLeave += delegate
            {
                dropVisible = false;
                Invalidate();
            };
            control.DragDrop += delegate(object sender, DragEventArgs eventargs)
            {
                dropVisible = false;
                Invalidate();
                if (!active || !eventargs.Data.GetDataPresent(typeof(string)))
                {
                    return;
                }
                string draggedId = eventargs.Data.GetData(typeof(string)) as string;
                if (!string.IsNullOrWhiteSpace(draggedId) &&
                    draggedId != Mod.Id &&
                    DropRequested != null)
                {
                    Point point = PointToClient(new Point(eventargs.X, eventargs.Y));
                    DropRequested(draggedId, Mod, point.Y < Height / 2);
                }
            };
        }
    }
}
