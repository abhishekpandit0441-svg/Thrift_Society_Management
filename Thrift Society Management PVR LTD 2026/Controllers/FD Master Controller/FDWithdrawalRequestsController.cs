using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Thrift_Society_Management_PVR_LTD_2026.Data;
using Thrift_Society_Management_PVR_LTD_2026.Helpers;
using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.FD_Master_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Member_ShareMoney_Model;


namespace Thrift_Society_Management_PVR_LTD_2026.Controllers
{
    [Authorize(AuthenticationSchemes = "MyCookieAuth")]
    public class FDWithdrawalRequestsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly NotificationHelper _notificationHelper;
        public FDWithdrawalRequestsController(ApplicationDbContext context, NotificationHelper notificationHelper)
        {
            _context = context;
            _notificationHelper = notificationHelper;
        }


        [HttpGet]
        public async Task<IActionResult> Index(
      string search,
      FDWithdrawalStatus? status,
      DateTime? fromDate,
      DateTime? toDate,
      int page = 1,
      int pageSize = 10)
        {
            var query = _context.FDWithdrawalRequests
                .Include(x => x.FDMaster)
                .Include(x => x.Member)
                .Include(x => x.RequestedLeader)
                .AsQueryable();

          
            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                query = query.Where(x =>
                    (x.Member != null && (
                        x.Member.MemberFullName.Contains(search) ||
                        x.Member.MemberCode.Contains(search) ||
                        x.Member.AadharNumber.Contains(search)
                    ))
                    ||
                    (x.FDMaster != null && x.FDMaster.FDNumber.Contains(search))
                );
            }

           
            if (status.HasValue)
                query = query.Where(x => x.Status == status.Value);

           
            if (fromDate.HasValue)
                query = query.Where(x => x.RequestedAt >= fromDate.Value);

            if (toDate.HasValue)
            {
                var endDate = toDate.Value.Date.AddDays(1);
                query = query.Where(x => x.RequestedAt < endDate);
            }

           
            ViewBag.TotalRequests = await _context.FDWithdrawalRequests.CountAsync();

            ViewBag.PendingRequests = await _context.FDWithdrawalRequests
                .Where(x => x.Status == FDWithdrawalStatus.Pending)
                .CountAsync();

            ViewBag.TotalAmount = await _context.FDWithdrawalRequests
                .SumAsync(x => (decimal?)x.RequestAmount) ?? 0;

            
            int totalRecords = await query.CountAsync();

            var data = await query
                .OrderByDescending(x => x.RequestedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            
            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalPages = (int)Math.Ceiling(totalRecords / (double)pageSize);

            ViewBag.Search = search;
            ViewBag.Status = status;
            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");

            return View(data);
        }


        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var fDWithdrawalRequest = await _context.FDWithdrawalRequests
                .Include(f => f.FDMaster)
                .Include(f => f.Member)
                .Include(f => f.RequestedLeader)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (fDWithdrawalRequest == null)
            {
                return NotFound();
            }

            return View(fDWithdrawalRequest);
        }
       




        [HttpGet]
        public async Task<IActionResult> Create(int? memberId, int? fdMasterId)
        {
            if (memberId == null || fdMasterId == null)
                return BadRequest("MemberId & FDMasterId both are required");

            var fd = await _context.FDMasters
                .Include(x => x.Member)
                .FirstOrDefaultAsync(x => x.Id == fdMasterId && x.MemberId == memberId);

            if (fd == null)
                return NotFound("Invalid FD selected");

            
            string memberCode = fd.Member.MemberCode;

          
            if (fd.Status == FDStatus.Closed)
            {
                TempData["Error"] = "This FD is already closed.";
                return RedirectToAction("MemberDashboard", "Members",
                    new { memberCode });
            }

          
            bool requestExistsForSameFDNumber = await _context.FDWithdrawalRequests
                .Include(x => x.FDMaster)
                .AnyAsync(x =>
                    x.FDMaster.FDNumber == fd.FDNumber &&
                    x.Status != FDWithdrawalStatus.Rejected &&
                    !x.IsDeleted);

            if (requestExistsForSameFDNumber)
            {
                TempData["Error"] = "A withdrawal request already exists for this FD.";
                return RedirectToAction("MemberDashboard", "Members",
                    new { memberCode });
            }

           
            bool alreadyPaid = await _context.FDWithdrawalRequests
                .AnyAsync(x =>
                    x.FDMasterId == fdMasterId &&
                    x.Status == FDWithdrawalStatus.Paid &&
                    !x.IsDeleted);

            if (alreadyPaid)
            {
                TempData["Error"] = "Withdrawal already completed for this FD.";
                return RedirectToAction("MemberDashboard", "Members",
                    new { memberCode });
            }

            
            bool pendingExists = await _context.FDWithdrawalRequests
                .AnyAsync(x =>
                    x.FDMasterId == fdMasterId &&
                    x.Status == FDWithdrawalStatus.Pending &&
                    !x.IsDeleted);

            if (pendingExists)
            {
                TempData["Warning"] = "A withdrawal request is already pending.";
                return RedirectToAction("MemberDashboard", "Members",
                    new { memberCode });
            }

            var bankAccounts = await _context.BankAccounts
                .Where(b => b.MemberId == memberId && b.IsActive)
                .ToListAsync();

            decimal principal = fd.PrincipalAmount;
            decimal interest = 0;
            decimal withdrawable;

            if (fd.Status == FDStatus.Matured)
            {
                withdrawable = fd.MaturityAmount ?? 0;
                interest = withdrawable - principal;
            }
            else
            {
                withdrawable = fd.CurrentBalance ?? principal;
            }

            var model = new FDWithdrawalRequest
            {
                MemberId = memberId.Value,
                FDMasterId = fdMasterId.Value,
                RequestedAt = DateTime.Now,
                Status = FDWithdrawalStatus.Pending,
                PenaltyPercent = fd.EarlyWithdrawalPenaltyPercent,
                RequestAmount = withdrawable
            };

            ViewBag.FDInfo = fd;
            ViewBag.BankAccounts = bankAccounts;
            ViewBag.Principal = principal;
            ViewBag.Interest = interest;
            ViewBag.Withdrawable = withdrawable;

            ViewData["RequestedLeaderId"] = new SelectList(
                _context.SocietyLeaders.Where(x => x.IsActive && !x.IsDeleted),
                "Id", "LeaderName"
            );

            return View(model);
        }


        //// GET: FDWithdrawalRequests/Create?memberId=5&fdMasterId=12
        //[HttpGet]
        //public async Task<IActionResult> Create(int? memberId, int? fdMasterId)
        //{
        //    if (memberId == null || fdMasterId == null)
        //        return BadRequest("MemberId & FDMasterId both are required");

        //    var fd = await _context.FDMasters
        //        .Include(x => x.Member)
        //        .FirstOrDefaultAsync(x => x.Id == fdMasterId && x.MemberId == memberId);

        //    if (fd == null)
        //        return NotFound("Invalid FD selected");

        //    // BLOCK if FD CLOSED
        //    if (fd.Status == FDStatus.Closed)
        //    {
        //        TempData["Error"] = "This FD is already closed.";
        //        return RedirectToAction("Details", "Members", new { id = memberId });
        //    }

        //    // BLOCK if PAID already
        //    bool alreadyPaid = await _context.FDWithdrawalRequests
        //        .AnyAsync(x => x.FDMasterId == fdMasterId && x.Status == FDWithdrawalStatus.Paid);

        //    if (alreadyPaid)
        //    {
        //        TempData["Error"] = "Withdrawal already completed for this FD.";
        //        return RedirectToAction("Details", "Members", new { id = memberId });
        //    }

        //    // BLOCK if PENDING exists
        //    bool pendingExists = await _context.FDWithdrawalRequests
        //        .AnyAsync(x => x.FDMasterId == fdMasterId && x.Status == FDWithdrawalStatus.Pending);

        //    if (pendingExists)
        //    {
        //        TempData["Warning"] = "A withdrawal request is already pending.";
        //        return RedirectToAction("Index");
        //    }

        //    var bankAccounts = await _context.BankAccounts
        //        .Where(b => b.MemberId == memberId && b.IsActive)
        //        .ToListAsync();

        //    decimal withdrawable;
        //    decimal principal = fd.PrincipalAmount;
        //    decimal interest = 0;

        //    if (fd.Status == FDStatus.Matured)
        //    {
        //        withdrawable = fd.MaturityAmount ?? 0;
        //        interest = withdrawable - principal;
        //    }
        //    else
        //    {
        //        withdrawable = fd.CurrentBalance ?? principal;
        //    }

        //    var model = new FDWithdrawalRequest
        //    {
        //        MemberId = memberId.Value,
        //        FDMasterId = fdMasterId.Value,
        //        RequestedAt = DateTime.Now,
        //        Status = FDWithdrawalStatus.Pending,
        //        PenaltyPercent = fd.EarlyWithdrawalPenaltyPercent,
        //        RequestAmount = withdrawable
        //    };

        //    ViewBag.FDInfo = fd;
        //    ViewBag.BankAccounts = bankAccounts;

        //    ViewBag.Principal = principal;
        //    ViewBag.Interest = interest;
        //    ViewBag.Withdrawable = withdrawable;

        //    ViewData["RequestedLeaderId"] = new SelectList(
        //        _context.SocietyLeaders.Where(x => x.IsActive && !x.IsDeleted),
        //        "Id", "LeaderName"
        //    );

        //    return View(model);
        //}


        //// POST: FDWithdrawalRequests/Create
        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> Create([Bind("FDMasterId,MemberId,RequestAmount,Reason,RequestedLeaderId,TransactionMode,ToBankAccountId,PenaltyPercent")] FDWithdrawalRequest fDWithdrawalRequest)
        //{
        //    if (!ModelState.IsValid)
        //    {
        //        ViewData["FDMasterId"] = new SelectList(_context.FDMasters, "Id", "FDNumber", fDWithdrawalRequest.FDMasterId);
        //        ViewData["MemberId"] = new SelectList(_context.Members, "Id", "MemberFullName", fDWithdrawalRequest.MemberId);
        //        ViewData["RequestedLeaderId"] = new SelectList(_context.SocietyLeaders, "Id", "LeaderName", fDWithdrawalRequest.RequestedLeaderId);
        //        return View(fDWithdrawalRequest);
        //    }

        //    // Fetch FD details
        //    var fd = await _context.FDMasters.FindAsync(fDWithdrawalRequest.FDMasterId);
        //    if (fd == null) return NotFound("FD not found");

        //    // Calculate penalty & net payout (example)
        //    decimal penalty = 0;
        //    decimal interestPaid = 0; // Implement logic based on FD rules
        //    decimal principalPaid = fDWithdrawalRequest.RequestAmount;

        //    if (fDWithdrawalRequest.PenaltyPercent.HasValue)
        //        penalty = (principalPaid * fDWithdrawalRequest.PenaltyPercent.Value) / 100;

        //    decimal netPayout = principalPaid + interestPaid - penalty;

        //    fDWithdrawalRequest.PrincipalPaid = principalPaid;
        //    fDWithdrawalRequest.InterestPaid = interestPaid;
        //    fDWithdrawalRequest.PenaltyAmount = penalty;
        //    fDWithdrawalRequest.NetPayout = netPayout;
        //    fDWithdrawalRequest.Status = FDWithdrawalStatus.Pending;
        //    fDWithdrawalRequest.RequestedAt = DateTime.Now;

        //    _context.Add(fDWithdrawalRequest);
        //    await _context.SaveChangesAsync();

        //    return RedirectToAction(nameof(Index));
        //}

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("FDMasterId,MemberId,RequestAmount,Reason,RequestedLeaderId,TransactionMode,ToBankAccountId,PenaltyPercent")] FDWithdrawalRequest fDWithdrawalRequest)
        {
            var fd = await _context.FDMasters
                .Include(x => x.Member)
                .FirstOrDefaultAsync(x => x.Id == fDWithdrawalRequest.FDMasterId);

            if (fd == null)
                return NotFound("FD not found");

            var defaultBank = await _context.BankAccounts
             .Where(b => b.MemberId == fDWithdrawalRequest.MemberId && b.IsActive)
              .FirstOrDefaultAsync();

            if (defaultBank == null)
            {
                ModelState.AddModelError("", "No active bank account found for this member.");
                return View(fDWithdrawalRequest);
            }

            ViewBag.FDInfo = fd;
            ViewBag.BankAccounts = defaultBank;

            if (!fDWithdrawalRequest.PenaltyPercent.HasValue)
                fDWithdrawalRequest.PenaltyPercent = fd.EarlyWithdrawalPenaltyPercent;

            decimal withdrawable;
            decimal principal;
            decimal interest;

            if (fd.Status == FDStatus.Matured)
            {
                withdrawable = fd.MaturityAmount ?? 0;
                principal = fd.PrincipalAmount;
                interest = withdrawable - principal;
            }
            else
            {
                withdrawable = fd.CurrentBalance ?? fd.PrincipalAmount;
                principal = fDWithdrawalRequest.RequestAmount;
                interest = 0;
            }

            if (fDWithdrawalRequest.RequestAmount <= 0)
                ModelState.AddModelError(nameof(fDWithdrawalRequest.RequestAmount), "Enter valid withdrawal amount.");

            if (fDWithdrawalRequest.RequestAmount > withdrawable)
                ModelState.AddModelError(nameof(fDWithdrawalRequest.RequestAmount),
                    $"Withdrawal exceeds FD balance. Available: ₹{withdrawable:N2}");

            if (!ModelState.IsValid)
                return View(fDWithdrawalRequest);

            decimal penalty = 0;
            if (fd.Status != FDStatus.Matured && fDWithdrawalRequest.PenaltyPercent > 0)
            {
                penalty = Math.Round(principal * (fDWithdrawalRequest.PenaltyPercent.Value / 100), 2);
            }

            decimal netPayout = principal + interest - penalty;

            fDWithdrawalRequest.ToBankAccountId = defaultBank.BankAccountId;
            fDWithdrawalRequest.PrincipalPaid = principal;
            fDWithdrawalRequest.InterestPaid = interest;
            fDWithdrawalRequest.PenaltyAmount = penalty;
            fDWithdrawalRequest.NetPayout = netPayout;
            fDWithdrawalRequest.Status = FDWithdrawalStatus.Pending;
            fDWithdrawalRequest.RequestedAt = DateTime.Now;

            _context.Add(fDWithdrawalRequest);
            await _context.SaveChangesAsync();

            await _notificationHelper.AddNotification(
                  "FD Withdrawal Request",
                  $"FD withdrawal request submitted by member {fd.Member?.MemberFullName}. Requested Amount: ₹{fDWithdrawalRequest.RequestAmount:N2}.",
                 NotificationType.Info
            );

            TempData["SuccessMessage"] = "FD Withdrawal request submitted successfully. Admin will review your request and contact/recall you after verification.";
            return RedirectToAction("MemberDashboard", "Members", new { fd.Member?.MemberCode });
        }






        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Review(int id)
        {
            var req = await _context.FDWithdrawalRequests
             .Include(x => x.FDMaster)
             .Include(x => x.Member)
             .ThenInclude(m => m.BankAccounts)   
             .Include(x => x.ToBankAccount)
             .AsNoTracking()
             .FirstOrDefaultAsync(x => x.Id == id);


            if (req == null)
                return NotFound();

            return View(req);
        }






        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Approve(int id, string accountId, string password)
        {
           
            var admin = await _context.AdminAccounts
                .FirstOrDefaultAsync(x => x.AccountId == accountId && x.IsActive);

            if (admin == null || !BCrypt.Net.BCrypt.Verify(password, admin.Password))
            {
                TempData["error"] = "Invalid Authorization Credentials!";
                return RedirectToAction(nameof(Details), new { id });
            }

           
            var req = await _context.FDWithdrawalRequests
                .Include(x => x.FDMaster)
                .ThenInclude(x => x.Member)
                .Include(x => x.ToBankAccount)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (req == null)
                return NotFound();

            if (req.Status != FDWithdrawalStatus.Pending)
            {
                TempData["error"] = "Only PENDING withdrawals can be approved.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var fd = req.FDMaster!;

           
            decimal available;

            if (fd.Status == FDStatus.Matured)
                available = fd.MaturityAmount ?? 0;
            else
                available = fd.CurrentBalance ?? fd.PrincipalAmount;

            if (req.RequestAmount <= 0)
            {
                TempData["error"] = "Invalid withdrawal amount.";
                return RedirectToAction(nameof(Details), new { id });
            }

            if (req.RequestAmount > available)
            {
                TempData["error"] = $"Withdrawal exceeds FD balance. Available: ₹{available:N2}";
                return RedirectToAction(nameof(Details), new { id });
            }

           
            decimal principalPaid;
            decimal interestPaid;

            if (fd.Status == FDStatus.Matured)
            {
                principalPaid = fd.PrincipalAmount;
                interestPaid = available - fd.PrincipalAmount;
            }
            else
            {
                principalPaid = req.RequestAmount;
                interestPaid = 0;
            }

            decimal penalty = 0;
            if (req.PenaltyPercent.HasValue && fd.Status != FDStatus.Matured)
            {
                penalty = Math.Round(principalPaid * (req.PenaltyPercent.Value / 100), 2);
            }

            decimal netPayout = principalPaid + interestPaid - penalty;

            // -------- UPDATE REQUEST --------
            req.PrincipalPaid = principalPaid;
            req.InterestPaid = interestPaid;
            req.PenaltyAmount = penalty;
            req.NetPayout = netPayout;
            req.ApprovedAmount = netPayout;

            req.Status = FDWithdrawalStatus.Approved;
            req.ApprovedAt = DateTime.Now;
            req.ActionBy = admin.Name;

           

            await _context.SaveChangesAsync();

            TempData["success"] = $"FD Withdrawal Approved Successfully by {admin.Name} ✔";
            return RedirectToAction(nameof(Details), new { id });
        }






        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Manager")]
        public async Task<IActionResult> Reject(int id, string remarks)
        {
            var req = await _context.FDWithdrawalRequests
                .Include(x => x.FDMaster)
                .Include(x => x.Member)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (req == null)
                return NotFound();

            if (req.Status != FDWithdrawalStatus.Pending)
                return BadRequest("Invalid workflow state");

          

            req.Status = FDWithdrawalStatus.Rejected;
            req.ActionBy = User.Identity?.Name ?? "System";
            req.UpdatedAt = DateTime.Now;

           
            req.Reason = string.IsNullOrWhiteSpace(remarks)
                ? "Rejected by authority"
                : remarks;

            await _context.SaveChangesAsync();

            TempData["error"] = "FD Withdrawal Request Rejected.";
            return RedirectToAction(nameof(Details), new { id });
        }




        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var req = await _context.FDWithdrawalRequests
                .Include(x => x.FDMaster)
                    .ThenInclude(x => x.Member)
                .Include(x => x.RequestedLeader)
                .Include(x => x.ToBankAccount)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (req == null)
                return NotFound();

            if (req.Status != FDWithdrawalStatus.Pending)
            {
                TempData["Error"] = "Only pending requests can be edited.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var fd = req.FDMaster!;

           

            decimal withdrawable = fd.Status == FDStatus.Matured
                ? fd.MaturityAmount ?? 0
                : fd.CurrentBalance ?? fd.PrincipalAmount;

            decimal principalPaid;
            decimal interestPaid;

            if (fd.Status == FDStatus.Matured)
            {
                principalPaid = fd.PrincipalAmount;
                interestPaid = withdrawable - principalPaid;
            }
            else
            {
                principalPaid = req.RequestAmount;
                interestPaid = 0;
            }

            decimal penalty = 0;
            if (req.PenaltyPercent.HasValue && fd.Status != FDStatus.Matured)
            {
                penalty = Math.Round(principalPaid * (req.PenaltyPercent.Value / 100), 2);
            }

            decimal netPayout = principalPaid + interestPaid - penalty;

           
            req.PrincipalPaid = principalPaid;
            req.InterestPaid = interestPaid;
            req.PenaltyAmount = penalty;
            req.NetPayout = netPayout;

          
            ViewBag.FDInfo = fd;
            ViewBag.WithdrawableAmount = withdrawable;

            ViewData["RequestedLeaderId"] = new SelectList(
                _context.SocietyLeaders.Where(x => x.IsActive && !x.IsDeleted),
                "Id", "LeaderName", req.RequestedLeaderId
            );

            return View(req);
        }



        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id,
     [Bind("Id,RequestAmount,Reason,RequestedLeaderId,PenaltyPercent")] FDWithdrawalRequest model)
        {
            if (id != model.Id)
                return NotFound();

            var req = await _context.FDWithdrawalRequests
                .Include(x => x.FDMaster)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (req == null)
                return NotFound();

            if (req.Status != FDWithdrawalStatus.Pending)
            {
                TempData["Error"] = "Only pending requests can be modified.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var fd = req.FDMaster!;

            decimal withdrawable = fd.Status == FDStatus.Matured
                ? fd.MaturityAmount ?? 0
                : fd.CurrentBalance ?? fd.PrincipalAmount;

            if (model.RequestAmount <= 0)
                ModelState.AddModelError(nameof(model.RequestAmount), "Invalid withdrawal amount.");

            if (model.RequestAmount > withdrawable)
                ModelState.AddModelError(nameof(model.RequestAmount),
                    $"Max withdrawable amount is ₹{withdrawable:N2}");

            if (!ModelState.IsValid)
                return View(req);

            decimal principalPaid;
            decimal interestPaid;

            if (fd.Status == FDStatus.Matured)
            {
                principalPaid = fd.PrincipalAmount;
                interestPaid = withdrawable - principalPaid;
            }
            else
            {
                principalPaid = model.RequestAmount;
                interestPaid = 0;
            }

            decimal penalty = 0;
            if (model.PenaltyPercent.HasValue && fd.Status != FDStatus.Matured)
            {
                penalty = Math.Round(principalPaid * (model.PenaltyPercent.Value / 100), 2);
            }

            decimal netPayout = principalPaid + interestPaid - penalty;

            // Save updated values
            req.RequestAmount = model.RequestAmount;
            req.Reason = model.Reason;
            req.RequestedLeaderId = model.RequestedLeaderId;
            req.PenaltyPercent = model.PenaltyPercent;
            req.PrincipalPaid = principalPaid;
            req.InterestPaid = interestPaid;
            req.PenaltyAmount = penalty;
            req.NetPayout = netPayout;
            req.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Withdrawal request updated successfully.";
            return RedirectToAction(nameof(Details), new { id });
        }


    
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var fDWithdrawalRequest = await _context.FDWithdrawalRequests
                .Include(f => f.FDMaster)
                .Include(f => f.Member)
                .Include(f => f.RequestedLeader)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (fDWithdrawalRequest == null)
            {
                return NotFound();
            }

            return View(fDWithdrawalRequest);
        }

        
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var fDWithdrawalRequest = await _context.FDWithdrawalRequests.FindAsync(id);
            if (fDWithdrawalRequest != null)
            {
                _context.FDWithdrawalRequests.Remove(fDWithdrawalRequest);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool FDWithdrawalRequestExists(int id)
        {
            return _context.FDWithdrawalRequests.Any(e => e.Id == id);
        }
    }
}
