using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Marketim.Services;
using Microsoft.Data.Sqlite;

namespace Marketim.Forms
{
    public partial class FormProducts : Form
    {
        private readonly DataGridView grid = new DataGridView();

        private readonly TextBox txtBarcode = new TextBox();
        private readonly TextBox txtName = new TextBox();
        private readonly NumericUpDown numBuy = new NumericUpDown();
        private readonly NumericUpDown numSell = new NumericUpDown();
        private readonly ComboBox cmbVat = new ComboBox();
        private readonly ComboBox cmbUnit = new ComboBox();
        private readonly NumericUpDown numStock = new NumericUpDown();
        private readonly NumericUpDown numMinStock = new NumericUpDown();
        private readonly CheckBox chkWeighed = new CheckBox();
        private readonly CheckBox chkActive = new CheckBox();

        private readonly Button btnNew = new Button();
        private readonly Button btnSave = new Button();
        private readonly Button btnDeactivate = new Button();
        private readonly Button btnRefresh = new Button();
        private readonly Button btnSearch = new Button();
        private readonly TextBox txtSearch = new TextBox();

        private long? selectedId = null;
        private bool _gridLayoutApplied = false;

        public FormProducts()
        {
            Text = "Ürün Yönetimi";
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;
            Font = new Font("Segoe UI", 10);
            AutoScaleMode = AutoScaleMode.Dpi;
            KeyPreview = true;

            BuildUi();

            // ⚠️ DB yüklemeyi constructor’da yapmıyoruz. UI handle oluşsun, sonra.
            Shown += (_, __) =>
            {
                LoadProducts();
                txtSearch.Focus();
                txtSearch.SelectAll();
            };
        }

        private void BuildUi()
        {
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(12)
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));
            Controls.Add(root);

            // LEFT
            var left = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2
            };
            left.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
            left.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.Controls.Add(left, 0, 0);

            left.Controls.Add(BuildTopBar(), 0, 0);

            var gridHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0) };
            left.Controls.Add(gridHost, 0, 1);

            ConfigureGrid();
            gridHost.Controls.Add(grid);

            // RIGHT
            var right = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(12),
                BackColor = Color.WhiteSmoke,
                AutoScroll = true
            };
            root.Controls.Add(right, 1, 0);

            right.Controls.Add(new Label
            {
                Text = "Ürün Kartı",
                Dock = DockStyle.Top,
                Height = 40,
                Font = new Font("Segoe UI", 13, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft
            });

            right.Controls.Add(BuildRightForm());
            right.Controls.Add(BuildRightButtons());

            // Events
            btnRefresh.Click += (_, __) => LoadProducts();
            btnSearch.Click += (_, __) => LoadProducts(txtSearch.Text.Trim());
            txtSearch.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    LoadProducts(txtSearch.Text.Trim());
                    e.SuppressKeyPress = true;
                }
            };

            btnNew.Click += (_, __) => ClearForm();
            btnSave.Click += (_, __) => SaveProduct();
            btnDeactivate.Click += (_, __) => DeactivateProduct();

            grid.CellDoubleClick += (_, __) => LoadSelectedToForm();
            grid.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    LoadSelectedToForm();
                }
            };
        }

        private Control BuildTopBar()
        {
            var top = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1
            };
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));

            txtSearch.Dock = DockStyle.Fill;
            txtSearch.PlaceholderText = "Barkod / ürün adı ara";
            txtSearch.Margin = new Padding(0, 10, 8, 10);

            btnSearch.Text = "Ara";
            btnSearch.Dock = DockStyle.Fill;
            btnSearch.Margin = new Padding(0, 9, 8, 9);

            btnRefresh.Text = "Yenile";
            btnRefresh.Dock = DockStyle.Fill;
            btnRefresh.Margin = new Padding(0, 9, 0, 9);

            top.Controls.Add(txtSearch, 0, 0);
            top.Controls.Add(btnSearch, 1, 0);
            top.Controls.Add(btnRefresh, 2, 0);
            return top;
        }

        private void ConfigureGrid()
        {
            grid.Dock = DockStyle.Fill;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.RowHeadersVisible = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.ScrollBars = ScrollBars.Both;

            // “İlk satır görünmüyor” fix + stabil görünüm
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersHeight = 34;
            grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
            grid.RowTemplate.Height = 28;

            grid.Font = new Font("Segoe UI", 10.5f);
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10, FontStyle.Bold);

            grid.BackgroundColor = Color.White;
            grid.BorderStyle = BorderStyle.FixedSingle;
            grid.GridColor = Color.Gainsboro;
            grid.DefaultCellStyle.BackColor = Color.White;
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 248, 248);

            // DataSource bağlandıktan SONRA kolonları burada ayarlayacağız (en sağlam yer)
            grid.DataBindingComplete += (_, __) =>
            {
                ApplyGridColumnsSafe();
            };
        }

        private Control BuildRightForm()
        {
            var form = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                ColumnCount = 2,
                RowCount = 10,
                AutoSize = true,
                Padding = new Padding(0, 6, 0, 0)
            };
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64));

            txtBarcode.MaxLength = 32;
            txtName.MaxLength = 120;

            numBuy.DecimalPlaces = 2; numBuy.Maximum = 1_000_000; numBuy.ThousandsSeparator = true;
            numSell.DecimalPlaces = 2; numSell.Maximum = 1_000_000; numSell.ThousandsSeparator = true;

            cmbVat.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbVat.Items.Clear();
            cmbVat.Items.AddRange(new object[] { "1", "10", "20" });
            cmbVat.SelectedItem = "20";

            cmbUnit.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbUnit.Items.Clear();
            cmbUnit.Items.AddRange(new object[] { "Adet", "Kilo" });
            cmbUnit.SelectedItem = "Adet";

            numStock.DecimalPlaces = 3; numStock.Maximum = 1_000_000; numStock.ThousandsSeparator = true;
            numMinStock.DecimalPlaces = 3; numMinStock.Maximum = 1_000_000; numMinStock.ThousandsSeparator = true;

            chkWeighed.Text = "Terazi ürünü (kilo ile satış)";
            chkWeighed.AutoSize = true;

            chkActive.Text = "Aktif";
            chkActive.Checked = true;
            chkActive.AutoSize = true;

            AddRow(form, 0, "Barkod", txtBarcode);
            AddRow(form, 1, "Ürün Adı", txtName);
            AddRow(form, 2, "Alış Fiyatı", numBuy);
            AddRow(form, 3, "Satış Fiyatı", numSell);
            AddRow(form, 4, "KDV (%)", cmbVat);
            AddRow(form, 5, "Birim", cmbUnit);
            AddRow(form, 6, "Stok", numStock);
            AddRow(form, 7, "Min. Stok", numMinStock);

            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            form.Controls.Add(new Label { Text = "", Dock = DockStyle.Fill }, 0, 8);
            form.Controls.Add(chkWeighed, 1, 8);

            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            form.Controls.Add(new Label { Text = "", Dock = DockStyle.Fill }, 0, 9);
            form.Controls.Add(chkActive, 1, 9);

            return form;
        }

        private Control BuildRightButtons()
        {
            var btns = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 64,
                Padding = new Padding(0, 12, 0, 0),
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false
            };

            btnNew.Text = "Yeni";
            btnNew.Width = 90;

            btnSave.Text = "Kaydet";
            btnSave.Width = 120;
            btnSave.BackColor = Color.Honeydew;

            btnDeactivate.Text = "Pasif Yap";
            btnDeactivate.Width = 120;
            btnDeactivate.BackColor = Color.MistyRose;

            btns.Controls.Add(btnNew);
            btns.Controls.Add(btnSave);
            btns.Controls.Add(btnDeactivate);

            return btns;
        }

        private void AddRow(TableLayoutPanel form, int row, string label, Control ctrl)
        {
            form.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));

            var lbl = new Label
            {
                Text = label,
                TextAlign = ContentAlignment.MiddleLeft,
                Dock = DockStyle.Fill,
                Padding = new Padding(0, 6, 0, 0)
            };

            ctrl.Dock = DockStyle.Fill;
            ctrl.Margin = new Padding(0, 4, 0, 4);

            form.Controls.Add(lbl, 0, row);
            form.Controls.Add(ctrl, 1, row);
        }

        private void LoadProducts(string search = "")
        {
            using var conn = Db.OpenConnection();
            using var cmd = conn.CreateCommand();

            if (string.IsNullOrWhiteSpace(search))
            {
                cmd.CommandText = @"
SELECT Id, Barcode, Name, SellPrice, VatRate, UnitType, StockQty, MinStockQty, IsWeighed, IsActive
FROM Products
ORDER BY IsActive DESC, Name ASC
LIMIT 2000;";
            }
            else
            {
                cmd.CommandText = @"
SELECT Id, Barcode, Name, SellPrice, VatRate, UnitType, StockQty, MinStockQty, IsWeighed, IsActive
FROM Products
WHERE (IFNULL(Barcode,'') LIKE $q) OR (Name LIKE $q)
ORDER BY IsActive DESC, Name ASC
LIMIT 2000;";
                cmd.Parameters.AddWithValue("$q", "%" + search + "%");
            }

            using var rd = cmd.ExecuteReader();
            var dt = new DataTable();
            dt.Load(rd);

            // Layout uygulamasını DataBindingComplete yapacak
            _gridLayoutApplied = false;
            grid.DataSource = dt;
        }

        private void ApplyGridColumnsSafe()
        {
            if (_gridLayoutApplied) return;
            if (grid == null || grid.IsDisposed) return;
            if (grid.Columns == null || grid.Columns.Count == 0) return;

            try
            {
                _gridLayoutApplied = true;

                Hide("Id");

                Header("Barcode", "Barkod", 120);
                Header("Name", "Ürün", 220);
                Header("SellPrice", "Satış", 90);
                Header("VatRate", "KDV%", 70);
                Header("UnitType", "Birim", 80);
                Header("StockQty", "Stok", 90);
                Header("MinStockQty", "Min", 80);
                Header("IsWeighed", "Terazi", 70);
                Header("IsActive", "Aktif", 60);

                FormatNumber("SellPrice", "N2");
                AlignRight("SellPrice");

                FormatNumber("StockQty", "N3");
                AlignRight("StockQty");

                FormatNumber("MinStockQty", "N3");
                AlignRight("MinStockQty");

                AlignCenter("IsWeighed");
                AlignCenter("IsActive");
            }
            catch
            {
                // grid henüz tam hazır değilse patlamasın; bir sonraki bindingde tekrar dener.
                _gridLayoutApplied = false;
            }

            void Hide(string name)
            {
                var c = FindCol(name);
                if (c != null) c.Visible = false;
            }

            void Header(string name, string text, int minWidth)
            {
                var c = FindCol(name);
                if (c == null) return;
                c.HeaderText = text;

                // bazı anlarda MinimumWidth ataması patlayabiliyor; safe yapıyoruz
                try { c.MinimumWidth = minWidth; } catch { /* yut */ }
            }

            void FormatNumber(string name, string fmt)
            {
                var c = FindCol(name);
                if (c == null) return;
                try { c.DefaultCellStyle.Format = fmt; } catch { /* yut */ }
            }

            void AlignRight(string name)
            {
                var c = FindCol(name);
                if (c == null) return;
                try { c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight; } catch { /* yut */ }
            }

            void AlignCenter(string name)
            {
                var c = FindCol(name);
                if (c == null) return;
                try { c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter; } catch { /* yut */ }
            }

            DataGridViewColumn? FindCol(string name)
            {
                // Indexer bazen “garip” davranabiliyor; en güvenlisi LINQ
                return grid.Columns
                    .Cast<DataGridViewColumn>()
                    .FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
            }
        }

        private void LoadSelectedToForm()
        {
            if (grid.CurrentRow == null) return;
            if (grid.CurrentRow.DataBoundItem is not DataRowView drv) return;

            selectedId = Convert.ToInt64(drv["Id"]);
            txtBarcode.Text = Convert.ToString(drv["Barcode"]) ?? "";
            txtName.Text = Convert.ToString(drv["Name"]) ?? "";
            numSell.Value = Convert.ToDecimal(drv["SellPrice"]);
            cmbVat.SelectedItem = Convert.ToString(drv["VatRate"]) ?? "20";
            cmbUnit.SelectedItem = Convert.ToString(drv["UnitType"]) ?? "Adet";
            numStock.Value = Convert.ToDecimal(drv["StockQty"]);
            numMinStock.Value = Convert.ToDecimal(drv["MinStockQty"]);
            chkWeighed.Checked = Convert.ToInt32(drv["IsWeighed"]) == 1;
            chkActive.Checked = Convert.ToInt32(drv["IsActive"]) == 1;

            using var conn = Db.OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT BuyPrice FROM Products WHERE Id=$id;";
            cmd.Parameters.AddWithValue("$id", selectedId.Value);
            var obj = cmd.ExecuteScalar();
            numBuy.Value = (obj == null || obj == DBNull.Value) ? 0 : Convert.ToDecimal(obj);

            Text = $"Ürün Yönetimi - Düzenle: {txtName.Text}";
            txtName.Focus();
            txtName.SelectAll();
        }

        private void ClearForm()
        {
            selectedId = null;
            txtBarcode.Clear();
            txtName.Clear();
            numBuy.Value = 0;
            numSell.Value = 0;
            cmbVat.SelectedItem = "20";
            cmbUnit.SelectedItem = "Adet";
            numStock.Value = 0;
            numMinStock.Value = 0;
            chkWeighed.Checked = false;
            chkActive.Checked = true;

            Text = "Ürün Yönetimi";
            txtBarcode.Focus();
        }

        private void SaveProduct()
        {
            if (!PermissionService.Has(Db.Perm.ProductEdit))
            {
                MessageBox.Show("Bu işlem için yetkin yok (Ürün düzenleme).", "Yetki", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var barcode = (txtBarcode.Text ?? "").Trim();
            var name = (txtName.Text ?? "").Trim();

            if (name.Length < 2)
            {
                MessageBox.Show("Ürün adı zorunlu.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (barcode.Length > 0 && barcode.Length < 3)
            {
                MessageBox.Show("Barkod çok kısa.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var buy = Convert.ToDouble(numBuy.Value);
            var sell = Convert.ToDouble(numSell.Value);
            var vat = int.Parse(Convert.ToString(cmbVat.SelectedItem) ?? "20");
            var unit = Convert.ToString(cmbUnit.SelectedItem) ?? "Adet";
            var stock = Convert.ToDouble(numStock.Value);
            var minStock = Convert.ToDouble(numMinStock.Value);
            var weighed = chkWeighed.Checked ? 1 : 0;
            var active = chkActive.Checked ? 1 : 0;

            using var conn = Db.OpenConnection();
            using var tx = conn.BeginTransaction();

            if (selectedId == null)
            {
                using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = @"
INSERT INTO Products(Barcode, Name, BuyPrice, SellPrice, VatRate, UnitType, StockQty, MinStockQty, IsWeighed, IsActive, CreatedAt, UpdatedAt)
VALUES ($b, $n, $bp, $sp, $v, $u, $sq, $ms, $w, $a, $c, $c);";
                cmd.Parameters.AddWithValue("$b", string.IsNullOrWhiteSpace(barcode) ? DBNull.Value : barcode);
                cmd.Parameters.AddWithValue("$n", name);
                cmd.Parameters.AddWithValue("$bp", buy);
                cmd.Parameters.AddWithValue("$sp", sell);
                cmd.Parameters.AddWithValue("$v", vat);
                cmd.Parameters.AddWithValue("$u", unit);
                cmd.Parameters.AddWithValue("$sq", stock);
                cmd.Parameters.AddWithValue("$ms", minStock);
                cmd.Parameters.AddWithValue("$w", weighed);
                cmd.Parameters.AddWithValue("$a", active);
                cmd.Parameters.AddWithValue("$c", AppConfig.NowDb());
                cmd.ExecuteNonQuery();

                tx.Commit();

                Db.InsertAudit(AuthService.CurrentUser?.Id, "PRODUCT.INSERT", "Products", null,
                    "{\"barcode\":\"" + (barcode ?? "") + "\",\"name\":\"" + name.Replace("\"", "") + "\"}");

                MessageBox.Show("Ürün eklendi.", "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadProducts();
                ClearForm();
            }
            else
            {
                using var cmd = conn.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = @"
UPDATE Products
SET Barcode=$b, Name=$n, BuyPrice=$bp, SellPrice=$sp, VatRate=$v, UnitType=$u,
    StockQty=$sq, MinStockQty=$ms, IsWeighed=$w, IsActive=$a, UpdatedAt=$t
WHERE Id=$id;";
                cmd.Parameters.AddWithValue("$id", selectedId.Value);
                cmd.Parameters.AddWithValue("$b", string.IsNullOrWhiteSpace(barcode) ? DBNull.Value : barcode);
                cmd.Parameters.AddWithValue("$n", name);
                cmd.Parameters.AddWithValue("$bp", buy);
                cmd.Parameters.AddWithValue("$sp", sell);
                cmd.Parameters.AddWithValue("$v", vat);
                cmd.Parameters.AddWithValue("$u", unit);
                cmd.Parameters.AddWithValue("$sq", stock);
                cmd.Parameters.AddWithValue("$ms", minStock);
                cmd.Parameters.AddWithValue("$w", weighed);
                cmd.Parameters.AddWithValue("$a", active);
                cmd.Parameters.AddWithValue("$t", AppConfig.NowDb());
                cmd.ExecuteNonQuery();

                tx.Commit();

                Db.InsertAudit(AuthService.CurrentUser?.Id, "PRODUCT.UPDATE", "Products", selectedId.Value.ToString(),
                    "{\"barcode\":\"" + (barcode ?? "") + "\",\"name\":\"" + name.Replace("\"", "") + "\"}");

                MessageBox.Show("Ürün güncellendi.", "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadProducts();
            }
        }

        private void DeactivateProduct()
        {
            if (!PermissionService.Has(Db.Perm.ProductEdit))
            {
                MessageBox.Show("Bu işlem için yetkin yok (Ürün düzenleme).", "Yetki", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (selectedId == null)
            {
                MessageBox.Show("Pasif yapmak için listeden ürün seç.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var ok = MessageBox.Show("Seçili ürünü pasif yapmak istiyor musun?", "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (ok != DialogResult.Yes) return;

            using var conn = Db.OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE Products SET IsActive=0, UpdatedAt=$t WHERE Id=$id;";
            cmd.Parameters.AddWithValue("$id", selectedId.Value);
            cmd.Parameters.AddWithValue("$t", AppConfig.NowDb());
            cmd.ExecuteNonQuery();

            Db.InsertAudit(AuthService.CurrentUser?.Id, "PRODUCT.DEACTIVATE", "Products", selectedId.Value.ToString(), null);

            MessageBox.Show("Ürün pasif yapıldı.", "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
            LoadProducts();
            ClearForm();
        }
    }
}
