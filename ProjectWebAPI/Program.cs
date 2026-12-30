using System;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using ProjectWebAPI.Data;
using ProjectWebAPI.Helpers;
using ProjectWebAPI.Services;

var builder = WebApplication.CreateBuilder(args);

// 1. Connection String & DB Context
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// 2. Add Helpers & Services
builder.Services.AddMemoryCache();
builder.Services.AddScoped<JwtHelper>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<ProductService>();
builder.Services.AddScoped<CartService>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<PaymentService>();
builder.Services.AddScoped<CouponService>();
builder.Services.AddScoped<WishlistService>();
builder.Services.AddScoped<ReturnService>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<AddressService>();
builder.Services.AddTransient<IEmailService, EmailService>();

// 3. Configure Controllers
builder.Services.AddControllers();

// 4. Configure Swagger with JWT support
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "EcommerceAPI", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Example: \"Bearer {token}\"",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            }
            Array.Empty<string>()
        }
    });
});

// 5. JWT Authentication Setup
var keyString = builder.Configuration["Jwt:Key"] ?? "SuperSecretKeyForECommercePlatform2026!WithExtraSecurityAndLength";
var key = Encoding.UTF8.GetBytes(keyString);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false; // Dev environment
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,

        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "EcommerceAPI",
        ValidAudience = builder.Configuration["Jwt:Audience"] ?? "EcommerceMVC",
        IssuerSigningKey = new SymmetricSecurityKey(key),
        ClockSkew = TimeSpan.Zero
    };
});

// 6. CORS policy for MVC Frontend
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowMVC", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// Seed/Update Admin password hash & schema updates on startup
using (var scope = app.Services.CreateScope())
{
    try
    {
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // 1. Ensure new columns exist in database safely
        try
        {
            context.Database.ExecuteSqlRaw(@"
                -- Addresses table additions
                IF EXISTS (SELECT * FROM sys.tables WHERE name = 'Addresses')
                BEGIN
                    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Addresses') AND name = 'FullAddress')
                        ALTER TABLE Addresses ADD FullAddress NVARCHAR(500) NULL;

                    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Addresses') AND name = 'Landmark')
                        ALTER TABLE Addresses ADD Landmark NVARCHAR(200) NULL;

                    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Addresses') AND name = 'Latitude')
                        ALTER TABLE Addresses ADD Latitude DECIMAL(18,8) NOT NULL DEFAULT 0;

                    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Addresses') AND name = 'Longitude')
                        ALTER TABLE Addresses ADD Longitude DECIMAL(18,8) NOT NULL DEFAULT 0;

                    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Addresses') AND name = 'PostalCode')
                        ALTER TABLE Addresses ADD PostalCode NVARCHAR(20) NULL;

                    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Addresses') AND name = 'CreatedAt')
                        ALTER TABLE Addresses ADD CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE();
                END

                -- Users table additions
                IF EXISTS (SELECT * FROM sys.tables WHERE name = 'Users')
                BEGIN
                    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'GoogleId')
                        ALTER TABLE Users ADD GoogleId NVARCHAR(150) NULL;
                END

                -- Coupons table additions
                IF EXISTS (SELECT * FROM sys.tables WHERE name = 'Coupons')
                BEGIN
                    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Coupons') AND name = 'IsPublic')
                        ALTER TABLE Coupons ADD IsPublic BIT NOT NULL DEFAULT 1;
                END
            ");
            Console.WriteLine("Database schema verified and updated successfully.");
        }
        catch (Exception sqlEx)
        {
            Console.WriteLine($"Schema update notice: {sqlEx.Message}");
        }

        // 2. Admin user check
        var admin = context.Users.FirstOrDefault(u => u.Email == "admin@shop.com");
        if (admin != null && (admin.PasswordHash == "HASHED_PASSWORD" || admin.PasswordHash == "admin"))
        {
            admin.PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123");
            Console.WriteLine("Admin user password successfully updated to BCrypt hash.");
        }

        // 3. Upgrade existing notifications to show product name instead of generic "Order #X"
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

            // 5. Synchronize existing Product.ImageUrl with ProductImages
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
        catch (Exception notifEx)
        {
            Console.WriteLine($"Notification/Image upgrade notice: {notifEx.Message}");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error seeding database: {ex.Message}");
    }
}

// HTTP pipeline


if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("AllowMVC");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
