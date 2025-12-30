using System.Collections.Generic;
using Marketim.Models;

namespace Marketim.Services
{
    public static class PricingService
    {
        public static (double subTotal, double vatTotal, double grandTotal) CalcTotals(IEnumerable<SaleItem> items)
        {
            double sub = 0;
            double vat = 0;

            foreach (var it in items)
            {
                sub += it.LineSubTotal;
                vat += it.VatAmount;
            }

            // Raf fiyatı KDV dahil varsayımı: GrandTotal = SubTotal
            return (sub, vat, sub);
        }
    }
}
