using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace ArkModOrder
{
    internal sealed class BackupManagerForm : Form
    {
        private readonly ArkRepository repository;
        private readonly DataGridView backupGrid;
        private readonly Label summaryLabel;
        private readonly Button closeButton;

        public BackupManagerForm(ArkRepository repository)
        {
            this.repository = repository;
            Text = "备份管理";
            Icon applicationIcon = Theme.LoadApplicationIcon();
            if (applicationIcon != null)
            {
                Icon = applicationIcon;
            }
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(860, 520);
            MinimumSize = new Size(680, 400);
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            Font = Theme.UiFont(9F, FontStyle.Regular);
            AutoScaleMode = AutoScaleMode.Dpi;

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 2;
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 56F));
            root.BackColor = Theme.Background;
            root.Padding = new Padding(14, 14, 14, 10);
            Controls.Add(root);

            backupGrid = new DataGridView();
            backupGrid.Dock = DockStyle.Fill;
            backupGrid.AllowUserToAddRows = false;
            backupGrid.AllowUserToDeleteRows = false;
            backupGrid.AllowUserToResizeRows = false;
            backupGrid.ReadOnly = true;
            backupGrid.RowHeadersVisible = false;
            backupGrid.MultiSelect = false;
            backupGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            backupGrid.BackgroundColor = Theme.Surface;
            backupGrid.BorderStyle = BorderStyle.None;
            backupGrid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            backupGrid.GridColor = Theme.Border;
            backupGrid.EnableHeadersVisualStyles = false;
            backupGrid.ColumnHeadersHeight = 42;
            backupGrid.ColumnHeadersHeightSizeMode =
                DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            backupGrid.RowTemplate.Height = 44;
            backupGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            backupGrid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Theme.SurfaceSoft,
                ForeColor = Theme.Muted,
                SelectionBackColor = Theme.SurfaceSoft,
                SelectionForeColor = Theme.Muted,
                Font = Theme.UiFont(8.4F, FontStyle.Bold),
                Alignment = DataGridViewContentAlignment.MiddleLeft,
                Padding = new Padding(8, 0, 8, 0)
            };
            backupGrid.DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Theme.Surface,
                ForeColor = Theme.Text,
                SelectionBackColor = Theme.Selection,
                SelectionForeColor = Theme.Text,
                Font = Theme.UiFont(8.8F, FontStyle.Regular),
                Padding = new Padding(8, 0, 8, 0)
            };
            backupGrid.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Theme.SurfaceSoft,
                ForeColor = Theme.Text,
                SelectionBackColor = Theme.Selection,
                SelectionForeColor = Theme.Text,
                Font = Theme.UiFont(8.8F, FontStyle.Regular),
                Padding = new Padding(8, 0, 8, 0)
            };
            root.Controls.Add(backupGrid, 0, 0);

            DataGridViewTextBoxColumn fileNameColumn =
                new DataGridViewTextBoxColumn();
            fileNameColumn.Name = "FileName";
            fileNameColumn.HeaderText = "备份文件名称";
            fileNameColumn.FillWeight = 62F;
            fileNameColumn.SortMode = DataGridViewColumnSortMode.NotSortable;
            backupGrid.Columns.Add(fileNameColumn);

            DataGridViewTextBoxColumn timeColumn =
                new DataGridViewTextBoxColumn();
            timeColumn.Name = "BackupTime";
            timeColumn.HeaderText = "备份时间";
            timeColumn.FillWeight = 25F;
            timeColumn.SortMode = DataGridViewColumnSortMode.NotSortable;
            backupGrid.Columns.Add(timeColumn);

            DataGridViewTextBoxColumn sizeColumn =
                new DataGridViewTextBoxColumn();
            sizeColumn.Name = "FileSize";
            sizeColumn.HeaderText = "大小";
            sizeColumn.FillWeight = 13F;
            sizeColumn.SortMode = DataGridViewColumnSortMode.NotSortable;
            backupGrid.Columns.Add(sizeColumn);

            DataGridViewButtonColumn deleteColumn =
                new DataGridViewButtonColumn();
            deleteColumn.Name = "Delete";
            deleteColumn.HeaderText = "";
            deleteColumn.Text = "删除";
            deleteColumn.UseColumnTextForButtonValue = true;
            deleteColumn.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            deleteColumn.Width = 86;
            deleteColumn.FlatStyle = FlatStyle.Flat;
            deleteColumn.DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Theme.RedSoft,
                ForeColor = Theme.Red,
                SelectionBackColor = Color.FromArgb(252, 224, 222),
                SelectionForeColor = Theme.Red,
                Font = Theme.UiFont(8.2F, FontStyle.Regular),
                Alignment = DataGridViewContentAlignment.MiddleCenter,
                Padding = new Padding(2)
            };
            backupGrid.Columns.Add(deleteColumn);
            backupGrid.CellContentClick += BackupGridCellContentClick;

            Panel footer = new Panel();
            footer.Dock = DockStyle.Fill;
            footer.BackColor = Theme.Background;
            root.Controls.Add(footer, 0, 1);

            summaryLabel = new Label();
            summaryLabel.AutoSize = false;
            summaryLabel.Dock = DockStyle.Left;
            summaryLabel.Width = 430;
            summaryLabel.TextAlign = ContentAlignment.MiddleLeft;
            summaryLabel.ForeColor = Theme.Faint;
            summaryLabel.Font = Theme.UiFont(8F, FontStyle.Regular);
            footer.Controls.Add(summaryLabel);

            closeButton = Theme.MakeButton("关闭", false);
            closeButton.Size = new Size(88, 36);
            closeButton.Dock = DockStyle.Right;
            closeButton.Margin = new Padding(0);
            closeButton.Click += delegate { Close(); };
            footer.Controls.Add(closeButton);
            CancelButton = closeButton;

            RefreshBackupList();
        }

        private void RefreshBackupList()
        {
            backupGrid.Rows.Clear();
            List<BackupInfo> backups = repository.ListBackups();
            foreach (BackupInfo backup in backups)
            {
                int rowIndex = backupGrid.Rows.Add(
                    backup.FileName,
                    backup.BackupTime.ToString(
                        "yyyy-MM-dd HH:mm:ss",
                        CultureInfo.CurrentCulture),
                    (backup.FileSize / 1024D).ToString(
                        "0.##",
                        CultureInfo.CurrentCulture) + " KB",
                    "删除");
                backupGrid.Rows[rowIndex].Tag = backup;
            }
            summaryLabel.Text = backups.Count == 0
                ? "暂无备份"
                : "共 " + backups.Count + " 份备份";
            backupGrid.ClearSelection();
        }

        private void BackupGridCellContentClick(
            object sender,
            DataGridViewCellEventArgs eventargs)
        {
            if (eventargs.RowIndex < 0 ||
                eventargs.ColumnIndex != backupGrid.Columns["Delete"].Index)
            {
                return;
            }
            BackupInfo backup =
                backupGrid.Rows[eventargs.RowIndex].Tag as BackupInfo;
            if (backup == null)
            {
                return;
            }
            if (MessageBox.Show(
                "确定删除这个备份吗？\r\n\r\n" + backup.FileName,
                "删除备份",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            {
                return;
            }
            try
            {
                repository.DeleteBackup(backup.FileName);
                RefreshBackupList();
                summaryLabel.Text = "备份已删除";
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "删除失败",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
    }
}
