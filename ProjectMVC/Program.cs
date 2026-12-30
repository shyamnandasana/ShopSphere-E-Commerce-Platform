using System;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ProjectMVC.Services;

var builder = WebApplication.CreateBuilder(args);

// 1. Add Controllers with Views and disable caching for back button security
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new Microsoft.AspNetCore.Mvc.ResponseCacheAttribute
    {
        NoStore = true,
        Location = Microsoft.AspNetCore.Mvc.ResponseCacheLocation.None
    });
});

// 2. Add MemoryCache, HttpContextAccessor and Session State Management
builder.Services.AddMemoryCache();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromDays(7);
    options.Cookie.Name = ".ShopSphere.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});

// 3. Configure Authentication: Cookie Authentication
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
.AddCookie(options =>
{
    options.Cookie.Name = ".ShopSphere.Auth";
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromDays(7);
    options.SlidingExpiration = true;
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.Cookie.IsEssential = true;
});

// 4. Register HTTP Clients and Custom Services
builder.Services.AddHttpClient<ApiService>();
builder.Services.AddScoped<AuthApiService>();
builder.Services.AddScoped<PaymentApiService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddSingleton<InvoicePdfService>();

// 5. Add SignalR for real-time order tracking and notifications
builder.Services.AddSignalR();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// 5. Enable Session & Authentication/Authorization Middleware
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

// Session Rehydration Middleware:
// If user is authenticated via Cookie (e.g. across page refreshes or after project re-run),
// restore Session variables from Cookie claims so user is never logged out unexpectedly.
app.Use(async (context, next) =>
{
    if (context.User.Identity?.IsAuthenticated == true)
    {
        var session = context.Session;
        if (string.IsNullOrEmpty(session.GetString("JWToken")))
        {
            var token = context.User.FindFirst("JWToken")?.Value;
            var role = context.User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;
            var userId = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                         ?? context.User.FindFirst("UserId")?.Value;
            var email = context.User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
            var name = context.User.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value;

            if (!string.IsNullOrEmpty(token)) session.SetString("JWToken", token);
            if (!string.IsNullOrEmpty(role)) session.SetString("UserRole", role);
            if (!string.IsNullOrEmpty(userId)) session.SetString("UserId", userId);
            if (!string.IsNullOrEmpty(email)) session.SetString("UserEmail", email);
            if (!string.IsNullOrEmpty(name)) session.SetString("UserFullName", name);
        }
    }
    await next();
});

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapHub<ProjectMVC.Hubs.OrderHub>("/orderHub");

app.Run();
