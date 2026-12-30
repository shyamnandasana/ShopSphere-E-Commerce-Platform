using Microsoft.EntityFrameworkCore;
using ProjectWebAPI.Models;

namespace ProjectWebAPI.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Category> Categories { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<Cart> Carts { get; set; }
        public DbSet<CartItem> CartItems { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<Review> Reviews { get; set; }
        public DbSet<Address> Addresses { get; set; }
        public DbSet<Coupon> Coupons { get; set; }
        public DbSet<CouponUsage> CouponUsages { get; set; }
        public DbSet<Wishlist> Wishlists { get; set; }
        public DbSet<ProductImage> ProductImages { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<Return> Returns { get; set; }
        public DbSet<Refund> Refunds { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // 1. Categories
            modelBuilder.Entity<Category>(entity =>
            {
                entity.ToTable("Categories");
                entity.HasKey(c => c.CategoryId);
                entity.Property(c => c.Name).IsRequired().HasMaxLength(100);
                entity.Property(c => c.Description).HasMaxLength(500);
                entity.Property(c => c.ImageUrl).HasMaxLength(500);
                entity.Property(c => c.IsActive).HasDefaultValue(true);
                entity.Property(c => c.CreatedAt).HasDefaultValueSql("GETDATE()");
            });

            // 2. Users
            modelBuilder.Entity<User>(entity =>
            {
                entity.ToTable("Users");
                entity.HasKey(u => u.UserId);
                entity.Property(u => u.UserId).HasMaxLength(450);
                entity.Property(u => u.FullName).IsRequired().HasMaxLength(100);
                entity.Property(u => u.Email).IsRequired().HasMaxLength(256);
                entity.HasIndex(u => u.Email).IsUnique();
                entity.Property(u => u.PasswordHash).IsRequired();
                entity.Property(u => u.PhoneNumber).HasMaxLength(20);
                entity.Property(u => u.GoogleId).HasMaxLength(150);
                entity.Property(u => u.Role).IsRequired().HasMaxLength(20).HasDefaultValue("Customer");
                entity.Property(u => u.IsActive).HasDefaultValue(true);
                entity.Property(u => u.CreatedAt).HasDefaultValueSql("GETDATE()");
            });

            // 3. Products
            modelBuilder.Entity<Product>(entity =>
            {
                entity.ToTable("Products");
                entity.HasKey(p => p.ProductId);
                entity.Property(p => p.Name).IsRequired().HasMaxLength(200);
                entity.Property(p => p.Price).HasColumnType("decimal(10,2)");
                entity.Property(p => p.DiscountPrice).HasColumnType("decimal(10,2)");
                entity.Property(p => p.Stock).HasDefaultValue(0);
                entity.Property(p => p.ImageUrl).HasMaxLength(500);
                entity.Property(p => p.Brand).HasMaxLength(100);
                entity.Property(p => p.Rating).HasColumnType("decimal(3,2)").HasDefaultValue(0.00m);
                entity.Property(p => p.IsActive).HasDefaultValue(true);
                entity.Property(p => p.CreatedAt).HasDefaultValueSql("GETDATE()");

                entity.HasOne(p => p.Category)
                    .WithMany(c => c.Products)
                    .HasForeignKey(p => p.CategoryId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // 4. Cart
            modelBuilder.Entity<Cart>(entity =>
            {
                entity.ToTable("Cart");
                entity.HasKey(c => c.CartId);
                entity.Property(c => c.UserId).HasMaxLength(450);
                entity.HasIndex(c => c.UserId).IsUnique();
                entity.Property(c => c.CreatedAt).HasDefaultValueSql("GETDATE()");

                entity.HasOne(c => c.User)
                    .WithOne(u => u.Cart)
                    .HasForeignKey<Cart>(c => c.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // 5. CartItems
            modelBuilder.Entity<CartItem>(entity =>
            {
                entity.ToTable("CartItems");
                entity.HasKey(ci => ci.CartItemId);
                entity.Property(ci => ci.Quantity).HasDefaultValue(1);
                entity.Property(ci => ci.UnitPrice).HasColumnType("decimal(10,2)");

                entity.HasOne(ci => ci.Cart)
                    .WithMany(c => c.CartItems)
                    .HasForeignKey(ci => ci.CartId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(ci => ci.Product)
                    .WithMany(p => p.CartItems)
                    .HasForeignKey(ci => ci.ProductId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // 6. Orders
            modelBuilder.Entity<Order>(entity =>
            {
                entity.ToTable("Orders");
                entity.HasKey(o => o.OrderId);
                entity.Property(o => o.UserId).HasMaxLength(450);
                entity.Property(o => o.OrderDate).HasDefaultValueSql("GETDATE()");
                entity.Property(o => o.TotalAmount).HasColumnType("decimal(10,2)");
                entity.Property(o => o.Status).HasMaxLength(50).HasDefaultValue("Pending");
                entity.Property(o => o.ShippingAddress).IsRequired().HasMaxLength(500);
                entity.Property(o => o.PaymentMethod).IsRequired().HasMaxLength(50);
                entity.Property(o => o.PaymentStatus).HasMaxLength(50).HasDefaultValue("Unpaid");
                entity.Property(o => o.Notes).HasMaxLength(500);

                entity.HasOne(o => o.User)
                    .WithMany(u => u.Orders)
                    .HasForeignKey(o => o.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // 7. OrderItems
            modelBuilder.Entity<OrderItem>(entity =>
            {
                entity.ToTable("OrderItems");
                entity.HasKey(oi => oi.OrderItemId);
                entity.Property(oi => oi.UnitPrice).HasColumnType("decimal(10,2)");
                
                // Computed column Subtotal
                entity.Property(oi => oi.Subtotal)
                    .HasColumnType("decimal(10,2)")
                    .HasComputedColumnSql("(Quantity * UnitPrice)", stored: true);

                entity.HasOne(oi => oi.Order)
                    .WithMany(o => o.OrderItems)
                    .HasForeignKey(oi => oi.OrderId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(oi => oi.Product)
                    .WithMany(p => p.OrderItems)
                    .HasForeignKey(oi => oi.ProductId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // 8. Payments
            modelBuilder.Entity<Payment>(entity =>
            {
                entity.ToTable("Payments");
                entity.HasKey(p => p.PaymentId);
                entity.Property(p => p.UserId).HasMaxLength(450);
                entity.Property(p => p.RazorpayOrderId).IsRequired().HasMaxLength(100);
                entity.Property(p => p.RazorpayPaymentId).HasMaxLength(100);
                entity.Property(p => p.RazorpaySignature).HasMaxLength(300);
                entity.Property(p => p.Amount).HasColumnType("decimal(10,2)");
                entity.Property(p => p.Currency).HasMaxLength(10).HasDefaultValue("INR");
                entity.Property(p => p.Method).HasMaxLength(50);
                entity.Property(p => p.Status).HasMaxLength(50).HasDefaultValue("Created");
                entity.Property(p => p.CreatedAt).HasDefaultValueSql("GETDATE()");

                entity.HasOne(p => p.Order)
                    .WithMany(o => o.Payments)
                    .HasForeignKey(p => p.OrderId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(p => p.User)
                    .WithMany(u => u.Payments)
                    .HasForeignKey(p => p.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // 9. Reviews
            modelBuilder.Entity<Review>(entity =>
            {
                entity.ToTable("Reviews");
                entity.HasKey(r => r.ReviewId);
                entity.Property(r => r.UserId).HasMaxLength(450);
                entity.Property(r => r.Comment).HasMaxLength(1000);
                entity.Property(r => r.CreatedAt).HasDefaultValueSql("GETDATE()");

                entity.HasOne(r => r.Product)
                    .WithMany(p => p.Reviews)
                    .HasForeignKey(r => r.ProductId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(r => r.User)
                    .WithMany(u => u.Reviews)
                    .HasForeignKey(r => r.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // 10. Addresses
            modelBuilder.Entity<Address>(entity =>
            {
                entity.ToTable("Addresses");
                entity.HasKey(a => a.AddressId);
                entity.Property(a => a.UserId).HasMaxLength(450);
                entity.Property(a => a.FullName).HasMaxLength(100);
                entity.Property(a => a.PhoneNumber).HasMaxLength(20);
                entity.Property(a => a.FullAddress).IsRequired().HasMaxLength(500);
                entity.Property(a => a.Landmark).HasMaxLength(200);
                entity.Property(a => a.Latitude).HasColumnType("decimal(18,8)");
                entity.Property(a => a.Longitude).HasColumnType("decimal(18,8)");
                entity.Property(a => a.AddressLine1).HasMaxLength(200);
                entity.Property(a => a.AddressLine2).HasMaxLength(200);
                entity.Property(a => a.City).IsRequired().HasMaxLength(100);
                entity.Property(a => a.State).IsRequired().HasMaxLength(100);
                entity.Property(a => a.PostalCode).HasMaxLength(20);
                entity.Property(a => a.PinCode).HasMaxLength(20);
                entity.Property(a => a.IsDefault).HasDefaultValue(false);
                entity.Property(a => a.CreatedAt).HasDefaultValueSql("GETDATE()");

                entity.HasOne(a => a.User)
                    .WithMany(u => u.Addresses)
                    .HasForeignKey(a => a.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // 11. Coupons
            modelBuilder.Entity<Coupon>(entity =>
            {
                entity.ToTable("Coupons");
                entity.HasKey(c => c.CouponId);
                entity.Property(c => c.Code).IsRequired().HasMaxLength(50);
                entity.HasIndex(c => c.Code).IsUnique();
                entity.Property(c => c.Description).HasMaxLength(200);
                entity.Property(c => c.DiscountType).IsRequired().HasMaxLength(20);
                entity.Property(c => c.DiscountValue).HasColumnType("decimal(10,2)");
                entity.Property(c => c.MinOrderAmount).HasColumnType("decimal(10,2)").HasDefaultValue(0);
                entity.Property(c => c.MaxDiscount).HasColumnType("decimal(10,2)");
                entity.Property(c => c.UsageLimit).HasDefaultValue(1);
                entity.Property(c => c.UsedCount).HasDefaultValue(0);
                entity.Property(c => c.IsActive).HasDefaultValue(true);
                entity.Property(c => c.CreatedAt).HasDefaultValueSql("GETDATE()");
            });

            // 12. CouponUsage
            modelBuilder.Entity<CouponUsage>(entity =>
            {
                entity.ToTable("CouponUsage");
                entity.HasKey(cu => cu.CouponUsageId);
                entity.Property(cu => cu.UserId).HasMaxLength(450);
                entity.Property(cu => cu.DiscountAmount).HasColumnType("decimal(10,2)");
                entity.Property(cu => cu.UsedAt).HasDefaultValueSql("GETDATE()");

                entity.HasOne(cu => cu.Coupon)
                    .WithMany(c => c.CouponUsages)
                    .HasForeignKey(cu => cu.CouponId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(cu => cu.User)
                    .WithMany(u => u.CouponUsages)
                    .HasForeignKey(cu => cu.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(cu => cu.Order)
                    .WithMany(o => o.CouponUsages)
                    .HasForeignKey(cu => cu.OrderId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // 13. Wishlists
            modelBuilder.Entity<Wishlist>(entity =>
            {
                entity.ToTable("Wishlists");
                entity.HasKey(w => w.WishlistId);
                entity.Property(w => w.UserId).HasMaxLength(450);
                entity.HasIndex(w => new { w.UserId, w.ProductId }).IsUnique();
                entity.Property(w => w.AddedAt).HasDefaultValueSql("GETDATE()");

                entity.HasOne(w => w.User)
                    .WithMany(u => u.Wishlists)
                    .HasForeignKey(w => w.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(w => w.Product)
                    .WithMany(p => p.Wishlists)
                    .HasForeignKey(w => w.ProductId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // 14. ProductImages
            modelBuilder.Entity<ProductImage>(entity =>
            {
                entity.ToTable("ProductImages");
                entity.HasKey(pi => pi.ImageId);
                entity.Property(pi => pi.ImageUrl).IsRequired().HasMaxLength(500);
                entity.Property(pi => pi.AltText).HasMaxLength(200);
                entity.Property(pi => pi.IsMain).HasDefaultValue(false);
                entity.Property(pi => pi.SortOrder).HasDefaultValue(0);
                entity.Property(pi => pi.CreatedAt).HasDefaultValueSql("GETDATE()");

                entity.HasOne(pi => pi.Product)
                    .WithMany(p => p.ProductImages)
                    .HasForeignKey(pi => pi.ProductId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // 15. Notifications
            modelBuilder.Entity<Notification>(entity =>
            {
                entity.ToTable("Notifications");
                entity.HasKey(n => n.NotificationId);
                entity.Property(n => n.UserId).HasMaxLength(450);
                entity.Property(n => n.Title).IsRequired().HasMaxLength(200);
                entity.Property(n => n.Message).IsRequired().HasMaxLength(500);
                entity.Property(n => n.Type).IsRequired().HasMaxLength(50);
                entity.Property(n => n.IsRead).HasDefaultValue(false);
                entity.Property(n => n.RedirectUrl).HasMaxLength(300);
                entity.Property(n => n.CreatedAt).HasDefaultValueSql("GETDATE()");

                entity.HasOne(n => n.User)
                    .WithMany(u => u.Notifications)
                    .HasForeignKey(n => n.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // 16. Returns
            modelBuilder.Entity<Return>(entity =>
            {
                entity.ToTable("Returns");
                entity.HasKey(r => r.ReturnId);
                entity.Property(r => r.UserId).HasMaxLength(450);
                entity.Property(r => r.Reason).IsRequired().HasMaxLength(500);
                entity.Property(r => r.Status).HasMaxLength(50).HasDefaultValue("Requested");
                entity.Property(r => r.ReturnType).HasMaxLength(50).HasDefaultValue("Refund");
                entity.Property(r => r.RequestedAt).HasDefaultValueSql("GETDATE()");
                entity.Property(r => r.AdminNote).HasMaxLength(500);

                entity.HasOne(r => r.Order)
                    .WithMany(o => o.Returns)
                    .HasForeignKey(r => r.OrderId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(r => r.User)
                    .WithMany(u => u.Returns)
                    .HasForeignKey(r => r.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // 17. Refunds
            modelBuilder.Entity<Refund>(entity =>
            {
                entity.ToTable("Refunds");
                entity.HasKey(r => r.RefundId);
                entity.Property(r => r.RazorpayRefundId).HasMaxLength(100);
                entity.Property(r => r.Amount).HasColumnType("decimal(10,2)");
                entity.Property(r => r.Status).HasMaxLength(50).HasDefaultValue("Pending");
                entity.Property(r => r.CreatedAt).HasDefaultValueSql("GETDATE()");

                entity.HasOne(r => r.Return)
                    .WithOne(ret => ret.Refund)
                    .HasForeignKey<Refund>(r => r.ReturnId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(r => r.Payment)
                    .WithMany(p => p.Refunds)
                    .HasForeignKey(r => r.PaymentId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}
