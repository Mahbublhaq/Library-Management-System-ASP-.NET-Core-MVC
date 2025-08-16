using SimpleLms.Models;

namespace SimpleLms.Models.ViewModels
{
    public class BookDetailsViewModel
    {
        public Book Book { get; set; } = new();
        public bool HasAccess { get; set; }
        public TimeSpan? TimeRemaining { get; set; }
        public int AvailableCopies { get; set; }
        public decimal CalculatedPrice { get; set; }
        public int SelectedDays { get; set; } = 7;
    }
}