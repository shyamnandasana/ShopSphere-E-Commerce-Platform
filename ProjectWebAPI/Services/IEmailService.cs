using System.Threading.Tasks;
using ProjectWebAPI.Models;

namespace ProjectWebAPI.Services
{
    public interface IEmailService
    {
        Task<bool> SendEmailAsync(string toEmail, string subject, string htmlBody);
        Task SendWelcomeEmailAsync(string toEmail, string fullName);
        Task SendOrderConfirmationAsync(Order order, User user);
        Task SendShipmentTrackingAsync(Order order, User user, string courier, string trackingNumber);
        Task SendOrderCancelledAsync(Order order, User user, string? reason, bool isRefunded);
        Task SendPasswordChangedAlertAsync(string toEmail, string fullName);
        Task<bool> SendOtpEmailAsync(string toEmail, string otpCode, string purpose = "Account Registration");
    }
}
