using Thrift_Society_Management_PVR_LTD_2026.Data;
using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Emergency_Loan;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using System.Data;



namespace Thrift_Society_Management_PVR_LTD_2026.Controllers
{
    [Authorize(AuthenticationSchemes = "MyCookieAuth")]
    public class EmergencyLoanRequestsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public EmergencyLoanRequestsController(ApplicationDbContext context)
        {
            _context = context;
        }

        
        public async Task<IActionResult> Index()
        {
            var applicationDbContext = _context.EmergencyLoanRequests.Include(e => e.Member);
            return View(await applicationDbContext.ToListAsync());
        }

       
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var emergencyLoanRequest = await _context.EmergencyLoanRequests
                .Include(e => e.Member)
                .Include(e => e.SocietyLeader)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (emergencyLoanRequest == null)
            {
                return NotFound();
            }

            return View(emergencyLoanRequest);
        }


        [HttpGet]
        public async Task<IActionResult> Create(int memberId)
        {
            var member = await _context.Members
                .Where(m => m.Id == memberId)
                .Select(m => new
                {
                    m.Id,
                    m.MemberFullName,
                    m.MemberCode,
                    m.MobileNumber,
                    m.Email,
                    m.JoinDate,
                    m.IsActive
                })
                .FirstOrDefaultAsync();

            if (member == null)
                return NotFound("Invalid Member");

          
            bool hasActiveLoan = await _context.EmergencyLoans
                .AnyAsync(l => l.MemberId == memberId && !l.IsClosed && !l.IsDeleted);

            if (hasActiveLoan)
            {
                TempData["ErrorMessage"] = "Cannot create request. Member already has an active loan.";

                return RedirectToAction("MemberDashboard", "Members",
                    new { memberCode = member.MemberCode });
            }

            var existingRequest = await _context.EmergencyLoanRequests
              .AnyAsync(x => x.MemberId == memberId);

            if (existingRequest)
            {
                var memberCode = await _context.Members
                    .Where(x => x.Id == memberId)
                    .Select(x => x.MemberCode)
                    .FirstOrDefaultAsync();

                TempData["ErrorMessage"] = "Emergency loan request already submitted.";

                return RedirectToAction("MemberDashboard", "Members",
                    new { memberCode = memberCode });
            }
            var model = new EmergencyLoanRequest
            {
                MemberId = memberId,
                RequestedAt = DateTime.Now,
                ActionAt = DateTime.Now,
                ActionBy = User.Identity?.Name,
                Status = LoanStatus.Pending
            };

            ViewBag.MemberInfo = member;

            ViewData["LeaderId"] = new SelectList(
                _context.SocietyLeaders
                .Where(x => x.IsActive && !x.IsDeleted),
                "Id",
                "LeaderName"
            );

            return View(model);
        }



        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(EmergencyLoanRequest emergencyLoanRequest)
        {
            var member = await _context.Members
                .Where(x => x.Id == emergencyLoanRequest.MemberId)
                .Select(m => new
                {
                    m.Id,
                    m.MemberFullName,
                    m.MemberCode,
                    m.MobileNumber,
                    m.Email,
                    m.JoinDate,
                    m.IsActive
                })
                .FirstOrDefaultAsync();

            if (member == null)
            {
                ModelState.AddModelError("", "Invalid Member");
            }

            if (ModelState.IsValid)
            {
                var newIdParam = new SqlParameter("@NewRequestId", SqlDbType.Int)
                { Direction = ParameterDirection.Output };

                var codeParam = new SqlParameter("@ResultCode", SqlDbType.Int)
                { Direction = ParameterDirection.Output };

                var msgParam = new SqlParameter("@ResultMessage", SqlDbType.NVarChar, 500)
                { Direction = ParameterDirection.Output };

                await _context.Database.ExecuteSqlRawAsync(
                    "EXEC sp_CreateEmergencyLoanRequest " +
                    "@MemberId, @LoanAmount, @InterestRate, @TotalEMIs, " +
                    "@Reason, @RequestedLeaderId, @ActionBy, " +
                    "@NewRequestId OUTPUT, @ResultCode OUTPUT, @ResultMessage OUTPUT",

                    new SqlParameter("@MemberId", emergencyLoanRequest.MemberId),
                    new SqlParameter("@LoanAmount", emergencyLoanRequest.LoanAmount),
                    new SqlParameter("@InterestRate", emergencyLoanRequest.InterestRate),
                    new SqlParameter("@TotalEMIs", emergencyLoanRequest.TotalEMIs),
                    new SqlParameter("@Reason", (object?)emergencyLoanRequest.Reason ?? DBNull.Value),
                    new SqlParameter("@RequestedLeaderId", (object?)emergencyLoanRequest.RequestedLeaderId ?? DBNull.Value),
                    new SqlParameter("@ActionBy", User.Identity?.Name ?? "System"),
                    newIdParam, codeParam, msgParam
                );

                int resultCode = (int)codeParam.Value;
                string resultMessage = msgParam.Value?.ToString() ?? "Unknown error occurred.";

                if (resultCode == 0)
                {
                    TempData["SuccessMessage"] = resultMessage;
                    return RedirectToAction("MemberDashboard", "Members",
                        new { memberCode = member?.MemberCode });
                }
                else
                {
                    TempData["ErrorMessage"] = resultMessage;
                    ModelState.AddModelError("", resultMessage);
                }
            }

            ViewData["MemberId"] = new SelectList(_context.Members, "Id", "AadharNumber", emergencyLoanRequest.MemberId);
            ViewData["LeaderId"] = new SelectList(
                _context.SocietyLeaders
                .Where(x => x.IsActive && !x.IsDeleted),
                "Id",
                "LeaderName",
                emergencyLoanRequest.RequestedLeaderId
            );
            ViewBag.MemberInfo = member;

            return View(emergencyLoanRequest);
        }




        [HttpPost]
        public async Task<IActionResult> ApproveLoanRequest(
                                         int RequestId,
                                         int MemberId,
                                         decimal LoanAmount,
                                         decimal InterestRate,
                                         int TotalEMIs,
                                         DateTime StartDate)
        {
            var request = await _context.EmergencyLoanRequests
                .FirstOrDefaultAsync(x => x.Id == RequestId);

            if (request == null)
                return NotFound();

        
            request.MemberId = MemberId;
            request.ApprovedAmount = LoanAmount;
            request.InterestRate = InterestRate;
            request.TotalEMIs = TotalEMIs;
            request.RepaymentStartDate = StartDate;
            
            request.Status = LoanStatus.Pending;
            request.ActionAt = DateTime.Now;
            request.ActionBy = User?.Identity?.Name;

            await _context.SaveChangesAsync();

           
            TempData["SuccessMessage"] = $"Loan Request #{request.Id} successfully approved. You can now create the loan for the member.";

         
            return RedirectToAction("Details", new { id = request.Id });
        }



        [HttpGet]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var request = await _context.EmergencyLoanRequests
                .Where(x => x.Id == id)
                .FirstOrDefaultAsync();

            if (request == null)
                return NotFound();

            var member = await _context.Members
                .Where(m => m.Id == request.MemberId)
                .Select(m => new
                {
                    m.Id,
                    m.MemberFullName,
                    m.MemberCode,
                    m.MobileNumber,
                    m.Email,
                    m.JoinDate,
                    m.IsActive
                })
                .FirstOrDefaultAsync();

            if (member == null)
                return NotFound("Invalid Member");

            bool hasActiveLoan = await _context.EmergencyLoans
                .AnyAsync(l => l.MemberId == request.MemberId && !l.IsClosed && !l.IsDeleted);

            if (hasActiveLoan)
            {
                TempData["ErrorMessage"] = "Cannot edit request. Member already has an active loan.";

                return RedirectToAction("MemberDashboard", "Members",
                    new { memberCode = member.MemberCode });
            }

            ViewBag.MemberInfo = member;

            ViewData["LeaderId"] = new SelectList(
                _context.SocietyLeaders
                .Where(x => x.IsActive && !x.IsDeleted),
                "Id",
                "LeaderName",
                request.RequestedLeaderId
            );

            return View(request);
        }





        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, EmergencyLoanRequest emergencyLoanRequest)
        {
            if (id != emergencyLoanRequest.Id)
                return NotFound();

            var member = await _context.Members
                .Where(x => x.Id == emergencyLoanRequest.MemberId)
                .Select(m => new
                {
                    m.Id,
                    m.MemberFullName,
                    m.MemberCode,
                    m.MobileNumber,
                    m.Email,
                    m.JoinDate,
                    m.IsActive
                })
                .FirstOrDefaultAsync();

            if (member == null)
            {
                ModelState.AddModelError("", "Invalid Member");
            }

            if (ModelState.IsValid)
            {
                var codeParam = new SqlParameter("@ResultCode", SqlDbType.Int)
                { Direction = ParameterDirection.Output };

                var msgParam = new SqlParameter("@ResultMessage", SqlDbType.NVarChar, 500)
                { Direction = ParameterDirection.Output };

                await _context.Database.ExecuteSqlRawAsync(
                    "EXEC sp_UpdateEmergencyLoanRequest " +
                    "@Id, @LoanAmount, @InterestRate, @TotalEMIs, " +
                    "@Reason, @RequestedLeaderId, @ActionBy, " +
                    "@ResultCode OUTPUT, @ResultMessage OUTPUT",

                    new SqlParameter("@Id", emergencyLoanRequest.Id),
                    new SqlParameter("@LoanAmount", emergencyLoanRequest.LoanAmount),
                    new SqlParameter("@InterestRate", emergencyLoanRequest.InterestRate),
                    new SqlParameter("@TotalEMIs", emergencyLoanRequest.TotalEMIs),
                    new SqlParameter("@Reason", (object?)emergencyLoanRequest.Reason ?? DBNull.Value),
                    new SqlParameter("@RequestedLeaderId", (object?)emergencyLoanRequest.RequestedLeaderId ?? DBNull.Value),
                    new SqlParameter("@ActionBy", User.Identity?.Name ?? "System"),
                    codeParam, msgParam
                );

                int resultCode = (int)codeParam.Value;
                string resultMessage = msgParam.Value?.ToString() ?? "Unknown error occurred.";

                if (resultCode == 0)
                {
                    TempData["SuccessMessage"] = resultMessage;
                    return RedirectToAction("MemberDashboard", "Members",
                        new { memberCode = member?.MemberCode });
                }
                else
                {
                    TempData["ErrorMessage"] = resultMessage;
                    ModelState.AddModelError("", resultMessage);
                }
            }

            ViewData["LeaderId"] = new SelectList(
                _context.SocietyLeaders
                .Where(x => x.IsActive && !x.IsDeleted),
                "Id",
                "LeaderName",
                emergencyLoanRequest.RequestedLeaderId
            );
            ViewBag.MemberInfo = member;

            return View(emergencyLoanRequest);
        }




        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var emergencyLoanRequest = await _context.EmergencyLoanRequests
                .Include(e => e.Member)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (emergencyLoanRequest == null)
                return NotFound();

            // Block deletion if member has active loan
            bool hasActiveLoan = await _context.EmergencyLoans
                .AnyAsync(l => l.MemberId == emergencyLoanRequest.MemberId && l.IsClosed == false && l.IsDeleted == false);

            if (hasActiveLoan)
            {
                TempData["ErrorMessage"] = "Cannot delete request. Member already has an active loan.";
                return RedirectToAction(nameof(Index));
            }

            return View(emergencyLoanRequest);
        }





       
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var emergencyLoanRequest = await _context.EmergencyLoanRequests.FindAsync(id);
            if (emergencyLoanRequest != null)
            {
                _context.EmergencyLoanRequests.Remove(emergencyLoanRequest);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool EmergencyLoanRequestExists(int id)
        {
            return _context.EmergencyLoanRequests.Any(e => e.Id == id);
        }
    }
}
