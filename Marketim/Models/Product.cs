namespace Marketim.Models
{
    public class Product
    {
        public long Id { get; set; }
        public string? Barcode { get; set; }
        public string Name { get; set; } = "";
        public double BuyPrice { get; set; }
        public double SellPrice { get; set; }
        public int VatRate { get; set; }
        public string UnitType { get; set; } = "Adet"; // Adet/Kilo
        public double StockQty { get; set; }
        public double MinStockQty { get; set; }
        public bool IsWeighed { get; set; }
        public bool IsActive { get; set; }
    }
}
