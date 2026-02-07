using System;

namespace FitnessSalesApp.Models
{

    public class DailyNote
    {
        public int Id { get; set; }
        public DateTime Date { get; set; }
        public string Content { get; set; } = string.Empty;
    }
}
