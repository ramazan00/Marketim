using System;
using System.Drawing;
using System.Windows.Forms;
using Marketim.Services;

namespace Marketim.Forms
{
    public partial class FormLogin : Form
    {
        private TextBox txtUser = new TextBox();
        private TextBox txtPass = new TextBox();
        private Button btnLogin = new Button();
        private Label lblInfo = new Label();

        public FormLogin()
        {

            BuildUi();
        }

        private void BuildUi()
        {
            Text = "Marketim POS - Giriş";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(420, 260);
            Font = new Font("Segoe UI", 10);

            var title = new Label
            {
                Text = "Kullanıcı Girişi",
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                Dock = DockStyle.Top,
                Height = 60
            };
            Controls.Add(title);

            var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(30, 10, 30, 10) };
            Controls.Add(panel);

            var lblUser = new Label { Text = "Kullanıcı Adı", AutoSize = true, Top = 10, Left = 0 };
            txtUser.SetBounds(0, 34, 360, 28);

            var lblPass = new Label { Text = "Şifre", AutoSize = true, Top = 74, Left = 0 };
            txtPass.SetBounds(0, 98, 360, 28);
            txtPass.UseSystemPasswordChar = true;

            btnLogin.Text = "Giriş Yap";
            btnLogin.SetBounds(0, 148, 360, 36);

            lblInfo.AutoSize = false;
            lblInfo.SetBounds(0, 194, 360, 40);
            lblInfo.ForeColor = Color.Firebrick;
            lblInfo.TextAlign = ContentAlignment.MiddleCenter;

            panel.Controls.Add(lblUser);
            panel.Controls.Add(txtUser);
            panel.Controls.Add(lblPass);
            panel.Controls.Add(txtPass);
            panel.Controls.Add(btnLogin);
            panel.Controls.Add(lblInfo);

            AcceptButton = btnLogin;

            btnLogin.Click += (_, __) => DoLogin();
            Shown += (_, __) =>
            {
                txtUser.Focus();
                if (string.IsNullOrWhiteSpace(txtUser.Text))
                    txtUser.Text = Db.DefaultAdminUsername;
            };
        }

        private void InitializeComponent()
        {

        }

        private void DoLogin()
        {
            lblInfo.Text = "";

            var u = txtUser.Text.Trim();
            var p = txtPass.Text;

            if (AuthService.Login(u, p, out var err))
            {
                Hide();

                var main = new FormMain();
                main.FormClosed += (_, __) =>
                {
                    AuthService.Logout();
                    Application.Exit();
                };

                main.Show();
            }
            else
            {
                lblInfo.Text = err;
                txtPass.SelectAll();
                txtPass.Focus();
            }
        }
    }
}
