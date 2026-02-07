using System;

namespace FitnessSalesApp.Models
{

    public class Sale
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty; // Store name to avoid complex joins for simple reports
        public int Quantity { get; set; }
        public DateTime Date { get; set; }
        public bool IsPaidLater { get; set; }
        public string ClientName { get; set; } = string.Empty;
        public decimal TotalPrice { get; set; }
    }
}
