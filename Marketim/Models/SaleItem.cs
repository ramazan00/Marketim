namespace Marketim.Models
{
    public class SaleItem
    {
        public long? ProductId { get; set; }
        public string BarcodeSnapshot { get; set; } = "";
        public string NameSnapshot { get; set; } = "";
        public double Qty { get; set; }
        public double UnitPrice { get; set; }
        public int VatRate { get; set; }

        public double LineSubTotal => Qty * UnitPrice;
        public double VatAmount => LineSubTotal * (VatRate / 100.0);
        public double LineTotal => LineSubTotal; // KDV dahil fiyat varsayımı (raf fiyatı)
    }
}
