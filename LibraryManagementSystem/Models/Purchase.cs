using SimpleLms.Models;

namespace SimpleLms.Models
{
    public class Purchase
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int BookId { get; set; }
        public DateTime PurchaseUtc { get; set; }
        public DateTime ExpiryUtc { get; set; }
        public int RentalDays { get; set; }
        public decimal ActualPrice { get; set; }
        public string PaymentStatus { get; set; } = "Completed";

        // Navigation properties
        public User? User { get; set; }
        public Book? Book { get; set; }
    }
}