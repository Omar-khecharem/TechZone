using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
namespace TechZone.Infrastructure.Persistence
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Category> Categories => Set<Category>();

        public DbSet<Product> Products => Set<Product>();

        public DbSet<Cart> Carts => Set<Cart>();

        public DbSet<CartItem> CartItems => Set<CartItem>();

        public DbSet<Favorite> Favorites => Set<Favorite>();

        public DbSet<Order> Orders => Set<Order>();

        public DbSet<OrderItem> OrderItems => Set<OrderItem>();

        public DbSet<HomeMedia> HomeMedia => Set<HomeMedia>();

        public DbSet<NewsletterSubscriber> NewsletterSubscribers => Set<NewsletterSubscriber>();

        public DbSet<SiteVisit> SiteVisits => Set<SiteVisit>();

        public DbSet<CookieConsentRecord> CookieConsents => Set<CookieConsentRecord>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<ApplicationUser>(entity =>
            {
                entity.Property(user => user.ProfilePictureUrl).HasMaxLength(500);
            });

            builder.Entity<Category>(entity =>
            {
                entity.HasIndex(category => category.Name).IsUnique();
                entity.Property(category => category.ImageUrl).HasMaxLength(500);
                entity.HasMany(category => category.Products)
                    .WithOne(product => product.Category)
                    .HasForeignKey(product => product.CategoryId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<Product>(entity =>
            {
                entity.Property(product => product.Price).HasPrecision(18, 2);
                entity.ToTable(table =>
                {
                    table.HasCheckConstraint("CK_Products_Price", "[Price] >= 0");
                    table.HasCheckConstraint("CK_Products_Stock", "[Stock] >= 0");
                    table.HasCheckConstraint("CK_Products_SalesCount", "[SalesCount] >= 0");
                });
            });

            builder.Entity<Cart>(entity =>
            {
                entity.HasIndex(cart => cart.UserId).IsUnique();
                entity.HasOne(cart => cart.User)
                    .WithOne(user => user.Cart)
                    .HasForeignKey<Cart>(cart => cart.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<CartItem>(entity =>
            {
                entity.HasIndex(item => new { item.CartId, item.ProductId }).IsUnique();
                entity.HasOne(item => item.Cart)
                    .WithMany(cart => cart.Items)
                    .HasForeignKey(item => item.CartId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(item => item.Product)
                    .WithMany(product => product.CartItems)
                    .HasForeignKey(item => item.ProductId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.ToTable(table =>
                    table.HasCheckConstraint("CK_CartItems_Quantity", "[Quantity] > 0"));
            });

            builder.Entity<Favorite>(entity =>
            {
                entity.HasIndex(favorite => new { favorite.UserId, favorite.ProductId }).IsUnique();
                entity.HasOne(favorite => favorite.User)
                    .WithMany(user => user.Favorites)
                    .HasForeignKey(favorite => favorite.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(favorite => favorite.Product)
                    .WithMany()
                    .HasForeignKey(favorite => favorite.ProductId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<Order>(entity =>
            {
                entity.HasIndex(order => order.OrderNumber).IsUnique();
                entity.Property(order => order.TotalAmount).HasPrecision(18, 2);
                entity.Property(order => order.Status)
                    .HasConversion<string>()
                    .HasMaxLength(20);
                entity.Property(order => order.PaymentMethod)
                    .HasConversion<string>()
                    .HasMaxLength(30);
                entity.Property(order => order.PaymentStatus)
                    .HasConversion<string>()
                    .HasMaxLength(20);
                entity.HasOne(order => order.User)
                    .WithMany(user => user.Orders)
                    .HasForeignKey(order => order.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.ToTable(table =>
                    table.HasCheckConstraint("CK_Orders_TotalAmount", "[TotalAmount] >= 0"));
            });

            builder.Entity<OrderItem>(entity =>
            {
                entity.Property(item => item.UnitPrice).HasPrecision(18, 2);
                entity.HasOne(item => item.Order)
                    .WithMany(order => order.Items)
                    .HasForeignKey(item => item.OrderId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(item => item.Product)
                    .WithMany(product => product.OrderItems)
                    .HasForeignKey(item => item.ProductId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.ToTable(table =>
                {
                    table.HasCheckConstraint("CK_OrderItems_UnitPrice", "[UnitPrice] >= 0");
                    table.HasCheckConstraint("CK_OrderItems_Quantity", "[Quantity] > 0");
                });
            });

            builder.Entity<HomeMedia>(entity =>
            {
                entity.Property(media => media.HeroVideoUrl).HasMaxLength(500);
                entity.Property(media => media.HeroPosterUrl).HasMaxLength(500);
                entity.Property(media => media.PromoImageUrl).HasMaxLength(500);
                entity.Property(media => media.DealTitle).HasMaxLength(200);
                entity.Property(media => media.DealText).HasMaxLength(300);
            });

            builder.Entity<NewsletterSubscriber>(entity =>
            {
                entity.HasIndex(subscriber => subscriber.Email).IsUnique();
                entity.Property(subscriber => subscriber.Email).HasMaxLength(320);
                entity.Property(subscriber => subscriber.Source).HasMaxLength(100);
                entity.Property(subscriber => subscriber.IpAddress).HasMaxLength(64);
                entity.Property(subscriber => subscriber.UserAgent).HasMaxLength(512);
            });

            builder.Entity<SiteVisit>(entity =>
            {
                entity.HasIndex(visit => visit.VisitorId);
                entity.HasIndex(visit => visit.VisitedAt);
                entity.Property(visit => visit.VisitorId).HasMaxLength(64);
                entity.Property(visit => visit.IpAddress).HasMaxLength(64);
                entity.Property(visit => visit.UserAgent).HasMaxLength(1024);
                entity.Property(visit => visit.Path).HasMaxLength(1024);
                entity.Property(visit => visit.Referrer).HasMaxLength(1024);
                entity.Property(visit => visit.Language).HasMaxLength(128);
                entity.Property(visit => visit.Country).HasMaxLength(8);
                entity.Property(visit => visit.DeviceType).HasMaxLength(32);
                entity.Property(visit => visit.Browser).HasMaxLength(64);
                entity.Property(visit => visit.Platform).HasMaxLength(64);
                entity.Property(visit => visit.SessionId).HasMaxLength(128);
                entity.Property(visit => visit.UserId).HasMaxLength(450);
            });

            builder.Entity<CookieConsentRecord>(entity =>
            {
                entity.HasIndex(consent => consent.VisitorId).IsUnique();
                entity.Property(consent => consent.VisitorId).HasMaxLength(64);
                entity.Property(consent => consent.Version).HasMaxLength(20);
                entity.Property(consent => consent.IpAddress).HasMaxLength(64);
                entity.Property(consent => consent.UserAgent).HasMaxLength(512);
            });
        }
    }
}
