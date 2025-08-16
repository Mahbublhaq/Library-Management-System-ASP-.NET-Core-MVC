using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SimpleLms.Controllers;
using SimpleLms.Data;
using SimpleLms.Models;

namespace EnhancedLms.Controllers
{
    public class PaymentController : Controller
    {
        private readonly AppDbContext _db;

        public PaymentController(AppDbContext db) { _db = db; }

        public async Task<IActionResult> Checkout(int bookId, int days)
        {
            var book = await _db.Books.FindAsync(bookId);
            if (book == null) return NotFound();

            days = Math.Clamp(days, 1, 30);
            var price = book.CalculatePrice(days);

            ViewBag.Days = days;
            ViewBag.Price = price;

            return View(book);
        }

        [HttpPost]
        public async Task<IActionResult> Pay(int bookId, int days, string cardNumber, string name, string cvv)
        {
            var userId = AccountController.GetUserId(HttpContext);
            if (userId == null) return RedirectToAction("Login", "Account");

            var book = await _db.Books.FindAsync(bookId);
            if (book == null) return NotFound();

            days = Math.Clamp(days, 1, 30);
            var price = book.CalculatePrice(days);

            var now = DateTime.UtcNow;
            var rentedCount = await _db.Purchases
                .CountAsync(p => p.BookId == bookId && p.ExpiryUtc > now);

            if (rentedCount >= book.Quantity)
            {
                TempData["Error"] = "No copies available right now.";
                return RedirectToAction("Details", "Books", new { id = bookId });
            }

            var purchase = new Purchase
            {
                UserId = userId.Value,
                BookId = bookId,
                PurchaseUtc = now,
                ExpiryUtc = now.AddDays(days),
                RentalDays = days,
                ActualPrice = price,
                PaymentStatus = "Completed"
            };

            _db.Purchases.Add(purchase);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Payment successful! Your book access is now active.";
            return RedirectToAction("Success", new { bookId });
        }

        public async Task<IActionResult> Success(int bookId)
        {
            var book = await _db.Books.FindAsync(bookId);
            if (book == null) return NotFound();

            return View(book);
        }
    }
}