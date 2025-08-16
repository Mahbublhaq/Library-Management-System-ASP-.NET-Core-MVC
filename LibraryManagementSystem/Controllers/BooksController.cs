using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SimpleLms.Controllers;
using SimpleLms.Data;
using SimpleLms.Models.ViewModels;

namespace EnhancedLms.Controllers
{
    public class BooksController : Controller
    {
        private readonly AppDbContext _db;
        private readonly IWebHostEnvironment _env;
        private readonly IConfiguration _cfg;

        public BooksController(AppDbContext db, IWebHostEnvironment env, IConfiguration cfg)
        {
            _db = db;
            _env = env;
            _cfg = cfg;
        }

        public async Task<IActionResult> Index(string search = "", string category = "")
        {
            var query = _db.Books.AsNoTracking().Where(b => b.IsActive);

            if (!string.IsNullOrEmpty(search))
                query = query.Where(b => b.Title.Contains(search) || b.Author.Contains(search));

            if (!string.IsNullOrEmpty(category))
                query = query.Where(b => b.Category == category);

            var books = await query.OrderByDescending(b => b.CreatedAt).ToListAsync();
            var categories = await _db.Books.Where(b => b.IsActive && !string.IsNullOrEmpty(b.Category))
                .Select(b => b.Category).Distinct().ToListAsync();

            ViewBag.Categories = categories;
            ViewBag.Search = search;
            ViewBag.Category = category;

            return View(books);
        }

        public async Task<IActionResult> Details(int id, int days = 7)
        {
            var book = await _db.Books.FindAsync(id);
            if (book == null) return NotFound();

            var userId = AccountController.GetUserId(HttpContext);
            var viewModel = new BookDetailsViewModel
            {
                Book = book,
                SelectedDays = Math.Clamp(days, 1, 30),
                CalculatedPrice = book.CalculatePrice(days)
            };

            if (userId != null)
            {
                var now = DateTime.UtcNow;
                var activePurchase = await _db.Purchases
                    .FirstOrDefaultAsync(p => p.UserId == userId && p.BookId == id && p.ExpiryUtc > now);

                if (activePurchase != null)
                {
                    viewModel.HasAccess = true;
                    viewModel.TimeRemaining = activePurchase.ExpiryUtc - now;
                }

                var rentedCount = await _db.Purchases
                    .CountAsync(p => p.BookId == id && p.ExpiryUtc > now);
                viewModel.AvailableCopies = Math.Max(book.Quantity - rentedCount, 0);
            }

            return View(viewModel);
        }

        public async Task<IActionResult> Read(int id)
        {
            var userId = AccountController.GetUserId(HttpContext);
            if (userId == null) return RedirectToAction("Login", "Account");

            var now = DateTime.UtcNow;
            var purchase = await _db.Purchases
                .FirstOrDefaultAsync(p => p.UserId == userId && p.BookId == id && p.ExpiryUtc > now);

            if (purchase == null)
            {
                TempData["Error"] = "You don't have access to this book or your access has expired.";
                return RedirectToAction("Details", new { id });
            }

            var book = await _db.Books.FindAsync(id);
            if (book == null) return NotFound();

            var fullPath = Path.Combine(_env.WebRootPath, book.FilePath.TrimStart('/'));
            if (!System.IO.File.Exists(fullPath)) return NotFound();

            return PhysicalFile(fullPath, "application/pdf");
        }

        [HttpPost]
        public async Task<IActionResult> StartCheckout(int id, int days)
        {
            var userId = AccountController.GetUserId(HttpContext);
            if (userId == null) return RedirectToAction("Login", "Account");

            var book = await _db.Books.FindAsync(id);
            if (book == null) return NotFound();

            days = Math.Clamp(days, 1, 30);

            var now = DateTime.UtcNow;
            var rentedCount = await _db.Purchases
                .CountAsync(p => p.BookId == id && p.ExpiryUtc > now);

            if (rentedCount >= book.Quantity)
            {
                TempData["Error"] = "No copies available right now.";
                return RedirectToAction("Details", new { id });
            }

            return RedirectToAction("Checkout", "Payment", new { bookId = id, days });
        }

        public async Task<IActionResult> MyBooks()
        {
            var userId = AccountController.GetUserId(HttpContext);
            if (userId == null) return RedirectToAction("Login", "Account");

            var now = DateTime.UtcNow;
            var purchases = await _db.Purchases
                .Include(p => p.Book)
                .Where(p => p.UserId == userId && p.ExpiryUtc > now)
                .OrderByDescending(p => p.PurchaseUtc)
                .ToListAsync();

            return View(purchases);
        }

        [HttpGet]
        public async Task<IActionResult> CalculatePrice(int bookId, int days)
        {
            var book = await _db.Books.FindAsync(bookId);
            if (book == null) return NotFound();

            days = Math.Clamp(days, 1, 30);
            var price = book.CalculatePrice(days);

            return Json(new { price = price.ToString("0.00") });
        }
    }
}