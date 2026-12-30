using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using ProjectWebAPI.Models;

namespace ProjectWebAPI.Data
{
    public static class DbInitializer
    {
        public static void Initialize(AppDbContext context)
        {
            // 1. Baseline Migration Check:
            // If the database already existed prior to enabling EF Migrations, record InitialCreate
            try
            {
                context.Database.ExecuteSqlRaw(@"
                    IF EXISTS (SELECT * FROM sys.tables WHERE name = 'Categories')
                    AND NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE MigrationId = '20261009161332_InitialCreate')
                    BEGIN
                        INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
                        VALUES ('20261009161332_InitialCreate', '8.0.0');
                    END
                ");
            }
            catch
            {
                // In case __EFMigrationsHistory is still being initialized
            }

            // 2. Apply any pending EF Core Migrations automatically on startup
            try
            {
                if (context.Database.GetPendingMigrations().Any())
                {
                    context.Database.Migrate();
                    Console.WriteLine("EF Core Migrations applied successfully.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Migration notice: {ex.Message}");
            }

            // 3. Seed / Verify Admin User
            SeedAdminUser(context);

            // 4. Data Synchronization & Fixes
            SyncProductGalleryImages(context);
            RetrofitLegacyNotifications(context);
        }

        private static void SeedAdminUser(AppDbContext context)
        {
            try
            {
                var admin = context.Users.FirstOrDefault(u => u.Email == "admin@shop.com");
                if (admin != null && (admin.PasswordHash == "HASHED_PASSWORD" || admin.PasswordHash == "admin"))
                {
                    admin.PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123");
                    context.SaveChanges();
                    Console.WriteLine("Admin user password successfully updated to BCrypt hash.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Admin seed error: {ex.Message}");
            }
        }

        private static void SyncProductGalleryImages(AppDbContext context)
        {
            try
            {
                var mismatchedImages = context.ProductImages
                    .Include(pi => pi.Product)
                    .Where(pi => pi.Product != null && !string.IsNullOrEmpty(pi.Product.ImageUrl) && pi.ImageUrl != pi.Product.ImageUrl && pi.IsMain)
                    .ToList();

                if (mismatchedImages.Count > 0)
                {
                    foreach (var mi in mismatchedImages)
                    {
                        mi.ImageUrl = mi.Product!.ImageUrl;
                    }
                    context.SaveChanges();
                    Console.WriteLine($"Synchronized {mismatchedImages.Count} mismatched product gallery main images.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Image sync notice: {ex.Message}");
            }
        }

        private static void RetrofitLegacyNotifications(AppDbContext context)
        {
            try
            {
                var orderNotifications = context.Notifications
                    .Where(n => n.Title.StartsWith("Order #"))
                    .ToList();

                if (orderNotifications.Any())
                {
                    foreach (var notif in orderNotifications)
                    {
                        int orderId = 0;
                        if (!string.IsNullOrEmpty(notif.RedirectUrl) && notif.RedirectUrl.Contains("/Order/Details/"))
                        {
                            var parts = notif.RedirectUrl.Split('/');
                            int.TryParse(parts.Last(), out orderId);
                        }

                        if (orderId > 0)
                        {
                            var orderItem = context.OrderItems
                                .Include(oi => oi.Product)
                                .FirstOrDefault(oi => oi.OrderId == orderId);

                            if (orderItem?.Product != null)
                            {
                                string prodName = orderItem.Product.Name;
                                notif.Title = notif.Title.Replace($"Order #{orderId} Status Updated", $"'{prodName}' - Status Updated")
                                                         .Replace($"Order #{orderId} Payment Status Updated", $"'{prodName}' - Payment Updated");

                                notif.Message = notif.Message.Replace($"Your order has been updated to:", $"Your order for '{prodName}' (Order #{orderId}) has been updated to:");
                            }
                        }
                    }
                    context.SaveChanges();
                    Console.WriteLine("Existing order notifications retrofitted with product names.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Notification upgrade notice: {ex.Message}");
            }
        }
    }
}
