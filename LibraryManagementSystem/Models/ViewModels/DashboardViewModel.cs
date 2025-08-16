using SimpleLms.Models;

namespace SimpleLms.Models.ViewModels
{
    public class DashboardViewModel
    {
        public int TotalUsers { get; set; }
        public int TotalBooks { get; set; }
        public int TotalPurchases { get; set; }
        public int ActiveRentals { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal MonthlyRevenue { get; set; }
        public List<Book> RecentBooks { get; set; } = new();
        public List<Purchase> RecentPurchases { get; set; } = new();
    }
}