using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SimpleLms.Controllers;
using SimpleLms.Data;
using SimpleLms.Models;

namespace SimpleLms.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _db;
        private readonly IConfiguration _cfg;

        public HomeController(AppDbContext db, IConfiguration cfg)
        {
            _db = db;
            _cfg = cfg;
        }

        public async Task<IActionResult> Index()
        {
            var viewModel = new HomeViewModel();

            // Get featured books (latest 6 books)
            viewModel.FeaturedBooks = await _db.Books
                .AsNoTracking()
                .Where(b => b.IsActive)
                .OrderByDescending(b => b.CreatedAt)
                .Take(6)
                .ToListAsync();

            // Get popular categories
            viewModel.PopularCategories = await _db.Books
                .AsNoTracking()
                .Where(b => b.IsActive && !string.IsNullOrEmpty(b.Category))
                .GroupBy(b => b.Category)
                .Select(g => new CategoryInfo
                {
                    Name = g.Key,
                    BookCount = g.Count()
                })
                .OrderByDescending(c => c.BookCount)
                .Take(6)
                .ToListAsync();

            // Get library statistics
            var now = DateTime.UtcNow;
            viewModel.TotalBooks = await _db.Books.CountAsync(b => b.IsActive);
            viewModel.TotalUsers = await _db.Users.CountAsync(u => u.IsActive);
            viewModel.ActiveRentals = await _db.Purchases.CountAsync(p => p.ExpiryUtc > now);

            // Recent activity (for logged-in users)
            var userId = AccountController.GetUserId(HttpContext);
            if (userId != null)
            {
                viewModel.RecentRentals = await _db.Purchases
                    .Include(p => p.Book)
                    .Where(p => p.UserId == userId && p.ExpiryUtc > now)
                    .OrderByDescending(p => p.PurchaseUtc)
                    .Take(3)
                    .ToListAsync();

                viewModel.RecommendedBooks = await GetRecommendedBooks(userId.Value);
            }

            return View(viewModel);
        }

        public IActionResult About()
        {
            var viewModel = new AboutViewModel
            {
                LibraryName = "Enhanced Digital Library",
                Description = "Welcome to our state-of-the-art digital library management system. We provide access to thousands of books with flexible rental options and competitive pricing.",
                Features = new List<string>
                {
                    "Extensive Digital Book Collection",
                    "Flexible Rental Periods (1-30 days)",
                    "Competitive Pricing Starting at ৳50",
                    "Multiple Book Categories",
                    "User-Friendly Interface",
                    "Secure Payment Processing",
                    "24/7 Digital Access",
                    "Mobile-Responsive Design"
                },
                ContactEmail = "support@enhancedlms.com",
                ContactPhone = "+880-1234-567890",
                Address = "123 Library Street, Dhaka, Bangladesh"
            };

            return View(viewModel);
        }

        public IActionResult Contact()
        {
            return View(new ContactViewModel());
        }

        [HttpPost]
        public async Task<IActionResult> Contact(ContactViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // In a real application, you would save this to database or send an email
            // For demo purposes, we'll just show a success message

            TempData["Success"] = "Thank you for your message! We'll get back to you soon.";
            return RedirectToAction("Contact");
        }

        public async Task<IActionResult> Categories()
        {
            var categories = await _db.Books
                .AsNoTracking()
                .Where(b => b.IsActive && !string.IsNullOrEmpty(b.Category))
                .GroupBy(b => b.Category)
                .Select(g => new CategoryInfo
                {
                    Name = g.Key,
                    BookCount = g.Count(),
                    SampleBooks = g.Take(3).Select(b => new Book
                    {
                        Id = b.Id,
                        Title = b.Title,
                        Author = b.Author,
                        MainImage = b.MainImage,
                        BasePrice = b.BasePrice
                    }).ToList()
                })
                .OrderBy(c => c.Name)
                .ToListAsync();

            return View(categories);
        }

        public async Task<IActionResult> Search(string query = "", string category = "",
            decimal? minPrice = null, decimal? maxPrice = null, string sortBy = "newest")
        {
            var booksQuery = _db.Books.AsNoTracking().Where(b => b.IsActive);

            // Apply search filters
            if (!string.IsNullOrEmpty(query))
            {
                booksQuery = booksQuery.Where(b =>
                    b.Title.Contains(query) ||
                    b.Author.Contains(query) ||
                    b.Description.Contains(query));
            }

            if (!string.IsNullOrEmpty(category))
            {
                booksQuery = booksQuery.Where(b => b.Category == category);
            }

            if (minPrice.HasValue)
            {
                booksQuery = booksQuery.Where(b => b.BasePrice >= minPrice.Value);
            }

            if (maxPrice.HasValue)
            {
                booksQuery = booksQuery.Where(b => b.BasePrice <= maxPrice.Value);
            }

            // Apply sorting
            booksQuery = sortBy switch
            {
                "title" => booksQuery.OrderBy(b => b.Title),
                "author" => booksQuery.OrderBy(b => b.Author),
                "price_low" => booksQuery.OrderBy(b => b.BasePrice),
                "price_high" => booksQuery.OrderByDescending(b => b.BasePrice),
                "oldest" => booksQuery.OrderBy(b => b.CreatedAt),
                _ => booksQuery.OrderByDescending(b => b.CreatedAt) // newest (default)
            };

            var books = await booksQuery.ToListAsync();

            // Get all categories for filter dropdown
            var categories = await _db.Books
                .Where(b => b.IsActive && !string.IsNullOrEmpty(b.Category))
                .Select(b => b.Category)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();

            var viewModel = new SearchViewModel
            {
                Query = query,
                Category = category,
                MinPrice = minPrice,
                MaxPrice = maxPrice,
                SortBy = sortBy,
                Books = books,
                Categories = categories,
                TotalResults = books.Count
            };

            return View(viewModel);
        }

        public async Task<IActionResult> Privacy()
        {
            return View();
        }

        public async Task<IActionResult> Terms()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View();
        }

        // API endpoints for AJAX requests
        [HttpGet]
        public async Task<IActionResult> GetFeaturedBooks()
        {
            var books = await _db.Books
                .AsNoTracking()
                .Where(b => b.IsActive)
                .OrderByDescending(b => b.CreatedAt)
                .Take(6)
                .Select(b => new
                {
                    b.Id,
                    b.Title,
                    b.Author,
                    b.MainImage,
                    b.BasePrice,
                    b.Category
                })
                .ToListAsync();

            return Json(books);
        }

        [HttpGet]
        public async Task<IActionResult> GetStats()
        {
            var now = DateTime.UtcNow;
            var stats = new
            {
                TotalBooks = await _db.Books.CountAsync(b => b.IsActive),
                TotalUsers = await _db.Users.CountAsync(u => u.IsActive),
                ActiveRentals = await _db.Purchases.CountAsync(p => p.ExpiryUtc > now),
                TotalCategories = await _db.Books
                    .Where(b => b.IsActive && !string.IsNullOrEmpty(b.Category))
                    .Select(b => b.Category)
                    .Distinct()
                    .CountAsync()
            };

            return Json(stats);
        }

        // Private helper methods
        private async Task<List<Book>> GetRecommendedBooks(int userId)
        {
            // Get user's rental history to find preferences
            var userCategories = await _db.Purchases
                .Include(p => p.Book)
                .Where(p => p.UserId == userId && !string.IsNullOrEmpty(p.Book.Category))
                .Select(p => p.Book.Category)
                .Distinct()
                .ToListAsync();

            if (!userCategories.Any())
            {
                // If no history, return popular books
                return await _db.Books
                    .AsNoTracking()
                    .Where(b => b.IsActive)
                    .OrderByDescending(b => b.CreatedAt)
                    .Take(4)
                    .ToListAsync();
            }

            // Find books in user's preferred categories
            var recommendedBooks = await _db.Books
                .AsNoTracking()
                .Where(b => b.IsActive && userCategories.Contains(b.Category))
                .Where(b => !_db.Purchases.Any(p => p.UserId == userId && p.BookId == b.Id))
                .OrderByDescending(b => b.CreatedAt)
                .Take(4)
                .ToListAsync();

            return recommendedBooks;
        }
    }

    // ViewModels for Home Controller
    public class HomeViewModel
    {
        public List<Book> FeaturedBooks { get; set; } = new();
        public List<CategoryInfo> PopularCategories { get; set; } = new();
        public List<Purchase> RecentRentals { get; set; } = new();
        public List<Book> RecommendedBooks { get; set; } = new();
        public int TotalBooks { get; set; }
        public int TotalUsers { get; set; }
        public int ActiveRentals { get; set; }
    }

    public class CategoryInfo
    {
        public string Name { get; set; } = string.Empty;
        public int BookCount { get; set; }
        public List<Book> SampleBooks { get; set; } = new();
    }

    public class AboutViewModel
    {
        public string LibraryName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public List<string> Features { get; set; } = new();
        public string ContactEmail { get; set; } = string.Empty;
        public string ContactPhone { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
    }

    public class ContactViewModel
    {
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
    }

    public class SearchViewModel
    {
        public string Query { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }
        public string SortBy { get; set; } = "newest";
        public List<Book> Books { get; set; } = new();
        public List<string> Categories { get; set; } = new();
        public int TotalResults { get; set; }
    }
}