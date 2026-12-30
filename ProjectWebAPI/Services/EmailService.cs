using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MimeKit;
using ProjectWebAPI.Models;

namespace ProjectWebAPI.Services
{
    public class EmailService : IEmailService
    {
        private readonly EmailSettings _settings;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
        {
            _logger = logger;
            _settings = new EmailSettings();
            configuration.GetSection("EmailSettings").Bind(_settings);
        }

        private async Task<string> LoadTemplateAsync(string templateName)
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Templates", templateName);
            if (!File.Exists(path))
            {
                path = Path.Combine(Directory.GetCurrentDirectory(), "Templates", templateName);
            }

            if (!File.Exists(path))
            {
                throw new FileNotFoundException($"Email template not found: {templateName}", path);
            }

            return await File.ReadAllTextAsync(path);
        }

        public async Task<bool> SendEmailAsync(string toEmail, string subject, string htmlBody)
        {
            if (string.IsNullOrWhiteSpace(_settings.Username) || 
                string.IsNullOrWhiteSpace(_settings.Password) || 
                string.IsNullOrWhiteSpace(_settings.SenderEmail) ||
                _settings.Password.Contains("PASTE_YOUR_BREVO_KEY"))
            {
                _logger.LogWarning("Email sending skipped");
                return false;
            }

            try
            {
                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(_settings.SenderName, _settings.SenderEmail));
                message.To.Add(MailboxAddress.Parse(toEmail));
                message.Subject = subject;

                var builder = new BodyBuilder
                {
                    HtmlBody = htmlBody
                };
                message.Body = builder.ToMessageBody();

                using var client = new SmtpClient();
                
                // Connect with StartTls
                await client.ConnectAsync(_settings.SmtpServer, _settings.Port, SecureSocketOptions.StartTls);
                await client.AuthenticateAsync(_settings.Username, _settings.Password);
                await client.SendAsync(message);
                await client.DisconnectAsync(true);

                _logger.LogInformation("Email sent successfully to {ToEmail} with subject '{Subject}'", toEmail, subject);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email to {ToEmail}: {Message}", toEmail, ex.Message);
                return false;
            }
        }

        public async Task SendWelcomeEmailAsync(string toEmail, string fullName)
        {
            var template = await LoadTemplateAsync("WelcomeEmail.html");
            var body = template
                .Replace("{{FullName}}", fullName)
                .Replace("{{StoreUrl}}", "https://localhost:7002/")
                .Replace("{{Year}}", DateTime.UtcNow.Year.ToString());

            await SendEmailAsync(toEmail, "Welcome to ShopSphere!", body);
        }

        public async Task SendOrderConfirmationAsync(Order order, User user)
        {
            var itemsHtml = new StringBuilder();
            if (order.OrderItems != null)
            {
                foreach (var item in order.OrderItems)
                {
                    var prodName = item.Product?.Name ?? $"Product #{item.ProductId}";
                                itemsHtml.Append($@"
            <tr style='border-bottom: 1px solid #f1f5f9;'>
            <td style='padding: 12px 8px; font-size: 14px;'><strong>{prodName}</strong></td>
            <td style='padding: 12px 8px; text-align: center; font-size: 14px;'>× {item.Quantity}</td>
            <td style='padding: 12px 8px; text-align: right; font-weight: 600; font-size: 14px;'>₹{item.Subtotal:N2}</td>
            </tr>");
                }
            }

            var template = await LoadTemplateAsync("OrderConfirmation.html");
            var body = template
                .Replace("{{OrderId}}", order.OrderId.ToString())
                .Replace("{{FullName}}", user.FullName)
                .Replace("{{ItemsRows}}", itemsHtml.ToString())
                .Replace("{{TotalAmount}}", order.TotalAmount.ToString("N2"))
                .Replace("{{PaymentMethod}}", order.PaymentMethod ?? "Online")
                .Replace("{{PaymentStatus}}", order.PaymentStatus ?? "Completed")
                .Replace("{{ShippingAddress}}", order.ShippingAddress ?? "")
                .Replace("{{OrderUrl}}", $"https://localhost:7002/Order/Details/{order.OrderId}")
                .Replace("{{Year}}", DateTime.UtcNow.Year.ToString());

            await SendEmailAsync(user.Email, $"Order Confirmed - #{order.OrderId} (ShopSphere)", body);
        }

        public async Task SendShipmentTrackingAsync(Order order, User user, string courier, string trackingNumber)
        {
            var template = await LoadTemplateAsync("ShipmentTracking.html");
            var body = template
                .Replace("{{OrderId}}", order.OrderId.ToString())
                .Replace("{{FullName}}", user.FullName)
                .Replace("{{Courier}}", courier)
                .Replace("{{TrackingNumber}}", trackingNumber)
                .Replace("{{OrderUrl}}", $"https://localhost:7002/Order/Details/{order.OrderId}")
                .Replace("{{Year}}", DateTime.UtcNow.Year.ToString());

            await SendEmailAsync(user.Email, $"Your Order #{order.OrderId} Has Shipped! ({courier} - {trackingNumber})", body);
        }

        public async Task SendOrderCancelledAsync(Order order, User user, string? reason, bool isRefunded)
        {
            var reasonHtml = string.IsNullOrEmpty(reason) ? "" : $"<p><strong>Reason:</strong> {reason}</p>";
            var refundHtml = isRefunded
                ? $"<div style='background: #fef3c7; border: 1px solid #fde68a; padding: 12px; border-radius: 8px; margin: 16px 0; color: #92400e; font-size: 13px;'><strong>Refund Status:</strong> Your payment of ₹{order.TotalAmount:N2} has been initiated for refund back to your original payment method.</div>"
                : "";

            var template = await LoadTemplateAsync("OrderCancelled.html");
            var body = template
                .Replace("{{OrderId}}", order.OrderId.ToString())
                .Replace("{{FullName}}", user.FullName)
                .Replace("{{ReasonHtml}}", reasonHtml)
                .Replace("{{RefundHtml}}", refundHtml)
                .Replace("{{Year}}", DateTime.UtcNow.Year.ToString());

            await SendEmailAsync(user.Email, $"Order #{order.OrderId} Cancelled (ShopSphere)", body);
        }

        public async Task SendPasswordChangedAlertAsync(string toEmail, string fullName)
        {
            var template = await LoadTemplateAsync("PasswordChangedAlert.html");
            var body = template
                .Replace("{{FullName}}", fullName)
                .Replace("{{Year}}", DateTime.UtcNow.Year.ToString());

            await SendEmailAsync(toEmail, "Security Alert: Your ShopSphere Password Was Changed", body);
        }

        public async Task<bool> SendOtpEmailAsync(string toEmail, string otpCode, string purpose = "Account Registration")
        {
            var template = await LoadTemplateAsync("OtpEmail.html");
            var body = template
                .Replace("{{Purpose}}", purpose)
                .Replace("{{PurposeLower}}", purpose.ToLower())
                .Replace("{{OtpCode}}", otpCode)
                .Replace("{{Year}}", DateTime.UtcNow.Year.ToString());

            return await SendEmailAsync(toEmail, $"{otpCode} is your ShopSphere verification code", body);
        }
    }
}
