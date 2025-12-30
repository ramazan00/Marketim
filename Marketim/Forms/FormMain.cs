using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using Marketim.Hardware;
using Marketim.Models;
using Marketim.Services;

namespace Marketim.Forms
{
    public class FormMain : Form

    {
        private readonly CultureInfo tr = new CultureInfo("tr-TR");

        // UI
        private MenuStrip menu = new MenuStrip();
        private ToolStripMenuItem mProducts = new ToolStripMenuItem("Ürünler");
        private ToolStripMenuItem mSettings = new ToolStripMenuItem("Ayarlar");
        private ToolStripMenuItem mLogout = new ToolStripMenuItem("Çıkış");

        private TextBox txtBarcode = new TextBox();
        private Button btnRemoveLine = new Button();
        private Button btnClear = new Button();
        private DataGridView grid = new DataGridView();

        private Label lblUser = new Label();
        private Label lblTotal = new Label();
        private Button btnCash = new Button();
        private Button btnCard = new Button();

        private FlowLayoutPanel quickPanel = new FlowLayoutPanel();

        // Cart
        private DataTable cart = new DataTable();

        public FormMain()
        {
            Text = "Marketim POS";
            WindowState = FormWindowState.Maximized;
            StartPosition = FormStartPosition.CenterScreen;

            BuildMenu();
            BuildUi();

            InitCartTable();
            BindGrid();

            RefreshUserLabel();
            UpdateTotals();
            BuildDefaultQuickButtons(); // istersen DB’den de beslersin
        }

        private void BuildMenu()
        {
            menu.Dock = DockStyle.Top;

            mProducts.Click += (_, __) =>
            {
                using var f = new FormProducts();
                f.ShowDialog(this);
            };

            mSettings.Click += (_, __) =>
            {
                using var f = new FormSettings();
                f.ShowDialog(this);
            };

            mLogout.Click += (_, __) =>
            {
                AuthService.Logout();
                Close();
            };

            menu.Items.Add(mProducts);
            menu.Items.Add(mSettings);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(mLogout);

            Controls.Add(menu);
        }

        private void BuildUi()
        {
            AutoScaleMode = AutoScaleMode.Dpi;
            KeyPreview = true;

            var content = new Panel { Dock = DockStyle.Fill };
            Controls.Add(content);
            content.BringToFront();
            menu.BringToFront();

            // ROOT: Left (grid) + Right (total/pay/quick)
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(10)
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 72));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
            content.Controls.Add(root);

            // LEFT
            var left = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2
            };
            left.RowStyles.Add(new RowStyle(SizeType.Absolute, 86));
            left.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.Controls.Add(left, 0, 0);

            // Top bar
            var topBar = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 2,
                Padding = new Padding(0, 0, 0, 6)
            };
            topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));
            topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
            topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));

            topBar.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
            topBar.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            left.Controls.Add(topBar, 0, 0);

            var lblB = new Label
            {
                Text = "Barkod",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };
            topBar.Controls.Add(lblB, 0, 0);
            topBar.SetColumnSpan(lblB, 2);

            txtBarcode.Dock = DockStyle.Fill;
            txtBarcode.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            topBar.Controls.Add(txtBarcode, 1, 1);

            btnRemoveLine.Text = "Satırı Sil (Del)";
            btnRemoveLine.Dock = DockStyle.Fill;
            topBar.Controls.Add(btnRemoveLine, 2, 1);

            btnClear.Text = "Sepeti Temizle (F6)";
            btnClear.Dock = DockStyle.Fill;
            topBar.Controls.Add(btnClear, 3, 1);

            // GRID
            grid.Dock = DockStyle.Fill;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.RowHeadersVisible = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.ScrollBars = ScrollBars.Both;
            grid.Font = new Font("Segoe UI", 11);
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            left.Controls.Add(grid, 0, 1);

            // RIGHT
            var right = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.WhiteSmoke,
                ColumnCount = 1,
                RowCount = 5,
                Padding = new Padding(10)
            };
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 100));
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 120));
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            right.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.Controls.Add(right, 1, 0);

            lblUser.Dock = DockStyle.Fill;
            lblUser.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            lblUser.TextAlign = ContentAlignment.MiddleLeft;
            right.Controls.Add(lblUser, 0, 0);

            lblTotal.Dock = DockStyle.Fill;
            lblTotal.TextAlign = ContentAlignment.MiddleCenter;
            lblTotal.Font = new Font("Segoe UI", 28, FontStyle.Bold);
            lblTotal.BackColor = Color.White;
            lblTotal.BorderStyle = BorderStyle.FixedSingle;
            right.Controls.Add(lblTotal, 0, 1);

            var payPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1
            };
            payPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            payPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            right.Controls.Add(payPanel, 0, 2);

            btnCash.Text = "NAKİT (F9)";
            btnCash.Dock = DockStyle.Fill;
            btnCash.Font = new Font("Segoe UI", 16, FontStyle.Bold);
            btnCash.BackColor = Color.Honeydew;

            btnCard.Text = "KART (F10)";
            btnCard.Dock = DockStyle.Fill;
            btnCard.Font = new Font("Segoe UI", 16, FontStyle.Bold);
            btnCard.BackColor = Color.AliceBlue;

            payPanel.Controls.Add(btnCash, 0, 0);
            payPanel.Controls.Add(btnCard, 1, 0);

            var quickTitle = new Label
            {
                Text = "Hızlı Tuşlar",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft
            };
            right.Controls.Add(quickTitle, 0, 3);

            quickPanel.Dock = DockStyle.Fill;
            quickPanel.AutoScroll = true;
            quickPanel.WrapContents = true;
            quickPanel.FlowDirection = FlowDirection.LeftToRight;
            right.Controls.Add(quickPanel, 0, 4);

            // Events
            txtBarcode.KeyDown += TxtBarcode_KeyDown;
            btnClear.Click += (_, __) => ClearCart();
            btnRemoveLine.Click += (_, __) => RemoveSelectedLine();

            btnCard.Click += (_, __) => CompleteSale("Card");

            btnCash.Click += (_, __) =>
            {
                var total = CalcGrandTotal();
                if (total <= 0) { MessageBox.Show("Sepet boş."); return; }

                using var dlg = new FormCashPayment(total);
                if (dlg.ShowDialog(this) == DialogResult.OK)
                    CompleteSale("Cash", dlg.ReceivedAmount, dlg.ChangeAmount);
            };

            KeyDown += FormMain_KeyDown;

            Shown += (_, __) =>
            {
                txtBarcode.Focus();
                txtBarcode.SelectAll();
            };
        }

        private void InitCartTable()
        {
            cart = new DataTable();
            cart.Columns.Add("Barcode", typeof(string));
            cart.Columns.Add("Name", typeof(string));
            cart.Columns.Add("Qty", typeof(double));
            cart.Columns.Add("Price", typeof(double));
            cart.Columns.Add("VatRate", typeof(int));
            cart.Columns.Add("LineTotal", typeof(double)); // Qty*Price
        }

        private void BindGrid()
        {
            grid.DataSource = cart;

            if (grid.Columns["Barcode"] != null) grid.Columns["Barcode"].HeaderText = "Barkod";
            if (grid.Columns["Name"] != null) grid.Columns["Name"].HeaderText = "Ürün";
            if (grid.Columns["Qty"] != null) grid.Columns["Qty"].HeaderText = "Miktar";
            if (grid.Columns["Price"] != null) grid.Columns["Price"].HeaderText = "Fiyat";
            if (grid.Columns["VatRate"] != null) grid.Columns["VatRate"].HeaderText = "KDV%";
            if (grid.Columns["LineTotal"] != null) grid.Columns["LineTotal"].HeaderText = "Tutar";

            if (grid.Columns["Price"] != null) grid.Columns["Price"].DefaultCellStyle.Format = "N2";
            if (grid.Columns["Qty"] != null) grid.Columns["Qty"].DefaultCellStyle.Format = "N3";
            if (grid.Columns["LineTotal"] != null) grid.Columns["LineTotal"].DefaultCellStyle.Format = "N2";

            ApplyGridLayout();
        }

        private void ApplyGridLayout()
        {
            try
            {
                if (grid == null || grid.IsDisposed) return;
                if (!IsHandleCreated) return;
                if (grid.Columns == null || grid.Columns.Count == 0) return;

                void Min(string colName, int minWidth)
                {
                    var col = grid.Columns.Contains(colName) ? grid.Columns[colName] : null;
                    if (col != null) col.MinimumWidth = minWidth;
                }

                Min("Barcode", 110);
                Min("Name", 240);
                Min("Qty", 90);
                Min("Price", 90);
                Min("VatRate", 70);
                Min("LineTotal", 110);
            }
            catch
            {
                // UI hazır değilken patlamasın; ilk Shown'da tekrar çağıracağız.
            }
        }


        private void RefreshUserLabel()
        {
            var u = AuthService.CurrentUser;
            lblUser.Text = u == null ? "Kullanıcı: -" : $"Kullanıcı: {u.Username}";

        }

        private void TxtBarcode_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                var code = (txtBarcode.Text ?? "").Trim();
                txtBarcode.Clear();
                if (!string.IsNullOrWhiteSpace(code))
                    AddByBarcode(code);
            }
        }

        private void FormMain_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F6)
            {
                e.SuppressKeyPress = true;
                ClearCart();
            }
            else if (e.KeyCode == Keys.Delete)
            {
                e.SuppressKeyPress = true;
                RemoveSelectedLine();
            }
            else if (e.KeyCode == Keys.F9)
            {
                e.SuppressKeyPress = true;
                btnCash.PerformClick();
            }
            else if (e.KeyCode == Keys.F10)
            {
                e.SuppressKeyPress = true;
                btnCard.PerformClick();
            }
        }

        private void AddByBarcode(string barcode)
        {
            var p = FindProductByBarcode(barcode);
            if (p == null)
            {
                System.Media.SystemSounds.Beep.Play();
                MessageBox.Show("Ürün bulunamadı: " + barcode, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            AddToCart(p.Barcode, p.Name, p.IsWeighed ? 1.000 : 1.000, p.SellPrice, p.VatRate);
        }

        private void AddToCart(string barcode, string name, double qty, double price, int vatRate)
        {
            // Aynı barkod varsa miktarı artır
            var existing = cart.AsEnumerable()
                .FirstOrDefault(r => string.Equals(r.Field<string>("Barcode"), barcode, StringComparison.OrdinalIgnoreCase));

            if (existing != null)
            {
                var oldQty = existing.Field<double>("Qty");
                var newQty = oldQty + qty;
                existing["Qty"] = newQty;
                existing["LineTotal"] = newQty * price;
            }
            else
            {
                var row = cart.NewRow();
                row["Barcode"] = barcode;
                row["Name"] = name;
                row["Qty"] = qty;
                row["Price"] = price;
                row["VatRate"] = vatRate;
                row["LineTotal"] = qty * price;
                cart.Rows.Add(row);
            }

            UpdateTotals();
        }

        private void RemoveSelectedLine()
        {
            if (grid.CurrentRow == null) return;
            if (grid.CurrentRow.Index < 0) return;

            grid.Rows.RemoveAt(grid.CurrentRow.Index);
            UpdateTotals();
        }

        private void ClearCart()
        {
            cart.Rows.Clear();
            UpdateTotals();
            txtBarcode.Focus();
            txtBarcode.SelectAll();
        }

        private double CalcGrandTotal()
        {
            double total = 0;
            foreach (DataRow r in cart.Rows)
                total += Convert.ToDouble(r["LineTotal"]);
            return total;
        }

        private void UpdateTotals()
        {
            var total = CalcGrandTotal();
            lblTotal.Text = total.ToString("N2", tr) + " ₺";
        }

        private void BuildDefaultQuickButtons()
        {
            quickPanel.Controls.Clear();

            // Örnek hızlı tuşlar (istersen DB’den çekersin)
            AddQuickButton("Ekmek", "FAST_EKMEK", 1, 12.50, 1);
            AddQuickButton("Poşet", "FAST_POSET", 1, 1.00, 20);
            AddQuickButton("Su 0.5", "FAST_SU05", 1, 6.00, 1);
        }

        private void AddQuickButton(string title, string barcode, double qty, double price, int vatRate)
        {
            var btn = new Button
            {
                Text = title + "\n" + price.ToString("N2", tr) + " ₺",
                Width = 150,
                Height = 90,
                Margin = new Padding(6),
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                BackColor = Color.White
            };

            btn.Click += (_, __) =>
            {
                AddToCart(barcode, title, qty, price, vatRate);
                txtBarcode.Focus();
                txtBarcode.SelectAll();
            };

            quickPanel.Controls.Add(btn);
        }

        private void CompleteSale(string paymentType, double? cashReceived = null, double? cashChange = null)
        {
            if (cart.Rows.Count == 0)
            {
                MessageBox.Show("Sepet boş.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (!PermissionService.Has(Db.Perm.SaleMake))
            {
                MessageBox.Show("Satış için yetkin yok.", "Yetki", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var sale = new Sale
            {
                PaymentType = paymentType
            };

            if (paymentType == "Cash" && cashReceived.HasValue && cashChange.HasValue)
                sale.Note = $"Alınan:{cashReceived.Value:N2} ParaÜstü:{cashChange.Value:N2}";

            foreach (DataRow r in cart.Rows)
            {
                sale.Items.Add(new SaleItem
                {
                    BarcodeSnapshot = Convert.ToString(r["Barcode"]) ?? "",
                    NameSnapshot = Convert.ToString(r["Name"]) ?? "",
                    Qty = Convert.ToDouble(r["Qty"]),
                    UnitPrice = Convert.ToDouble(r["Price"]),
                    VatRate = Convert.ToInt32(r["VatRate"])
                });
            }

            var saleId = PosService.SaveSale(sale);

            // Fiş + çekmece + kesme
            try
            {
                var printerName = Db.GetSetting("PrinterName", "").Trim();
                if (!string.IsNullOrWhiteSpace(printerName))
                {
                    var cashier = AuthService.CurrentUser?.Username ?? "-";

                    var bytes = ReceiptBuilder.BuildReceiptBytes(
                        sale.SaleNo,
                        DateTime.Now,
                        cashier,
                        sale.Items,
                        sale.SubTotal,
                        sale.VatTotal,
                        sale.GrandTotal,
                        cashReceived,
                        cashChange
                    );

                    EscPosPrinter.PrintRaw(printerName, bytes);

                    if (Db.GetSetting("CashDrawerEnabled", "1") == "1")
                        EscPosPrinter.OpenCashDrawer(printerName);

                    if (Db.GetSetting("CutPaperEnabled", "1") == "1")
                        EscPosPrinter.Cut(printerName);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Fiş yazdırma hatası:\n" + ex.Message, "Yazıcı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            MessageBox.Show(
                $"Satış tamamlandı.\nFiş No: {sale.SaleNo}\nTutar: {sale.GrandTotal:N2} ₺",
                "Satış",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information
            );

            ClearCart();
        }
        private Product? FindProductByBarcode(string barcode)
        {
            using var conn = Db.OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
SELECT Id, Barcode, Name, SellPrice, VatRate, UnitType, IFNULL(StockQty,0) as StockQty, IFNULL(IsWeighed,0) as IsWeighed
FROM Products
WHERE IsActive = 1 AND Barcode = $b
LIMIT 1;";
            cmd.Parameters.AddWithValue("$b", barcode);

            using var rd = cmd.ExecuteReader();
            if (!rd.Read()) return null;

            return new Product
            {
                Id = rd.GetInt64(0),
                Barcode = rd.IsDBNull(1) ? "" : rd.GetString(1),
                Name = rd.IsDBNull(2) ? "" : rd.GetString(2),
                SellPrice = rd.IsDBNull(3) ? 0 : rd.GetDouble(3),
                VatRate = rd.IsDBNull(4) ? 20 : rd.GetInt32(4),
                UnitType = rd.IsDBNull(5) ? "Adet" : rd.GetString(5),
                StockQty = rd.IsDBNull(6) ? 0 : rd.GetDouble(6),
                IsWeighed = !rd.IsDBNull(7) && rd.GetInt32(7) == 1
            };
        }

    }
}
