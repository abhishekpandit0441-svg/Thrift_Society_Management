using Thrift_Society_Management_PVR_LTD_2026.Data;
using Thrift_Society_Management_PVR_LTD_2026.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Thrift_Society_Management_PVR_LTD_2026.Controllers
{
    [Authorize(AuthenticationSchemes = "MyCookieAuth")]
    public class ShareInterestController : Controller
    {
        private readonly ShareInterestService _service;
        private readonly ApplicationDbContext _db;

        public ShareInterestController(
            ShareInterestService service,
            ApplicationDbContext db)
        {
            _service = service;
            _db = db;
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RunAnnual(int fy, string adminId, string adminPassword)
        {
           
            var admin = await _db.AdminAccounts
                .FirstOrDefaultAsync(a => a.AccountId == adminId && a.Password == adminPassword);

            if (admin == null)
            {
                TempData["ErrorMessage"] = "Invalid admin credentials. Share interest not applied.";
                return RedirectToAction("Index", "ShareInterest");
            }

         
            var batch = await _service.ApplyAnnualInterestAsync(
                financialYear: fy,
                runBy: admin.Name
            );

            TempData["SuccessMessage"] =
                $"Share interest applied successfully. Members processed: {batch.TotalMembersProcessed}";

            return RedirectToAction("Index", "ShareInterest");
        }




        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RunForMember(int memberId, int fy)
        {
            await _service.ApplyAnnualInterestAsync(
                financialYear: fy,
                runBy: User.Identity?.Name,
                onlyForMember: true,
                memberId: memberId
            );

            TempData["SuccessMessage"] =
                "Share interest applied successfully for this member.";

            return RedirectToAction("Ledger", "Members", new { id = memberId });
        }
    }
}
