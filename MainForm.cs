using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ArkModOrder
{
    internal sealed class BufferedFlowPanel : FlowLayoutPanel
    {
        public BufferedFlowPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }
    }

    internal sealed class StatusDot : Control
    {
        public Color DotColor { get; set; }

        public StatusDot()
        {
            DotColor = Theme.Green;
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.UserPaint,
                true);
        }

        protected override void OnPaint(PaintEventArgs eventargs)
        {
            eventargs.Graphics.SmoothingMode =
                System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (SolidBrush halo = new SolidBrush(
                Color.FromArgb(42, DotColor)))
            using (SolidBrush dot = new SolidBrush(DotColor))
            {
                eventargs.Graphics.FillEllipse(halo, 0, 0, Width - 1, Height - 1);
                eventargs.Graphics.FillEllipse(
                    dot,
                    Width / 2 - 4,
                    Height / 2 - 4,
                    8,
                    8);
            }
        }
    }

    internal sealed class MainForm : Form
    {
        private const string JackAndJillId = "2185399633";

        private readonly ArkRepository repository;
        private readonly TableLayoutPanel root;
        private readonly Panel headerPanel;
        private readonly Panel statusPanel;
        private readonly Panel noticePanel;
        private readonly SplitContainer contentSplit;
        private readonly BufferedFlowPanel activeFlow;
        private readonly BufferedFlowPanel inactiveFlow;
        private readonly Label syncLabel;
        private readonly Label configLabel;
        private readonly Label noticeLabel;
        private readonly Label activeSectionHint;
        private readonly Label inactiveSectionHint;
        private readonly StatusDot statusDot;
        private readonly Button refreshButton;
        private readonly Button applyButton;
        private readonly Button backupManagerButton;
        private readonly Button chooseConfigButton;
        private readonly Timer scrollResetTimer;

        private List<ModInfo> mods;
        private List<string> activeIds;
        private string loadWarning;
        private bool dirty;
        private bool loading;

        public MainForm()
        {
            repository = new ArkRepository();
            mods = new List<ModInfo>();
            activeIds = new List<string>();
            loadWarning = string.Empty;

            Text = "ARK简易模组管理工具-ARK easy mod manager";
            Icon applicationIcon = Theme.LoadApplicationIcon();
            if (applicationIcon != null)
            {
                Icon = applicationIcon;
            }
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(860, 620);
            Size = new Size(1120, 780);
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            Font = Theme.UiFont(9F, FontStyle.Regular);
            AutoScaleMode = AutoScaleMode.Dpi;
            DoubleBuffered = true;

            root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 5;
            root.BackColor = Theme.Background;
            root.Margin = new Padding(0);
            root.Padding = new Padding(0);
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 64F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 0F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            Controls.Add(root);

            headerPanel = BuildHeader(
                out refreshButton,
                out applyButton,
                out backupManagerButton);
            root.Controls.Add(headerPanel, 0, 0);

            statusPanel = new Panel();
            statusPanel.Dock = DockStyle.Fill;
            statusPanel.BackColor = Theme.Band;
            statusPanel.Margin = new Padding(16, 8, 16, 0);
            statusPanel.Paint += StatusPanelPaint;
            statusPanel.Resize += delegate { LayoutStatus(); };

            statusDot = new StatusDot();
            statusDot.Size = new Size(16, 16);
            statusPanel.Controls.Add(statusDot);

            syncLabel = new Label();
            syncLabel.AutoSize = false;
            syncLabel.ForeColor = Theme.Text;
            syncLabel.Font = Theme.UiFont(9F, FontStyle.Bold);
            syncLabel.Text = "正在读取配置";
            statusPanel.Controls.Add(syncLabel);

            configLabel = new Label();
            configLabel.AutoSize = false;
            configLabel.ForeColor = Theme.Faint;
            configLabel.Font = Theme.MonoFont(7.8F, FontStyle.Regular);
            configLabel.AutoEllipsis = true;
            configLabel.Text = "GameUserSettings.ini";
            statusPanel.Controls.Add(configLabel);

            chooseConfigButton = Theme.MakeButton("选择游戏配置路径", false);
            chooseConfigButton.Size = new Size(152, 32);
            chooseConfigButton.Click += async delegate
            {
                await ChooseConfigAsync();
            };
            statusPanel.Controls.Add(chooseConfigButton);
            root.Controls.Add(statusPanel, 0, 1);

            noticePanel = new Panel();
            noticePanel.Dock = DockStyle.Fill;
            noticePanel.BackColor = Theme.NoticeBack;
            noticePanel.Margin = new Padding(16, 8, 16, 0);
            noticePanel.Visible = false;
            noticePanel.Paint += delegate(object sender, PaintEventArgs eventargs)
            {
                using (Pen pen = new Pen(Theme.NoticeBorder))
                {
                    eventargs.Graphics.DrawRectangle(
                        pen,
                        0,
                        0,
                        noticePanel.Width - 1,
                        noticePanel.Height - 1);
                }
            };
            noticeLabel = new Label();
            noticeLabel.Dock = DockStyle.Fill;
            noticeLabel.Padding = new Padding(13, 8, 13, 7);
            noticeLabel.ForeColor = Theme.NoticeText;
            noticeLabel.Font = Theme.UiFont(8.6F, FontStyle.Regular);
            noticeLabel.AutoEllipsis = true;
            noticeLabel.UseMnemonic = false;
            noticePanel.Controls.Add(noticeLabel);
            root.Controls.Add(noticePanel, 0, 2);

            contentSplit = new SplitContainer();
            contentSplit.Dock = DockStyle.Fill;
            contentSplit.Orientation = Orientation.Horizontal;
            contentSplit.BackColor = Theme.Background;
            contentSplit.SplitterWidth = 18;
            contentSplit.Panel1MinSize = 220;
            contentSplit.Panel2MinSize = 115;
            contentSplit.Margin = new Padding(16, 10, 16, 0);
            root.Controls.Add(contentSplit, 0, 3);

            activeFlow = BuildSection(
                contentSplit.Panel1,
                "已启用模组",
                "上方优先加载",
                true,
                out activeSectionHint);
            inactiveFlow = BuildSection(
                contentSplit.Panel2,
                "未启用模组",
                "启用后会追加到列表末尾",
                false,
                out inactiveSectionHint);
            activeFlow.Resize += delegate { ResizeRows(activeFlow); };
            inactiveFlow.Resize += delegate { ResizeRows(inactiveFlow); };

            scrollResetTimer = new Timer();
            scrollResetTimer.Interval = 220;
            scrollResetTimer.Tick += delegate
            {
                scrollResetTimer.Stop();
                refreshButton.Focus();
                ResetActiveScrollToTop();
            };

            Panel footer = new Panel();
            footer.Dock = DockStyle.Fill;
            footer.BackColor = Theme.Background;
            footer.Margin = new Padding(16, 0, 16, 0);
            Label footerLabel = new Label();
            footerLabel.Dock = DockStyle.Fill;
            footerLabel.TextAlign = ContentAlignment.MiddleLeft;
            footerLabel.ForeColor = Theme.WarningText;
            footerLabel.Font = Theme.UiFont(8.5F, FontStyle.Bold);
            footerLabel.Text =
                "应用前请完全退出游戏。上方优先加载，每次应用自动备份配置。";
            footer.Controls.Add(footerLabel);
            root.Controls.Add(footer, 0, 4);

            refreshButton.Click += async delegate
            {
                if (dirty &&
                    MessageBox.Show(
                        "刷新会丢弃尚未应用的排序更改，继续吗？",
                        "ARK Mod Order",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question) != DialogResult.Yes)
                {
                    return;
                }
                await LoadDataAsync(true, false);
            };
            backupManagerButton.Click += delegate
            {
                using (BackupManagerForm dialog = new BackupManagerForm(repository))
                {
                    dialog.ShowDialog(this);
                }
            };
            applyButton.Click += async delegate { await ApplyAsync(); };
            contentSplit.Resize += delegate
            {
                ResizeRows(activeFlow);
                ResizeRows(inactiveFlow);
            };
            Shown += delegate { FitToWorkingArea(); };
            Shown += async delegate { await LoadDataAsync(false, false); };
            FormClosing += MainFormClosing;
        }

        protected override void OnHandleCreated(EventArgs eventargs)
        {
            base.OnHandleCreated(eventargs);
            try
            {
                int enabled = 0;
                if (DwmSetWindowAttribute(
                    Handle,
                    20,
                    ref enabled,
                    sizeof(int)) != 0)
                {
                    DwmSetWindowAttribute(
                        Handle,
                        19,
                        ref enabled,
                        sizeof(int));
                }
            }
            catch
            {
            }
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(
            IntPtr windowHandle,
            int attribute,
            ref int attributeValue,
            int attributeSize);

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(
            IntPtr windowHandle,
            uint message,
            IntPtr wParam,
            IntPtr lParam);

        private void ResetActiveScrollToTop()
        {
            activeFlow.AutoScrollPosition = Point.Empty;
            if (activeFlow.IsHandleCreated)
            {
                SendMessage(
                    activeFlow.Handle,
                    0x0115,
                    (IntPtr)6,
                    IntPtr.Zero);
            }
        }

        private void FitToWorkingArea()
        {
            Rectangle area = Screen.FromControl(this).WorkingArea;
            int width = Math.Min(1120, Math.Max(780, area.Width - 80));
            int height = Math.Min(720, Math.Max(540, area.Height - 80));
            Size = new Size(width, height);
            Location = new Point(
                area.Left + Math.Max(0, (area.Width - Width) / 2),
                area.Top + Math.Max(0, (area.Height - Height) / 2));
        }

        private Panel BuildHeader(
            out Button refresh,
            out Button apply,
            out Button backups)
        {
            Panel panel = new Panel();
            panel.Dock = DockStyle.Fill;
            panel.BackColor = Theme.Band;
            panel.Padding = new Padding(22, 0, 22, 0);
            panel.Paint += delegate(object sender, PaintEventArgs eventargs)
            {
                using (Pen pen = new Pen(Theme.Border))
                {
                    eventargs.Graphics.DrawLine(
                        pen,
                        0,
                        panel.Height - 1,
                        panel.Width,
                        panel.Height - 1);
                }
            };

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 2;
            layout.RowCount = 1;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            layout.Margin = new Padding(0);
            layout.Padding = new Padding(0);
            panel.Controls.Add(layout);

            FlowLayoutPanel leftActions = new FlowLayoutPanel();
            leftActions.Dock = DockStyle.Fill;
            leftActions.FlowDirection = FlowDirection.LeftToRight;
            leftActions.WrapContents = false;
            leftActions.Padding = new Padding(0, 11, 0, 0);
            leftActions.BackColor = Theme.Band;
            leftActions.Margin = new Padding(0);
            layout.Controls.Add(leftActions, 0, 0);

            backups = Theme.MakeButton("备份管理", false);
            backups.Size = new Size(108, 36);
            backups.Margin = new Padding(0);
            leftActions.Controls.Add(backups);

            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.Dock = DockStyle.Fill;
            actions.FlowDirection = FlowDirection.RightToLeft;
            actions.WrapContents = false;
            actions.Padding = new Padding(0, 11, 0, 0);
            actions.BackColor = Theme.Band;
            actions.Margin = new Padding(0);
            layout.Controls.Add(actions, 1, 0);

            apply = Theme.MakeButton("应用顺序", true);
            apply.Tag = true;
            apply.Size = new Size(108, 36);
            apply.Margin = new Padding(8, 0, 0, 0);
            actions.Controls.Add(apply);

            refresh = Theme.MakeButton("刷新", false);
            refresh.Size = new Size(84, 36);
            refresh.Margin = new Padding(8, 0, 0, 0);
            actions.Controls.Add(refresh);

            return panel;
        }

        private BufferedFlowPanel BuildSection(
            Panel parent,
            string titleText,
            string subtitleText,
            bool subtitleBesideTitle,
            out Label hint)
        {
            parent.BackColor = Theme.Background;
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 1;
            layout.RowCount = 2;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.BackColor = Theme.Background;
            layout.Margin = new Padding(0);
            parent.Controls.Add(layout);

            Panel heading = new Panel();
            heading.Dock = DockStyle.Fill;
            heading.BackColor = Theme.Background;
            layout.Controls.Add(heading, 0, 0);

            Label title = new Label();
            title.AutoSize = false;
            title.Location = new Point(0, 2);
            title.Size = new Size(
                subtitleBesideTitle ? 132 : 360,
                24);
            title.Text = titleText;
            title.ForeColor = Theme.Text;
            title.Font = Theme.UiFont(10.5F, FontStyle.Bold);
            heading.Controls.Add(title);

            Label subtitle = new Label();
            subtitle.AutoSize = false;
            subtitle.Location = subtitleBesideTitle
                ? new Point(142, 5)
                : new Point(1, 26);
            subtitle.Size = subtitleBesideTitle
                ? new Size(220, 20)
                : new Size(360, 19);
            subtitle.TextAlign = subtitleBesideTitle
                ? ContentAlignment.MiddleLeft
                : ContentAlignment.TopLeft;
            subtitle.Text = subtitleText;
            subtitle.ForeColor = Theme.Muted;
            subtitle.Font = Theme.UiFont(8F, FontStyle.Regular);
            heading.Controls.Add(subtitle);

            hint = new Label();
            hint.AutoSize = false;
            hint.Dock = DockStyle.Right;
            hint.Width = 300;
            hint.TextAlign = ContentAlignment.MiddleRight;
            hint.ForeColor = Theme.Faint;
            hint.Font = Theme.UiFont(8F, FontStyle.Regular);
            heading.Controls.Add(hint);

            BufferedFlowPanel flow = new BufferedFlowPanel();
            flow.Dock = DockStyle.Fill;
            flow.FlowDirection = FlowDirection.TopDown;
            flow.WrapContents = false;
            flow.AutoScroll = true;
            flow.Padding = new Padding(0, 0, 0, 0);
            flow.BackColor = Theme.Background;
            layout.Controls.Add(flow, 0, 1);
            return flow;
        }

        private void LayoutStatus()
        {
            int measuredButtonWidth = TextRenderer.MeasureText(
                chooseConfigButton.Text,
                chooseConfigButton.Font).Width + 40;
            int buttonWidth = Math.Max(152, measuredButtonWidth);
            if (chooseConfigButton.Width != buttonWidth)
            {
                chooseConfigButton.Width = buttonWidth;
            }
            int chooseX = statusPanel.Width - chooseConfigButton.Width - 13;
            int textWidth = Math.Max(180, chooseX - 45);
            statusDot.Location = new Point(16, 23);
            syncLabel.SetBounds(39, 10, textWidth, 22);
            configLabel.SetBounds(39, 33, textWidth, 18);
            chooseConfigButton.Location = new Point(chooseX, 16);
        }

        private void StatusPanelPaint(object sender, PaintEventArgs eventargs)
        {
            using (SolidBrush background = new SolidBrush(Theme.Band))
            {
                eventargs.Graphics.FillRectangle(background, statusPanel.ClientRectangle);
            }
            using (SolidBrush accent = new SolidBrush(Theme.Accent))
            {
                eventargs.Graphics.FillRectangle(accent, 0, 0, 3, statusPanel.Height);
            }
            using (Pen border = new Pen(Theme.Border))
            {
                eventargs.Graphics.DrawRectangle(
                    border,
                    0,
                    0,
                    statusPanel.Width - 1,
                    statusPanel.Height - 1);
            }
        }

        private async Task LoadDataAsync(bool forceMetadata, bool selectingConfig)
        {
            if (loading)
            {
                return;
            }
            bool promptForConfig = false;
            SetLoading(true, forceMetadata ? "正在刷新模组信息" : "正在读取模组信息");
            try
            {
                LoadResult result = await Task.Run(
                    () => repository.Load(forceMetadata));
                ApplyResult(result);
            }
            catch (FileNotFoundException)
            {
                SetStatus("没有找到方舟配置文件", Theme.Red);
                promptForConfig = !selectingConfig;
            }
            catch (Exception ex)
            {
                AppLog.Write(ex);
                SetStatus("读取失败", Theme.Red);
                MessageBox.Show(
                    ex.Message,
                    "读取失败",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                SetLoading(false, null);
            }
            if (promptForConfig)
            {
                MessageBox.Show(
                    "没有自动找到方舟的 GameUserSettings.ini，请手动选择。",
                    "ARK Mod Order",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                await ChooseConfigAsync();
            }
        }

        private void ApplyResult(LoadResult result)
        {
            mods = result.Mods ?? new List<ModInfo>();
            activeIds = new List<string>(result.ActiveIds ?? new List<string>());
            loadWarning = result.Warning ?? string.Empty;
            dirty = false;
            syncLabel.Text = "已与 GameUserSettings.ini 同步";
            configLabel.Text = result.ConfigPath ?? string.Empty;
            configLabel.Tag = result.ConfigPath;
            RenderRows();
            UpdateNotice();
            UpdateButtons();
        }

        private void RenderRows()
        {
            if (activeFlow == null || inactiveFlow == null)
            {
                return;
            }
            activeFlow.AutoScroll = false;
            inactiveFlow.AutoScroll = false;
            activeFlow.SuspendLayout();
            inactiveFlow.SuspendLayout();
            ClearRows(activeFlow);
            ClearRows(inactiveFlow);

            Dictionary<string, ModInfo> byId = mods.ToDictionary(
                mod => mod.Id,
                mod => mod,
                StringComparer.OrdinalIgnoreCase);
            int activeCount = activeIds.Count;
            for (int index = 0; index < activeCount; index++)
            {
                ModInfo mod;
                if (!byId.TryGetValue(activeIds[index], out mod))
                {
                    mod = new ModInfo();
                    mod.Id = activeIds[index];
                    mod.Title = "Workshop 模组 " + activeIds[index];
                    mod.Description = string.Empty;
                    mod.Installed = false;
                }
                ModRowControl row = new ModRowControl(
                    mod,
                    true,
                    index == 0,
                    index == 0,
                    index == activeCount - 1,
                    index + 1);
                WireRow(row);
                activeFlow.Controls.Add(row);
            }

            HashSet<string> activeSet = new HashSet<string>(
                activeIds,
                StringComparer.OrdinalIgnoreCase);
            List<ModInfo> inactive = mods
                .Where(mod => !activeSet.Contains(mod.Id))
                .ToList();
            foreach (ModInfo mod in inactive)
            {
                ModRowControl row = new ModRowControl(
                    mod,
                    false,
                    false,
                    false,
                    false,
                    0);
                WireRow(row);
                inactiveFlow.Controls.Add(row);
            }

            if (activeCount == 0)
            {
                Label empty = new Label();
                empty.Text = "当前没有启用模组";
                empty.AutoSize = false;
                empty.Height = 88;
                empty.TextAlign = ContentAlignment.MiddleCenter;
                empty.ForeColor = Theme.Faint;
                empty.Font = Theme.UiFont(9F, FontStyle.Regular);
                empty.BackColor = Theme.Band;
                activeFlow.Controls.Add(empty);
            }

            contentSplit.Panel2Collapsed = inactive.Count == 0;
            if (inactive.Count > 0 && contentSplit.SplitterDistance < 320)
            {
                int maximum = contentSplit.Height -
                    contentSplit.Panel2MinSize -
                    contentSplit.SplitterWidth;
                if (maximum >= contentSplit.Panel1MinSize)
                {
                    contentSplit.SplitterDistance = Math.Max(
                        contentSplit.Panel1MinSize,
                        Math.Min(maximum, contentSplit.Height / 2));
                }
            }
            activeSectionHint.Text = activeCount + " 个 · 拖动或使用上下按钮";
            inactiveSectionHint.Text = inactive.Count + " 个";
            activeFlow.ResumeLayout(true);
            inactiveFlow.ResumeLayout(true);
            activeFlow.AutoScroll = true;
            inactiveFlow.AutoScroll = true;
            ResizeRows(activeFlow);
            ResizeRows(inactiveFlow);
            activeFlow.PerformLayout();
            inactiveFlow.PerformLayout();
            ResetActiveScrollToTop();
            if (IsHandleCreated)
            {
                BeginInvoke((Action)delegate
                {
                    refreshButton.Focus();
                    ResetActiveScrollToTop();
                });
            }
            scrollResetTimer.Stop();
            scrollResetTimer.Start();
        }

        private void WireRow(ModRowControl row)
        {
            row.MoveUpRequested += delegate(ModInfo mod) { MoveRow(mod.Id, -1); };
            row.MoveDownRequested += delegate(ModInfo mod) { MoveRow(mod.Id, 1); };
            row.ToggleRequested += delegate(ModInfo mod) { ToggleRow(mod.Id); };
            row.DropRequested += HandleDrop;
        }

        private static void ClearRows(Control parent)
        {
            Control[] controls = new Control[parent.Controls.Count];
            parent.Controls.CopyTo(controls, 0);
            foreach (Control control in controls)
            {
                parent.Controls.Remove(control);
                control.Dispose();
            }
        }

        private void ResizeRows(Control flow)
        {
            if (flow == null)
            {
                return;
            }
            int width = Math.Max(420, flow.ClientSize.Width - 24);
            foreach (Control control in flow.Controls)
            {
                control.Width = width;
            }
        }

        private void MoveRow(string id, int delta)
        {
            int index = activeIds.IndexOf(id);
            int next = index + delta;
            if (index < 0 || next < 0 || next >= activeIds.Count)
            {
                return;
            }
            string temp = activeIds[index];
            activeIds[index] = activeIds[next];
            activeIds[next] = temp;
            SetDirty();
            RenderRows();
        }

        private void ToggleRow(string id)
        {
            if (activeIds.Contains(id, StringComparer.OrdinalIgnoreCase))
            {
                activeIds.RemoveAll(
                    activeId => string.Equals(
                        activeId,
                        id,
                        StringComparison.OrdinalIgnoreCase));
            }
            else
            {
                activeIds.Add(id);
            }
            SetDirty();
            RenderRows();
        }

        private void HandleDrop(string draggedId, ModInfo target, bool before)
        {
            int from = activeIds.IndexOf(draggedId);
            int to = activeIds.IndexOf(target.Id);
            if (from < 0 || to < 0 || from == to)
            {
                return;
            }
            int insert = to + (before ? 0 : 1);
            string dragged = activeIds[from];
            activeIds.RemoveAt(from);
            if (from < insert)
            {
                insert--;
            }
            insert = Math.Max(0, Math.Min(activeIds.Count, insert));
            activeIds.Insert(insert, dragged);
            SetDirty();
            RenderRows();
        }

        private void SetDirty()
        {
            dirty = true;
            syncLabel.Text = "有尚未应用的更改";
            statusDot.DotColor = Theme.Accent;
            statusDot.Invalidate();
            UpdateButtons();
            UpdateNotice();
        }

        private void UpdateButtons()
        {
            Theme.EnableButton(applyButton, !loading && dirty);
            refreshButton.Enabled = !loading;
            chooseConfigButton.Enabled = !loading;
            if (applyButton.Tag != null && (bool)applyButton.Tag)
            {
                applyButton.BackColor = !loading && dirty
                    ? Theme.Accent
                    : Theme.DisabledSurface;
            }
        }

        private void UpdateNotice()
        {
            List<string> messages = new List<string>();
            if (!string.IsNullOrWhiteSpace(loadWarning))
            {
                messages.Add(loadWarning);
            }
            if (activeIds.Contains(JackAndJillId, StringComparer.OrdinalIgnoreCase) &&
                (activeIds.Count == 0 ||
                 !string.Equals(activeIds[0], JackAndJillId, StringComparison.OrdinalIgnoreCase)))
            {
                messages.Add(
                    "Jack & Jill Full Character Replacement 要求排在第一位，当前顺序可能无法生效。");
            }
            noticeLabel.Text = string.Join(Environment.NewLine, messages.ToArray());
            bool show = messages.Count > 0;
            noticePanel.Visible = show;
            root.RowStyles[2].Height = show ? 52F : 0F;
            root.PerformLayout();
        }

        private async Task ApplyAsync()
        {
            if (!dirty || loading)
            {
                return;
            }
            if (activeIds.Count == 0 &&
                MessageBox.Show(
                    "当前没有启用任何模组，仍要应用吗？",
                    "ARK Mod Order",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning) != DialogResult.Yes)
            {
                return;
            }

            SetLoading(true, "正在写入配置");
            try
            {
                List<string> order = new List<string>(activeIds);
                string backup = await Task.Run(
                    () => repository.WriteActiveMods(order));
                dirty = false;
                syncLabel.Text = "顺序已写入，下次启动游戏生效";
                statusDot.DotColor = Theme.Green;
                statusDot.Invalidate();
                UpdateButtons();
                UpdateNotice();
                MessageBox.Show(
                    string.IsNullOrWhiteSpace(backup)
                        ? "顺序没有变化。"
                        : "顺序已写入。\r\n\r\n备份：" + backup,
                    "ARK Mod Order",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                AppLog.Write(ex);
                MessageBox.Show(
                    ex.Message,
                    "写入失败",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                SetLoading(false, null);
            }
        }

        private async Task ChooseConfigAsync()
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "选择 GameUserSettings.ini";
                dialog.Filter =
                    "ARK 配置 (GameUserSettings.ini)|GameUserSettings.ini";
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }
                if (!string.Equals(
                    Path.GetFileName(dialog.FileName),
                    "GameUserSettings.ini",
                    StringComparison.OrdinalIgnoreCase))
                {
                    MessageBox.Show(
                        "这里只能选择游戏实际使用的 GameUserSettings.ini。\r\n" +
                        "备份文件请在“备份管理”中查看。",
                        "配置路径无效",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }
                try
                {
                    repository.SetConfigPath(dialog.FileName);
                    await LoadDataAsync(false, true);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        ex.Message,
                        "配置无效",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
        }

        private void SetLoading(bool value, string message)
        {
            loading = value;
            if (!string.IsNullOrWhiteSpace(message))
            {
                syncLabel.Text = message;
            }
            if (value)
            {
                statusDot.DotColor = Theme.Accent;
                statusDot.Invalidate();
            }
            UpdateButtons();
        }

        private void SetStatus(string text, Color color)
        {
            syncLabel.Text = text;
            statusDot.DotColor = color;
            statusDot.Invalidate();
        }

        private void MainFormClosing(object sender, FormClosingEventArgs eventargs)
        {
            if (dirty &&
                MessageBox.Show(
                    "还有尚未应用的排序更改，确定退出吗？",
                    "ARK Mod Order",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question) != DialogResult.Yes)
            {
                eventargs.Cancel = true;
            }
        }
    }
}
