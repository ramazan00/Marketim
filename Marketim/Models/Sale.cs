using System;
using System.Collections.Generic;

namespace Marketim.Models
{
    public class Sale
    {
        public long Id { get; set; }
        public string SaleNo { get; set; } = "";
        public DateTime CreatedAt { get; set; }
        public long CashierUserId { get; set; }
        public double SubTotal { get; set; }
        public double VatTotal { get; set; }
        public double DiscountTotal { get; set; }
        public double GrandTotal { get; set; }
        public string PaymentType { get; set; } = "Cash";
        public string Status { get; set; } = "Completed";
        public string? Note { get; set; }

        public List<SaleItem> Items { get; set; } = new();
    }
}
