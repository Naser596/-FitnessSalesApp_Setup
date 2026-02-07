using System;

namespace FitnessSalesApp.Models
{
    public class DailySalesSummary
    {
        public string ProductName { get; set; } = string.Empty;
        public int TotalQuantity { get; set; }
        public bool IsPaidLater { get; set; }
        public string ClientName { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        // If we had Price in Product, we could calc TotalPrice here.
        // For now, requirement asks for "Total Price" column, but we only have Quantity.
        // I will assume Price is 0 or needs to be fetched, but the current Product model has Price.
        // I'll add TotalPrice here and calculate it during aggregation.
        public decimal TotalPrice { get; set; }
    }
}
