using Microsoft.EntityFrameworkCore;
using SimpleLms.Models;

namespace SimpleLms.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<User> Users => Set<User>();
        public DbSet<Book> Books => Set<Book>();
        public DbSet<Purchase> Purchases => Set<Purchase>();

        protected override void OnModelCreating(ModelBuilder b)
        {
            b.Entity<User>(e =>
            {
                e.HasKey(x => x.Id);
                e.Property(x => x.Email).HasMaxLength(128);
                e.HasIndex(x => x.Email).IsUnique();
            });

            b.Entity<Book>(e =>
            {
                e.Property(x => x.Title).HasMaxLength(200).IsRequired();
                e.Property(x => x.FilePath).HasMaxLength(500).IsRequired();
                e.Property(x => x.MainImage).HasMaxLength(500);
                e.Property(x => x.Thumbnail1).HasMaxLength(500);
                e.Property(x => x.Thumbnail2).HasMaxLength(500);
                e.Property(x => x.BasePrice).HasPrecision(10, 2);
            });

            b.Entity<Purchase>(e =>
            {
                e.HasIndex(x => new { x.UserId, x.BookId, x.ExpiryUtc });
                e.Property(x => x.ActualPrice).HasPrecision(10, 2);
            });
        }
    }
}