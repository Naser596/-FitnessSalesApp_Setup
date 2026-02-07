namespace FitnessSalesApp.Models
{

    public class Product
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        // Price included for potential future use or reporting, though not explicitly requested user focus is generic quantity
        // But usually sales imply a price. I will hardcode them or allow editing if needed, but for now just name and id for the list.
        public decimal Price { get; set; }
    }
}
