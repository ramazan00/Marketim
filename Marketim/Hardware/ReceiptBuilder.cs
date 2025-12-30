using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Marketim.Models;

namespace Marketim.Hardware
{
    public static class ReceiptBuilder
    {
        // ESC/POS basit komutlar
        private static readonly byte[] INIT = new byte[] { 0x1B, 0x40 };                 // ESC @
        private static readonly byte[] ALIGN_LEFT = new byte[] { 0x1B, 0x61, 0x00 };     // ESC a 0
        private static readonly byte[] ALIGN_CENTER = new byte[] { 0x1B, 0x61, 0x01 };   // ESC a 1
        private static readonly byte[] BOLD_ON = new byte[] { 0x1B, 0x45, 0x01 };        // ESC E 1
        private static readonly byte[] BOLD_OFF = new byte[] { 0x1B, 0x45, 0x00 };       // ESC E 0
        private static readonly byte[] DOUBLE_ON = new byte[] { 0x1D, 0x21, 0x11 };      // GS ! (w&h 2x)
        private static readonly byte[] DOUBLE_OFF = new byte[] { 0x1D, 0x21, 0x00 };     // GS ! normal
        private static readonly byte[] FEED_3 = new byte[] { 0x1B, 0x64, 0x03 };         // ESC d n

        // Yazıcı genişliği: 80mm ≈ 48 char, 58mm ≈ 32 char (ayar ile değiştirilebilir)
        public static byte[] BuildReceiptBytes(
      string saleNo,
      DateTime saleTime,
      string cashier,
      IEnumerable<SaleItem> items,
      double subTotal,
      double vatTotal,
      double grandTotal,
      double? cashReceived = null,
      double? cashChange = null)

        {
            var culture = new CultureInfo("tr-TR");
            int width = 48;

            var w = Db.GetSetting("ReceiptWidth", "48");
            if (int.TryParse(w, out var parsed) && parsed >= 32 && parsed <= 64)
                width = parsed;

            var company = Db.GetSetting("CompanyName", "Marketim");
            var address = Db.GetSetting("CompanyAddress", "");
            var phone = Db.GetSetting("CompanyPhone", "");
            var footer = Db.GetSetting("ReceiptFooter", "İyi günler dileriz.");

            var bytes = new List<byte>(2048);
            void Add(byte[] b) => bytes.AddRange(b);
            void AddText(string s) => bytes.AddRange(Encoding.UTF8.GetBytes(s));

            Add(INIT);

            // Başlık
            Add(ALIGN_CENTER);
            Add(BOLD_ON);
            AddText(company + "\n");
            Add(BOLD_OFF);

            if (!string.IsNullOrWhiteSpace(address)) AddText(address + "\n");
            if (!string.IsNullOrWhiteSpace(phone)) AddText("Tel: " + phone + "\n");

            AddText(new string('-', width) + "\n");

            // Satış bilgisi
            Add(ALIGN_LEFT);
            AddText($"Fiş No : {saleNo}\n");
            AddText($"Tarih  : {saleTime:dd.MM.yyyy HH:mm}\n");
            AddText($"Kasiyer: {cashier}\n");
            AddText(new string('-', width) + "\n");

            // Ürün satırları
            // Format: İsim (max 28) | qty x price | total
            foreach (var it in items)
            {
                var name = it.NameSnapshot ?? "";
                name = name.Length > 28 ? name.Substring(0, 28) : name;

                var qtyStr = it.Qty.ToString("0.###", culture);
                var priceStr = it.UnitPrice.ToString("0.00", culture);
                var lineTotalStr = it.LineTotal.ToString("0.00", culture);

                // Sol: isim
                AddText(name.PadRight(28));

                // Orta: qtyxprice
                var mid = $"{qtyStr}x{priceStr}";
                AddText(mid.PadLeft(10).PadRight(12));

                // Sağ: tutar
                AddText(lineTotalStr.PadLeft(width - 28 - 12));
                AddText("\n");
            }

            AddText(new string('-', width) + "\n");

            // Toplamlar
            // Raf fiyatı KDV dahil: Grand=SubTotal, KDV bilgisi ayrıca gösterilir
            Add(BOLD_ON);
            AddText(LineKV(width, "TOPLAM", grandTotal.ToString("0.00", culture) + " TL"));
            // Nakit detay
            if (cashReceived.HasValue && cashChange.HasValue)
            {
                AddText(LineKV(width, "ALINAN", cashReceived.Value.ToString("0.00", culture) + " TL"));
                AddText(LineKV(width, "PARA ÜSTÜ", cashChange.Value.ToString("0.00", culture) + " TL"));
            }

            Add(BOLD_OFF);

            AddText(LineKV(width, "KDV TOPLAM", vatTotal.ToString("0.00", culture) + " TL"));
            AddText(LineKV(width, "ARA TOPLAM", subTotal.ToString("0.00", culture) + " TL"));

            AddText(new string('-', width) + "\n");

            Add(ALIGN_CENTER);
            AddText(footer + "\n");

            Add(FEED_3);
            // Kesme ve çekmece açma EscPosPrinter'da çağrılacak (ayarlı)
            return bytes.ToArray();
        }

        private static string LineKV(int width, string k, string v)
        {
            // "K ......... V"
            var left = k.Trim();
            var right = v.Trim();
            if (left.Length + right.Length + 1 >= width)
                return left + " " + right + "\n";

            return left + new string(' ', width - left.Length - right.Length) + right + "\n";
        }
    }
}
