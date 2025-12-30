using System;
using Microsoft.Data.Sqlite;
using Marketim.Models;

namespace Marketim.Services
{
    public static class PosService
    {
        public static string MakeNextSaleNo(SqliteConnection conn, SqliteTransaction tx)
        {
            var today = DateTime.Now.ToString("yyyyMMdd");

            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = @"
SELECT SaleNo FROM Sales
WHERE SaleNo LIKE $p
ORDER BY Id DESC
LIMIT 1;";
            cmd.Parameters.AddWithValue("$p", today + "-%");

            var last = cmd.ExecuteScalar() as string;
            int next = 1;

            if (!string.IsNullOrWhiteSpace(last))
            {
                var parts = last.Split('-');
                if (parts.Length == 2 && int.TryParse(parts[1], out var n))
                    next = n + 1;
            }

            return $"{today}-{next:000000}";
        }

        public static long? FindProductId(SqliteConnection conn, SqliteTransaction tx, string barcode)
        {
            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "SELECT Id FROM Products WHERE Barcode=$b LIMIT 1;";
            cmd.Parameters.AddWithValue("$b", barcode);
            var obj = cmd.ExecuteScalar();
            if (obj == null || obj == DBNull.Value) return null;
            return Convert.ToInt64(obj);
        }

        public static long SaveSale(Sale sale)
        {
            var user = AuthService.CurrentUser;
            if (user == null) throw new InvalidOperationException("Oturum yok.");

            using var conn = Db.OpenConnection();
            using var tx = conn.BeginTransaction();

            sale.SaleNo = MakeNextSaleNo(conn, tx);
            var totals = PricingService.CalcTotals(sale.Items);
            sale.SubTotal = totals.subTotal;
            sale.VatTotal = totals.vatTotal;
            sale.GrandTotal = totals.grandTotal;

            long saleId;
            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = @"
INSERT INTO Sales(SaleNo, CreatedAt, CashierUserId, SubTotal, VatTotal, DiscountTotal, GrandTotal, PaymentType, Status, Note)
VALUES ($no, $t, $u, $sub, $vat, $disc, $grand, $pay, $st, $note);
SELECT last_insert_rowid();";
                cmd.Parameters.AddWithValue("$no", sale.SaleNo);
                cmd.Parameters.AddWithValue("$t", AppConfig.NowDb());
                cmd.Parameters.AddWithValue("$u", user.Id);
                cmd.Parameters.AddWithValue("$sub", sale.SubTotal);
                cmd.Parameters.AddWithValue("$vat", sale.VatTotal);
                cmd.Parameters.AddWithValue("$disc", sale.DiscountTotal);
                cmd.Parameters.AddWithValue("$grand", sale.GrandTotal);
                cmd.Parameters.AddWithValue("$pay", sale.PaymentType);
                cmd.Parameters.AddWithValue("$st", sale.Status);
                cmd.Parameters.AddWithValue("$note", (object?)sale.Note ?? DBNull.Value);

                saleId = Convert.ToInt64(cmd.ExecuteScalar());
            }

            foreach (var it in sale.Items)
            {
                var productId = FindProductId(conn, tx, it.BarcodeSnapshot);

                using var icmd = conn.CreateCommand();
                icmd.Transaction = tx;
                icmd.CommandText = @"
INSERT INTO SaleItems(SaleId, ProductId, BarcodeSnapshot, NameSnapshot, Qty, UnitPrice, LineSubTotal, VatRate, VatAmount,
                      DiscountType, DiscountValue, DiscountAmount, LineTotal)
VALUES ($sid, $pid, $b, $n, $q, $p, $ls, $vr, $va, 'None', 0, 0, $lt);";
                icmd.Parameters.AddWithValue("$sid", saleId);
                icmd.Parameters.AddWithValue("$pid", (object?)productId ?? DBNull.Value);
                icmd.Parameters.AddWithValue("$b", it.BarcodeSnapshot);
                icmd.Parameters.AddWithValue("$n", it.NameSnapshot);
                icmd.Parameters.AddWithValue("$q", it.Qty);
                icmd.Parameters.AddWithValue("$p", it.UnitPrice);
                icmd.Parameters.AddWithValue("$ls", it.LineSubTotal);
                icmd.Parameters.AddWithValue("$vr", it.VatRate);
                icmd.Parameters.AddWithValue("$va", it.VatAmount);
                icmd.Parameters.AddWithValue("$lt", it.LineTotal);
                icmd.ExecuteNonQuery();

                if (productId.HasValue)
                {
                    using var scmd = conn.CreateCommand();
                    scmd.Transaction = tx;
                    scmd.CommandText = "UPDATE Products SET StockQty = StockQty - $q, UpdatedAt=$t WHERE Id=$id;";
                    scmd.Parameters.AddWithValue("$q", it.Qty);
                    scmd.Parameters.AddWithValue("$t", AppConfig.NowDb());
                    scmd.Parameters.AddWithValue("$id", productId.Value);
                    scmd.ExecuteNonQuery();
                }
            }

            tx.Commit();

            AuditService.Write(user.Id, "POS.SALE_COMPLETED", "Sales", saleId.ToString(),
                "{\"saleNo\":\"" + sale.SaleNo + "\",\"payment\":\"" + sale.PaymentType + "\",\"total\":" + sale.GrandTotal.ToString("0.00").Replace(",", ".") + "}");

            return saleId;
        }
    }
}
