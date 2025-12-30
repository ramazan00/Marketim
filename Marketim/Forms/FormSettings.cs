using System;
using System.Drawing;
using System.Windows.Forms;
using Marketim.Services;

namespace Marketim.Forms
{
    public partial class FormSettings : Form
    {
        private TextBox txtCompany = new TextBox();
        private TextBox txtAddress = new TextBox();
        private TextBox txtPhone = new TextBox();
        private TextBox txtPrinter = new TextBox();
        private TextBox txtFooter = new TextBox();
        private TextBox txtBackupFolder = new TextBox();
        private CheckBox chkAutoBackup = new CheckBox();

        private Button btnSave = new Button();
        private Button btnBackupNow = new Button();

        public FormSettings()
        {
            Text = "Ayarlar";
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(720, 520);
            Font = new Font("Segoe UI", 10);

            BuildUi();
            LoadSettings();
        }

        private void BuildUi()
        {
            var root = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12) };
            Controls.Add(root);

            var form = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                ColumnCount = 2,
                AutoSize = true
            };
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70));
            root.Controls.Add(form);

            AddRow(form, "Firma Adı", txtCompany);
            AddRow(form, "Adres", txtAddress);
            AddRow(form, "Telefon", txtPhone);
            AddRow(form, "Yazıcı Adı (PrinterName)", txtPrinter);
            AddRow(form, "Fiş Alt Notu", txtFooter);
            AddRow(form, "Yedek Klasörü", txtBackupFolder);

            chkAutoBackup.Text = "Otomatik yedek aktif (şimdilik sadece ayar kaydı)";
            chkAutoBackup.AutoSize = true;
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            form.Controls.Add(new Label { Text = "", AutoSize = true }, 0, form.RowCount);
            form.Controls.Add(chkAutoBackup, 1, form.RowCount);
            form.RowCount++;

            var btns = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(0, 12, 0, 0) };
            root.Controls.Add(btns);

            btnSave.Text = "Kaydet";
            btnSave.Width = 120;
            btnSave.BackColor = Color.Honeydew;

            btnBackupNow.Text = "Şimdi Yedek Al";
            btnBackupNow.Width = 160;

            btns.Controls.Add(btnSave);
            btns.Controls.Add(btnBackupNow);

            btnSave.Click += (_, __) => SaveSettings();
            btnBackupNow.Click += (_, __) => BackupNow();
        }

        private void AddRow(TableLayoutPanel form, string label, Control ctrl)
        {
            ctrl.Dock = DockStyle.Fill;
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            var row = form.RowCount++;
            form.Controls.Add(new Label { Text = label, AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, row);
            form.Controls.Add(ctrl, 1, row);
        }

        private void LoadSettings()
        {
            txtCompany.Text = Db.GetSetting("CompanyName", "Marketim");
            txtAddress.Text = Db.GetSetting("CompanyAddress", "");
            txtPhone.Text = Db.GetSetting("CompanyPhone", "");
            txtPrinter.Text = Db.GetSetting("PrinterName", "");
            txtFooter.Text = Db.GetSetting("ReceiptFooter", "İyi günler dileriz.");
            txtBackupFolder.Text = Db.GetSetting("AutoBackupFolder", "");
            chkAutoBackup.Checked = Db.GetSetting("AutoBackupEnabled", "1") == "1";
        }

        private void SaveSettings()
        {
            if (!PermissionService.Has(Db.Perm.SettingsEdit))
            {
                MessageBox.Show("Ayarlar için yetkin yok.", "Yetki", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            Db.SetSetting("CompanyName", txtCompany.Text.Trim());
            Db.SetSetting("CompanyAddress", txtAddress.Text.Trim());
            Db.SetSetting("CompanyPhone", txtPhone.Text.Trim());
            Db.SetSetting("PrinterName", txtPrinter.Text.Trim());
            Db.SetSetting("ReceiptFooter", txtFooter.Text.Trim());
            Db.SetSetting("AutoBackupFolder", txtBackupFolder.Text.Trim());
            Db.SetSetting("AutoBackupEnabled", chkAutoBackup.Checked ? "1" : "0");

            Db.InsertAudit(AuthService.CurrentUser?.Id, "SETTINGS.SAVE", "Settings", null, null);

            MessageBox.Show("Ayarlar kaydedildi.", "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BackupNow()
        {
            if (!PermissionService.Has(Db.Perm.BackupManual) && !PermissionService.Has(Db.Perm.SettingsEdit))
            {
                MessageBox.Show("Yedek almak için yetkin yok.", "Yetki", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var folder = txtBackupFolder.Text.Trim();
            if (string.IsNullOrWhiteSpace(folder))
            {
                MessageBox.Show("Yedek klasörü boş.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            Db.BackupTo(folder);
            Db.InsertAudit(AuthService.CurrentUser?.Id, "BACKUP.MANUAL", "Db", null, "{\"folder\":\"" + folder.Replace("\"", "") + "\"}");

            MessageBox.Show("Yedek alındı.", "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
