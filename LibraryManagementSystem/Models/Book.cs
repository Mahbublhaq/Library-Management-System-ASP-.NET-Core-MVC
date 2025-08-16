namespace SimpleLms.Models
{
    public class Book
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string FilePath { get; set; } = string.Empty;
        public string MainImage { get; set; } = string.Empty;
        public string Thumbnail1 { get; set; } = string.Empty;
        public string Thumbnail2 { get; set; } = string.Empty;
        public int Quantity { get; set; } = 1;
        public decimal BasePrice { get; set; } = 50.00M;
        public string Description { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public decimal CalculatePrice(int days)
        {
            if (days <= 7)
                return BasePrice;

            return BasePrice + ((days - 7) * 0.50M);
        }
    }
}