using System;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ProjectMVC.Services
{
    public interface IEmailService
    {
        Task<bool> SendCouponEmailAsync(string toEmail, string couponCode, string customerName);
    }

    public class EmailService : IEmailService
    {
        private readonly IConfiguration _config;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration config, ILogger<EmailService> logger)
        {
            _config = config;
            _logger = logger;
        }

        public async Task<bool> SendCouponEmailAsync(string toEmail, string couponCode, string customerName)
        {
            try
            {
                var smtpServer = _config["EmailSettings:SmtpServer"] ?? "smtp.gmail.com";
                var portStr = _config["EmailSettings:Port"] ?? "587";
                int.TryParse(portStr, out int port);
                if (port == 0) port = 587;

                var senderEmail = _config["EmailSettings:SenderEmail"] ?? "noreply.ecommerceplatform@gmail.com";
                var senderName = _config["EmailSettings:SenderName"] ?? "ShopSphere E-Commerce";
                var password = _config["EmailSettings:Password"];
                var enableSsl = bool.Parse(_config["EmailSettings:EnableSsl"] ?? "true");

                var mail = new MailMessage
                {
                    From = new MailAddress(senderEmail, senderName),
                    Subject = $"Welcome to {senderName}! Your Special Discount Coupon 🎁",
                    IsBodyHtml = true
                };

                mail.To.Add(new MailAddress(toEmail, customerName));

                mail.Body = $@"
                <!DOCTYPE html>
                <html>
                <head>
                    <meta charset='utf-8'>
                    <style>
                        body {{ font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; background-color: #f4f7f6; margin: 0; padding: 20px; }}
                        .container {{ max-width: 580px; margin: 0 auto; background: #ffffff; border-radius: 12px; overflow: hidden; box-shadow: 0 4px 15px rgba(0,0,0,0.08); }}
                        .header {{ background: linear-gradient(135deg, #4f46e5 0%, #7c3aed 100%); padding: 30px; text-align: center; color: white; }}
                        .content {{ padding: 30px; text-align: center; color: #334155; }}
                        .coupon-box {{ background: #f8fafc; border: 2px dashed #4f46e5; border-radius: 8px; padding: 20px; margin: 25px 0; }}
                        .coupon-code {{ font-size: 28px; font-weight: 800; letter-spacing: 4px; color: #4f46e5; }}
                        .btn {{ display: inline-block; background: #4f46e5; color: #ffffff !important; text-decoration: none; padding: 12px 30px; border-radius: 6px; font-weight: 600; margin-top: 15px; }}
                        .footer {{ background: #f1f5f9; padding: 15px; text-align: center; font-size: 12px; color: #64748b; }}
                    </style>
                </head>
                <body>
                    <div class='container'>
                        <div class='header'>
                            <h1 style='margin:0; font-size: 24px;'>Welcome to {senderName}!</h1>
                        </div>
                        <div class='content'>
                            <h2>Hello {customerName},</h2>
                            <p>Thank you for signing in with Google! As a special welcome gift, enjoy an exclusive discount on your first shopping order.</p>
                            
                            <div class='coupon-box'>
                                <p style='margin: 0 0 8px 0; font-size: 13px; color: #64748b; text-transform: uppercase;'>Use Coupon Code</p>
                                <span class='coupon-code'>{couponCode}</span>
                            </div>

                            <p>Apply this code at checkout to claim your savings. Happy shopping!</p>
                        </div>
                        <div class='footer'>
                            <p style='margin:0;'>© {DateTime.UtcNow.Year} {senderName}. All rights reserved.</p>
                        </div>
                    </div>
                </body>
                </html>";

                // If password is not configured or in development mode, log mock delivery gracefully
                if (string.IsNullOrEmpty(password) || password.Contains("YOUR_"))
                {
                    _logger.LogInformation("[DEV MOCK EMAIL] Simulated sending welcome coupon {Code} to {Email}", couponCode, toEmail);
                    return true;
                }

                var username = _config["EmailSettings:Username"] ?? senderEmail;

                using var client = new SmtpClient(smtpServer, port)
                {
                    Credentials = new NetworkCredential(username, password),
                    EnableSsl = enableSsl,
                    Timeout = 10000
                };

                await client.SendMailAsync(mail);
                _logger.LogInformation("Welcome coupon email sent successfully to {Email}", toEmail);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send coupon email to {Email}", toEmail);
                return false;
            }
        }
    }
}
