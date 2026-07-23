using Microsoft.AspNetCore.Mvc;
using Thrift_Society_Management_PVR_LTD_2026.Data;

namespace Thrift_Society_Management_PVR_LTD_2026.Controllers
{
    public class SystemNotifificationsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SystemNotifificationsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> MarkAsRead(int id)
        {
            var notif = await _context.SystemNotifications.FindAsync(id);

            if (notif != null)
            {
                notif.IsRead = true;
                await _context.SaveChangesAsync();
            }

            // Jahan bhi redirect karna ho
            return Redirect(Request.Headers["Referer"].ToString()
                   ?? "/");
        }
    }
}
