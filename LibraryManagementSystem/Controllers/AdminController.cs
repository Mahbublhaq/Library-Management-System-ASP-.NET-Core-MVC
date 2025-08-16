using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SimpleLms.Controllers;
using SimpleLms.Data;
using SimpleLms.Models.ViewModels;
using SimpleLms.Models;

namespace EnhancedLms.Controllers
{
    public class AdminController : Controller
    {
        private readonly AppDbContext _db;
        private readonly IWebHostEnvironment _env;

        public AdminController(AppDbContext db, IWebHostEnvironment env)
        {
            _db = db;
            _env = env;
        }

        private bool IsAdminUser()
        {
            return AccountController.IsAdmin(HttpContext);
        }

        public async Task<IActionResult> Dashboard()
        {
            if (!IsAdminUser()) return RedirectToAction("Login", "Account");

            var now = DateTime.UtcNow;
            var startOfMonth = new DateTime(now.Year, now.Month, 1);

            var viewModel = new DashboardViewModel
            {
                TotalUsers = await _db.Users.CountAsync(u => u.IsActive),
                TotalBooks = await _db.Books.CountAsync(b => b.IsActive),
                TotalPurchases = await _db.Purchases.CountAsync(),
                ActiveRentals = await _db.Purchases.CountAsync(p => p.ExpiryUtc > now),
                TotalRevenue = await _db.Purchases.SumAsync(p => p.ActualPrice),
                MonthlyRevenue = await _db.Purchases
                    .Where(p => p.PurchaseUtc >= startOfMonth)
                    .SumAsync(p => p.ActualPrice),
                RecentBooks = await _db.Books
                    .OrderByDescending(b => b.CreatedAt)
                    .Take(5)
                    .ToListAsync(),
                RecentPurchases = await _db.Purchases
                    .Include(p => p.User)
                    .Include(p => p.Book)
                    .OrderByDescending(p => p.PurchaseUtc)
                    .Take(10)
                    .ToListAsync()
            };

            return View(viewModel);
        }

        public IActionResult AddBook()
        {
            if (!IsAdminUser()) return RedirectToAction("Login", "Account");
            return View(new Book());
        }

        [HttpPost]
        public async Task<IActionResult> AddBook(Book model, IFormFile? pdf, IFormFile? mainImage,
            IFormFile? thumbnail1, IFormFile? thumbnail2)
        {
            if (!IsAdminUser()) return RedirectToAction("Login", "Account");

            if (pdf == null || Path.GetExtension(pdf.FileName).ToLower() != ".pdf")
                ModelState.AddModelError("FilePath", "Upload a PDF file.");

            if (!ModelState.IsValid) return View(model);

            // Save PDF
            var pdfDir = Path.Combine(_env.WebRootPath, "uploads", "books");
            Directory.CreateDirectory(pdfDir);
            var pdfName = Guid.NewGuid() + ".pdf";
            var pdfPath = Path.Combine(pdfDir, pdfName);
            using (var stream = System.IO.File.Create(pdfPath))
            {
                await pdf!.CopyToAsync(stream);
            }
            model.FilePath = $"/uploads/books/{pdfName}";

            // Save Images
            var imageDir = Path.Combine(_env.WebRootPath, "uploads", "images");
            Directory.CreateDirectory(imageDir);

            if (mainImage != null)
            {
                var mainImageName = Guid.NewGuid() + Path.GetExtension(mainImage.FileName);
                var mainImagePath = Path.Combine(imageDir, mainImageName);
                using (var stream = System.IO.File.Create(mainImagePath))
                {
                    await mainImage.CopyToAsync(stream);
                }
                model.MainImage = $"/uploads/images/{mainImageName}";
            }

            if (thumbnail1 != null)
            {
                var thumb1Name = Guid.NewGuid() + Path.GetExtension(thumbnail1.FileName);
                var thumb1Path = Path.Combine(imageDir, thumb1Name);
                using (var stream = System.IO.File.Create(thumb1Path))
                {
                    await thumbnail1.CopyToAsync(stream);
                }
                model.Thumbnail1 = $"/uploads/images/{thumb1Name}";
            }

            if (thumbnail2 != null)
            {
                var thumb2Name = Guid.NewGuid() + Path.GetExtension(thumbnail2.FileName);
                var thumb2Path = Path.Combine(imageDir, thumb2Name);
                using (var stream = System.IO.File.Create(thumb2Path))
                {
                    await thumbnail2.CopyToAsync(stream);
                }
                model.Thumbnail2 = $"/uploads/images/{thumb2Name}";
            }

            model.CreatedAt = DateTime.UtcNow;
            _db.Books.Add(model);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Book added successfully!";
            return RedirectToAction("BookList");
        }

        public async Task<IActionResult> BookList()
        {
            if (!IsAdminUser()) return RedirectToAction("Login", "Account");

            var books = await _db.Books
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync();

            return View(books);
        }

        public async Task<IActionResult> UserList()
        {
            if (!IsAdminUser()) return RedirectToAction("Login", "Account");

            var users = await _db.Users
                .OrderByDescending(u => u.CreatedAt)
                .ToListAsync();

            return View(users);
        }

        [HttpPost]
        public async Task<IActionResult> ToggleBookStatus(int id)
        {
            if (!IsAdminUser()) return RedirectToAction("Login", "Account");

            var book = await _db.Books.FindAsync(id);
            if (book != null)
            {
                book.IsActive = !book.IsActive;
                await _db.SaveChangesAsync();
                TempData["Success"] = $"Book status updated successfully!";
            }

            return RedirectToAction("BookList");
        }
    }
}