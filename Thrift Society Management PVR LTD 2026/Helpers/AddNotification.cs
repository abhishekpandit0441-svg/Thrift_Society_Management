using Thrift_Society_Management_PVR_LTD_2026.Data;
using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using Microsoft.AspNetCore.Http;

namespace Thrift_Society_Management_PVR_LTD_2026.Helpers
{
    public class NotificationHelper
    {
        private readonly ApplicationDbContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public NotificationHelper(ApplicationDbContext context, IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task AddNotification(string title, string message, NotificationType type = NotificationType.Info)
        {
            var userName = _httpContextAccessor.HttpContext?.User?.Identity?.Name ?? "Admin";

            var notification = new SystemNotification
            {
                Title = title,
                Message = message,
                Type = type,
                IsRead = false,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = userName
            };

            _context.SystemNotifications.Add(notification);
            await _context.SaveChangesAsync();
        }
    }
}