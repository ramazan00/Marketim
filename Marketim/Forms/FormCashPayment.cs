using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace Marketim.Forms
{
    public class FormCashPayment : Form
    {
        private readonly double _total;
        private readonly CultureInfo _tr = new CultureInfo("tr-TR");

        private Label lblTotal = new Label();
        private TextBox txtReceived = new TextBox();
        private Label lblChange = new Label();
        private Button btnOk = new Button();
        private Button btnCancel = new Button();

        public double ReceivedAmount { get; private set; }
        public double ChangeAmount { get; private set; }

        public FormCashPayment(double total)
        {
            _total = total;

            Text = "Nakit Ödeme";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(420, 240);
            Font = new Font("Segoe UI", 10);

            BuildUi();
            UpdateChange();
        }

        private void BuildUi()
        {
            var title = new Label
            {
                Text = "Nakit Ödeme",
                Dock = DockStyle.Top,
                Height = 50,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 16, FontStyle.Bold)
            };
            Controls.Add(title);

            var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 10, 24, 16) };
            Controls.Add(panel);

            lblTotal.Text = $"Toplam: {_total.ToString("N2", _tr)} ₺";
            lblTotal.AutoSize = false;
            lblTotal.Height = 32;
            lblTotal.Dock = DockStyle.Top;
            lblTotal.TextAlign = ContentAlignment.MiddleCenter;
            lblTotal.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            panel.Controls.Add(lblTotal);

            var lblR = new Label { Text = "Alınan Para", AutoSize = true, Top = 66, Left = 0 };
            panel.Controls.Add(lblR);

            txtReceived.SetBounds(0, 88, 360, 32);
            txtReceived.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            txtReceived.Text = _total.ToString("N2", _tr);
            panel.Controls.Add(txtReceived);

            lblChange.AutoSize = false;
            lblChange.SetBounds(0, 132, 360, 34);
            lblChange.TextAlign = ContentAlignment.MiddleCenter;
            lblChange.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            panel.Controls.Add(lblChange);

            btnOk.Text = "Onayla (Enter)";
            btnOk.SetBounds(0, 178, 175, 38);
            btnOk.BackColor = Color.Honeydew;

            btnCancel.Text = "İptal (Esc)";
            btnCancel.SetBounds(185, 178, 175, 38);

            panel.Controls.Add(btnOk);
            panel.Controls.Add(btnCancel);

            AcceptButton = btnOk;
            CancelButton = btnCancel;

            btnOk.Click += (_, __) => Confirm();
            btnCancel.Click += (_, __) => { DialogResult = DialogResult.Cancel; Close(); };

            txtReceived.TextChanged += (_, __) => UpdateChange();
            txtReceived.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Escape)
                {
                    e.SuppressKeyPress = true;
                    DialogResult = DialogResult.Cancel;
                    Close();
                }
            };

            Shown += (_, __) =>
            {
                txtReceived.Focus();
                txtReceived.SelectAll();
            };
        }

        private void UpdateChange()
        {
            var received = ParseMoney(txtReceived.Text);
            var change = received - _total;

            lblChange.Text = change >= 0
                ? $"Para Üstü: {change.ToString("N2", _tr)} ₺"
                : $"Eksik: {Math.Abs(change).ToString("N2", _tr)} ₺";

            lblChange.ForeColor = change >= 0 ? Color.DarkGreen : Color.Firebrick;
        }

        private void Confirm()
        {
            var received = ParseMoney(txtReceived.Text);
            var diff = received - _total;

            if (received <= 0)
            {
                MessageBox.Show("Alınan para geçersiz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (diff < 0)
            {
                MessageBox.Show("Alınan para toplamdan düşük.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            ReceivedAmount = received;
            ChangeAmount = diff;

            DialogResult = DialogResult.OK;
            Close();
        }

        private double ParseMoney(string s)
        {
            s = (s ?? "").Trim();

            // TR formatı: 1.234,56
            if (double.TryParse(s, NumberStyles.Any, _tr, out var v))
                return v;

            // kullanıcı bazen 1234.56 yazar
            if (double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out v))
                return v;

            return 0;
        }
    }
}
