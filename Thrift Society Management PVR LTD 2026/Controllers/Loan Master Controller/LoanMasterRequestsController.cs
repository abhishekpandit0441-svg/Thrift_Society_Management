using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Thrift_Society_Management_PVR_LTD_2026.Data;
using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Loan_Model;

namespace Thrift_Society_Management_PVR_LTD_2026.Controllers
{
    [Authorize(AuthenticationSchemes = "MyCookieAuth")]
    public class LoanMasterRequestsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public LoanMasterRequestsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string search, string status, int page = 1, int pageSize = 10)
        {
            var query = _context.LoanRequestView.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(x =>
                    x.MemberFullName.Contains(search) ||
                    x.MemberCode.Contains(search) ||
                    x.AadharNumber.Contains(search));
            }

            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(x => x.Status == status);

            int totalRecords = await query.CountAsync();

            var data = await query
                .OrderByDescending(x => x.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalRecords / (double)pageSize);
            ViewBag.Search = search;
            ViewBag.Status = status;

            return View(data);  
        }


        //public async Task<IActionResult> Index(string search, string status, int page = 1, int pageSize = 10)
        //{
        //    var query = _context.LoanMasterRequest
        //        .Include(l => l.Member)
        //        .Include(l => l.SocietyLeader)
        //        .AsQueryable();


        //    if (!string.IsNullOrWhiteSpace(search))
        //    {
        //        query = query.Where(x =>
        //            x.Member.MemberFullName.Contains(search) ||
        //            x.Member.MemberCode.Contains(search) ||
        //            x.Member.AadharNumber.Contains(search));
        //    }


        //    if (!string.IsNullOrWhiteSpace(status))
        //    {
        //        query = query.Where(x => x.Status == status);
        //    }

        //    int totalRecords = await query.CountAsync();

        //    var data = await query
        //        .OrderByDescending(x => x.Id)
        //        .Skip((page - 1) * pageSize)
        //        .Take(pageSize)
        //        .ToListAsync();

        //    ViewBag.CurrentPage = page;
        //    ViewBag.TotalPages = (int)Math.Ceiling(totalRecords / (double)pageSize);
        //    ViewBag.Search = search;
        //    ViewBag.Status = status;

        //    return View(data);
        //}


        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var loanMasterRequest = await _context.LoanMasterRequest
                .Include(l => l.Member)
                .Include(l => l.SocietyLeader)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (loanMasterRequest == null)
            {
                return NotFound();
            }

            return View(loanMasterRequest);
        }





        //[HttpGet]
        //public async Task<IActionResult> Create(int? memberId)
        //{
        //    if (memberId == null)
        //        return BadRequest("MemberId is required");

        //    var member = await _context.Members
        //        .Include(x => x.BankAccounts)
        //        .FirstOrDefaultAsync(m => m.Id == memberId);

        //    if (member == null)
        //        return NotFound("Invalid Member");

        //    ViewData["MemberId"] = new SelectList(
        //        _context.Members.Where(x => x.Id == memberId),
        //        "Id", "MemberFullName", memberId
        //    );

        //    ViewData["RequestedLeaderId"] = new SelectList(
        //        _context.SocietyLeaders.Where(l => l.IsActive && !l.IsDeleted),
        //        "Id", "LeaderName"
        //    );

        //    ViewBag.MemberInfo = member;

        //    var model = new LoanMasterRequest
        //    {
        //        MemberId = member.Id,
        //        RequestedAt = DateTime.Now
        //    };

        //    var activeLoan = await _context.LoanMasters
        //        .FirstOrDefaultAsync(l => l.MemberId == member.Id && l.IsActive && !l.IsClosed);

        //    if (activeLoan != null)
        //    {
        //        ViewBag.ActiveLoan = activeLoan;
        //        ViewBag.ShowActiveLoanPopup = true;

        //        ModelState.AddModelError("",
        //            $"Member already has an active loan (Loan ID: {activeLoan.Id}).");

        //        return View(model);
        //    }

        //    return View(model);
        //}




        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> Create(LoanMasterRequest loanMasterRequest)
        //{
        //    if (loanMasterRequest.LoanAmount <= 0)
        //        ModelState.AddModelError("LoanAmount", "Loan amount is required");

        //    if (loanMasterRequest.InterestRate <= 0)
        //        ModelState.AddModelError("InterestRate", "Interest rate is required");

        //    if (loanMasterRequest.DurationMonths <= 0)
        //        ModelState.AddModelError("DurationMonths", "Duration months is required");

        //    if (loanMasterRequest.RequestedLeaderId == null || loanMasterRequest.RequestedLeaderId == 0)
        //        ModelState.AddModelError("RequestedLeaderId", "Please select a leader");


        //    if (!ModelState.IsValid)
        //    {
        //        var member = await _context.Members
        //            .Include(x => x.BankAccounts)
        //            .FirstOrDefaultAsync(m => m.Id == loanMasterRequest.MemberId);

        //        ViewBag.MemberInfo = member;

        //        ViewData["MemberId"] = new SelectList(
        //            _context.Members, "Id", "MemberFullName",
        //            loanMasterRequest.MemberId);

        //        ViewData["RequestedLeaderId"] = new SelectList(
        //            _context.SocietyLeaders.Where(l => l.IsActive && !l.IsDeleted),
        //            "Id", "LeaderName",
        //            loanMasterRequest.RequestedLeaderId
        //        );

        //        return View(loanMasterRequest);
        //    }


        //    var activeLoan = await _context.LoanMasters
        //        .FirstOrDefaultAsync(l => l.MemberId == loanMasterRequest.MemberId && l.IsActive && !l.IsClosed);

        //    if (activeLoan != null)
        //    {
        //        ModelState.AddModelError("",
        //            $"Active loan already exists (Loan ID: {activeLoan.Id})");

        //        return RedirectToAction("Create", new { memberId = loanMasterRequest.MemberId });
        //    }


        //    var bankAmount = await _context.BankAccounts
        //        .Where(b => b.MemberId == loanMasterRequest.MemberId && b.IsActive)
        //        .SumAsync(b => (decimal?)b.PayLoanAmount) ?? 0;

        //    if (loanMasterRequest.LoanAmount > bankAmount)
        //    {
        //        ModelState.AddModelError("LoanAmount", "Loan amount cannot exceed bank balance.");

        //        var member = await _context.Members
        //            .Include(x => x.BankAccounts)
        //            .FirstOrDefaultAsync(m => m.Id == loanMasterRequest.MemberId);

        //        ViewBag.MemberInfo = member;

        //        ViewData["MemberId"] = new SelectList(
        //            _context.Members, "Id", "MemberFullName",
        //            loanMasterRequest.MemberId);

        //        ViewData["RequestedLeaderId"] = new SelectList(
        //            _context.SocietyLeaders.Where(l => l.IsActive && !l.IsDeleted),
        //            "Id", "LeaderName",
        //            loanMasterRequest.RequestedLeaderId
        //        );

        //        return View(loanMasterRequest);
        //    }

        //    loanMasterRequest.Status = "Pending";
        //    loanMasterRequest.RequestedAt = DateTime.Now;
        //    loanMasterRequest.ActionBy = User.Identity?.Name ?? "System";

        //    _context.Add(loanMasterRequest);
        //    await _context.SaveChangesAsync();

        //    TempData["Success"] = "Loan request sent successfully. Society approval pending.";
        //    //return RedirectToAction("RequestSubmitted");
        //    var memberCode = await _context.Members
        //       .Where(m => m.Id == loanMasterRequest.MemberId)
        //          .Select(m => m.MemberCode)
        //          .FirstOrDefaultAsync();


        //    return RedirectToAction("RequestSubmitted",
        //            new { memberCode = memberCode });
        //}





        [HttpGet]
        public async Task<IActionResult> Create(int? memberId)
        {
            if (memberId == null)
                return BadRequest("MemberId is required");

            var member = await _context.Members
                .Include(x => x.BankAccounts)
                .FirstOrDefaultAsync(m => m.Id == memberId);

            if (member == null)
                return NotFound("Invalid Member");

            string memberCode = member.MemberCode;

          
            var pendingCheck = new SqlParameter("@ResultCode", SqlDbType.Int)
            { Direction = ParameterDirection.Output };
            var pendingMsg = new SqlParameter("@ResultMessage", SqlDbType.NVarChar, 500)
            { Direction = ParameterDirection.Output };
            var dummyNewId = new SqlParameter("@NewId", SqlDbType.Int)
            { Direction = ParameterDirection.Output };

         
            var existingRequest = await _context.LoanMasterRequest
                .FirstOrDefaultAsync(x => x.MemberId == member.Id && x.Status == "Pending");

            if (existingRequest != null)
            {
                TempData["Error"] = $"Loan request already pending (Request ID: {existingRequest.Id})";
                return RedirectToAction("MemberDashboard", "Members", new { memberCode });
            }

            // Active Loan Check
            var activeLoan = await _context.LoanMasters
                .FirstOrDefaultAsync(l => l.MemberId == member.Id && l.IsActive && !l.IsClosed);

            if (activeLoan != null)
            {
                TempData["Error"] = $"Member already has an active loan (Loan ID: {activeLoan.Id})";
                return RedirectToAction("MemberDashboard", "Members", new { memberCode });
            }

            ViewData["MemberId"] = new SelectList(
                _context.Members.Where(x => x.Id == memberId),
                "Id", "MemberFullName", memberId);

            ViewData["RequestedLeaderId"] = new SelectList(
                _context.SocietyLeaders.Where(l => l.IsActive && !l.IsDeleted),
                "Id", "LeaderName");

            ViewBag.MemberInfo = member;

            var model = new LoanMasterRequest
            {
                MemberId = member.Id,
                RequestedAt = DateTime.Now
            };

            return View(model);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(LoanMasterRequest loanMasterRequest)
        {
            // Basic Validation
            if (loanMasterRequest.LoanAmount <= 0)
                ModelState.AddModelError("LoanAmount", "Loan amount is required");

            if (loanMasterRequest.InterestRate <= 0)
                ModelState.AddModelError("InterestRate", "Interest rate is required");

            if (loanMasterRequest.DurationMonths <= 0)
                ModelState.AddModelError("DurationMonths", "Duration months is required");

            if (loanMasterRequest.RequestedLeaderId == 0)
                ModelState.AddModelError("RequestedLeaderId", "Please select a leader");

            // Member fetch
            var member = await _context.Members
                .Include(x => x.BankAccounts)
                .FirstOrDefaultAsync(m => m.Id == loanMasterRequest.MemberId);

            if (member == null)
                return NotFound();

            string memberCode = member.MemberCode;

            if (!ModelState.IsValid)
            {
                ViewBag.MemberInfo = member;

                ViewData["MemberId"] = new SelectList(
                    _context.Members, "Id", "MemberFullName",
                    loanMasterRequest.MemberId);

                ViewData["RequestedLeaderId"] = new SelectList(
                    _context.SocietyLeaders.Where(l => l.IsActive && !l.IsDeleted),
                    "Id", "LeaderName",
                    loanMasterRequest.RequestedLeaderId);

                return View(loanMasterRequest);
            }

           
            var newIdParam = new SqlParameter("@NewId", SqlDbType.Int)
            { Direction = ParameterDirection.Output };

            var codeParam = new SqlParameter("@ResultCode", SqlDbType.Int)
            { Direction = ParameterDirection.Output };

            var msgParam = new SqlParameter("@ResultMessage", SqlDbType.NVarChar, 500)
            { Direction = ParameterDirection.Output };

            await _context.Database.ExecuteSqlRawAsync(
                "EXEC sp_CreateLoanMasterRequest " +
                "@MemberId, @LoanAmount, @InterestRate, @DurationMonths, " +
                "@Reason, @RequestedLeaderId, @ActionBy, " +
                "@NewId OUTPUT, @ResultCode OUTPUT, @ResultMessage OUTPUT",

                new SqlParameter("@MemberId", loanMasterRequest.MemberId),
                new SqlParameter("@LoanAmount", loanMasterRequest.LoanAmount),
                new SqlParameter("@InterestRate", loanMasterRequest.InterestRate),
                new SqlParameter("@DurationMonths", loanMasterRequest.DurationMonths),
                new SqlParameter("@Reason", (object?)loanMasterRequest.Reason ?? DBNull.Value),
                new SqlParameter("@RequestedLeaderId", loanMasterRequest.RequestedLeaderId),
                new SqlParameter("@ActionBy", User.Identity?.Name ?? "System"),
                newIdParam, codeParam, msgParam
            );

            int resultCode = (int)codeParam.Value;

          
            if (resultCode != 0)
            {
               
                string errorMsg = msgParam.Value?.ToString() ?? "Everithing was worng.";

           
                if (resultCode == 3)
                {
                    ModelState.AddModelError("LoanAmount", errorMsg);

                    ViewBag.MemberInfo = member;

                    ViewData["MemberId"] = new SelectList(
                        _context.Members, "Id", "MemberFullName",
                        loanMasterRequest.MemberId);

                    ViewData["RequestedLeaderId"] = new SelectList(
                        _context.SocietyLeaders.Where(l => l.IsActive && !l.IsDeleted),
                        "Id", "LeaderName",
                        loanMasterRequest.RequestedLeaderId);

                    return View(loanMasterRequest);
                }

             
                TempData["Error"] = errorMsg;
                return RedirectToAction("MemberDashboard", "Members", new { memberCode });
            }

           
            TempData["Success"] = "Loan request successfully submit ho gaya. Society approval pending.";
            return RedirectToAction("RequestSubmitted", new { memberCode });
        }


        public IActionResult RequestSubmitted(string memberCode)
        {
            ViewBag.MemberCode = memberCode;
            return View();
        }


        [HttpGet]
        public async Task<IActionResult> GetMemberInfo(int id)
        {
           
            var member = await _context.Members
                .Where(m => m.Id == id)
                .Select(m => new {
                    name = m.MemberFullName,
                    code = m.MemberCode,
                    contact = m.MobileNumber,
                    activeLoans = _context.LoanMasters
                                             .Count(l => l.MemberId == m.Id && l.IsActive),
                    activeEmergencyLoans = _context.EmergencyLoans
                                             .Count(e => e.MemberId == m.Id && e.IsActive)
                })
                .FirstOrDefaultAsync();

            if (member == null) return NotFound();
            return Json(member);
        }


        //[HttpGet]
        //public async Task<IActionResult> GetMemberBankAmountByCode(string memberCode)
        //{
        //    // SP : sp_GetMemberBankAmountByCode
        //    var totalAmountParam = new SqlParameter("@TotalAmount", SqlDbType.Decimal)
        //    {
        //        Direction = ParameterDirection.Output,
        //        Precision = 18,
        //        Scale = 2
        //    };

        //    await _context.Database.ExecuteSqlRawAsync(
        //        "EXEC sp_GetMemberBankAmountByCode @MemberCode, @TotalAmount OUTPUT",
        //        new SqlParameter("@MemberCode", memberCode ?? (object)DBNull.Value),
        //        totalAmountParam
        //    );

        //    decimal? totalAmount = totalAmountParam.Value == DBNull.Value
        //        ? null
        //        : (decimal?)totalAmountParam.Value;

        //    return Json(new { totalAmount });
        //}

        [HttpGet]
        public IActionResult GetMemberBankAmountByCode(string memberCode)
        {
            var memberId = _context.Members
                .Where(m => m.MemberCode == memberCode)
                .Select(m => m.Id)
                .FirstOrDefault();

            if (memberId == 0)
                return Json(new { totalAmount = (decimal?)null });

            var totalAmount = _context.BankAccounts
                .Where(b => b.MemberId == memberId && b.IsActive)
                .Sum(b => (decimal?)b.PayLoanAmount);

            return Json(new { totalAmount });
        }


        [HttpGet]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

           
            var loanMasterRequest = await _context.LoanMasterRequest
                .Include(x => x.Member)
                    .ThenInclude(m => m.BankAccounts)
                .Include(x => x.Member)
                    .ThenInclude(m => m.LoanMasters)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (loanMasterRequest == null)
                return NotFound();

            if (loanMasterRequest.Status == "Disbursed")
            {
                TempData["Error"] = "Loan already created. You cannot edit this request.";
                return RedirectToAction(nameof(Index));
            }

            ViewBag.MemberInfo = loanMasterRequest.Member;

            ViewData["MemberId"] = new SelectList(
                _context.Members, "Id", "MemberFullName",
                loanMasterRequest.MemberId);

            ViewData["RequestedLeaderId"] = new SelectList(
                _context.SocietyLeaders.Where(x => x.IsActive),
                "Id", "LeaderName",
                loanMasterRequest.RequestedLeaderId);

            return View(loanMasterRequest);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id,
            [Bind("Id,MemberId,LoanAmount,InterestRate,DurationMonths,Reason,RequestedLeaderId,Status,RequestedAt,ActionAt,ActionBy")]
              LoanMasterRequest loanMasterRequest)
        {
            if (id != loanMasterRequest.Id)
                return NotFound();

            // Basic validations
            if (loanMasterRequest.LoanAmount <= 0)
                ModelState.AddModelError("LoanAmount", "Loan amount is required");

            if (loanMasterRequest.InterestRate <= 0)
                ModelState.AddModelError("InterestRate", "Interest rate is required");

            if (loanMasterRequest.DurationMonths <= 0)
                ModelState.AddModelError("DurationMonths", "Duration months is required");

            if (loanMasterRequest.RequestedLeaderId == 0)
                ModelState.AddModelError("RequestedLeaderId", "Please select a leader");

            var member = await _context.Members
                .FirstOrDefaultAsync(x => x.Id == loanMasterRequest.MemberId);

            if (member == null)
            {
                ModelState.AddModelError("MemberId", "Invalid member selected.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.MemberInfo = member;

                ViewData["MemberId"] = new SelectList(
                    _context.Members, "Id", "MemberFullName",
                    loanMasterRequest.MemberId);

                ViewData["RequestedLeaderId"] = new SelectList(
                    _context.SocietyLeaders.Where(x => x.IsActive),
                    "Id", "LeaderName",
                    loanMasterRequest.RequestedLeaderId);

                return View(loanMasterRequest);
            }

          
            var codeParam = new SqlParameter("@ResultCode", SqlDbType.Int)
            { Direction = ParameterDirection.Output };

            var msgParam = new SqlParameter("@ResultMessage", SqlDbType.NVarChar, 500)
            { Direction = ParameterDirection.Output };

            await _context.Database.ExecuteSqlRawAsync(
                "EXEC sp_UpdateLoanMasterRequest " +
                "@Id, @LoanAmount, @InterestRate, @DurationMonths, " +
                "@Reason, @RequestedLeaderId, @Status, @ActionBy, " +
                "@ResultCode OUTPUT, @ResultMessage OUTPUT",

                new SqlParameter("@Id", loanMasterRequest.Id),
                new SqlParameter("@LoanAmount", loanMasterRequest.LoanAmount),
                new SqlParameter("@InterestRate", loanMasterRequest.InterestRate),
                new SqlParameter("@DurationMonths", loanMasterRequest.DurationMonths),
                new SqlParameter("@Reason", (object?)loanMasterRequest.Reason ?? DBNull.Value),
                new SqlParameter("@RequestedLeaderId", loanMasterRequest.RequestedLeaderId),
                new SqlParameter("@Status", loanMasterRequest.Status ?? "Pending"),
                new SqlParameter("@ActionBy", User.Identity?.Name ?? "System"),
                codeParam, msgParam
            );

            int resultCode = (int)codeParam.Value;

            if (resultCode != 0)
            {
                TempData["Error"] = msgParam.Value?.ToString() ?? "Update nahi ho saka.";
                return RedirectToAction(nameof(Index));
            }

           
            TempData["Success"] = "Loan request update ho gaya. Society approval required hai.";
            return RedirectToAction("RequestSubmitted", new { memberCode = member.MemberCode });
        }


        [HttpGet]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var loanMasterRequest = await _context.LoanMasterRequest
                .Include(l => l.Member)
                .Include(l => l.SocietyLeader)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (loanMasterRequest == null)
                return NotFound();

            if (loanMasterRequest.Status == "Disbursed")
            {
                TempData["Error"] = "Loan already disbursed. Delete not allowed.";
                return RedirectToAction(nameof(Index));
            }

            return View(loanMasterRequest);
        }


        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            
            var codeParam = new SqlParameter("@ResultCode", SqlDbType.Int)
            { Direction = ParameterDirection.Output };

            var msgParam = new SqlParameter("@ResultMessage", SqlDbType.NVarChar, 500)
            { Direction = ParameterDirection.Output };

            await _context.Database.ExecuteSqlRawAsync(
                "EXEC sp_DeleteLoanMasterRequest @Id, @ResultCode OUTPUT, @ResultMessage OUTPUT",
                new SqlParameter("@Id", id),
                codeParam, msgParam
            );

            int resultCode = (int)codeParam.Value;

            if (resultCode != 0)
            {
                TempData["Error"] = msgParam.Value?.ToString() ?? "Delete nahi ho saka.";
                return RedirectToAction(nameof(Index));
            }

            TempData["Success"] = "Loan request delete ho gaya.";
            return RedirectToAction(nameof(Index));
        }


        public IActionResult FlexibleLoan(int memberId)
        {
            var member = _context.Members.FirstOrDefault(m => m.Id == memberId);

            if (member == null)
            {
                ViewBag.ErrorMessage = "This member is not available right now.";
                return View("MemberNotAvailable");
            }

            var loanData = _context.LoanMasters
                .Where(l => l.MemberId == memberId)
                .ToList();

            ViewBag.MemberCode = member.MemberCode;
            return View(loanData);
        }


        private bool LoanMasterRequestExists(int id)
        {
            return _context.LoanMasterRequest.Any(e => e.Id == id);
        }















        //[HttpGet]
        //public async Task<IActionResult> Create(int? memberId)
        //{
        //    if (memberId == null)
        //        return BadRequest("MemberId is required");

        //    var member = await _context.Members
        //        .Include(x => x.BankAccounts)
        //        .FirstOrDefaultAsync(m => m.Id == memberId);

        //    if (member == null)
        //        return NotFound("Invalid Member");

        //    string memberCode = member.MemberCode;

        //    // Pending Request Check
        //    var existingRequest = await _context.LoanMasterRequest
        //        .FirstOrDefaultAsync(x => x.MemberId == member.Id && x.Status == "Pending");

        //    if (existingRequest != null)
        //    {
        //        TempData["Error"] = $"Loan request already pending (Request ID: {existingRequest.Id})";

        //        return RedirectToAction("MemberDashboard", "Members", new { memberCode = memberCode });
        //    }

        //    // Active Loan Check
        //    var activeLoan = await _context.LoanMasters
        //        .FirstOrDefaultAsync(l => l.MemberId == member.Id && l.IsActive && !l.IsClosed);

        //    if (activeLoan != null)
        //    {
        //        TempData["Error"] = $"Member already has an active loan (Loan ID: {activeLoan.Id})";

        //        return RedirectToAction("MemberDashboard", "Members", new { memberCode = memberCode });
        //    }

        //    ViewData["MemberId"] = new SelectList(
        //        _context.Members.Where(x => x.Id == memberId),
        //        "Id",
        //        "MemberFullName",
        //        memberId
        //    );

        //    ViewData["RequestedLeaderId"] = new SelectList(
        //        _context.SocietyLeaders.Where(l => l.IsActive && !l.IsDeleted),
        //        "Id",
        //        "LeaderName"
        //    );

        //    ViewBag.MemberInfo = member;

        //    var model = new LoanMasterRequest
        //    {
        //        MemberId = member.Id,
        //        RequestedAt = DateTime.Now
        //    };

        //    return View(model);
        //}




        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> Create(LoanMasterRequest loanMasterRequest)
        //{
        //    if (loanMasterRequest.LoanAmount <= 0)
        //        ModelState.AddModelError("LoanAmount", "Loan amount is required");

        //    if (loanMasterRequest.InterestRate <= 0)
        //        ModelState.AddModelError("InterestRate", "Interest rate is required");

        //    if (loanMasterRequest.DurationMonths <= 0)
        //        ModelState.AddModelError("DurationMonths", "Duration months is required");

        //    if (loanMasterRequest.RequestedLeaderId == null || loanMasterRequest.RequestedLeaderId == 0)
        //        ModelState.AddModelError("RequestedLeaderId", "Please select a leader");

        //    var member = await _context.Members
        //        .Include(x => x.BankAccounts)
        //        .FirstOrDefaultAsync(m => m.Id == loanMasterRequest.MemberId);

        //    if (member == null)
        //        return NotFound();

        //    string memberCode = member.MemberCode;

        //    // Active Loan Check
        //    var activeLoan = await _context.LoanMasters
        //        .FirstOrDefaultAsync(l =>
        //            l.MemberId == loanMasterRequest.MemberId &&
        //            l.IsActive &&
        //            !l.IsClosed);

        //    if (activeLoan != null)
        //    {
        //        TempData["Error"] = $"Member already has active loan (Loan ID: {activeLoan.Id})";

        //        return RedirectToAction("MemberDashboard", "Members", new { memberCode = memberCode });
        //    }

        //    // Pending Request Check
        //    var existingRequest = await _context.LoanMasterRequest
        //        .FirstOrDefaultAsync(x =>
        //            x.MemberId == loanMasterRequest.MemberId &&
        //            x.Status == "Pending");

        //    if (existingRequest != null)
        //    {
        //        TempData["Error"] = $"Loan request already pending (Request ID: {existingRequest.Id})";

        //        return RedirectToAction("MemberDashboard", "Members", new { memberCode = memberCode });
        //    }

        //    // Bank Balance Check
        //    var bankAmount = await _context.BankAccounts
        //        .Where(b => b.MemberId == loanMasterRequest.MemberId && b.IsActive)
        //        .SumAsync(b => (decimal?)b.PayLoanAmount) ?? 0;

        //    if (loanMasterRequest.LoanAmount > bankAmount)
        //    {
        //        ModelState.AddModelError("LoanAmount", "Loan amount cannot exceed bank balance.");
        //    }

        //    if (!ModelState.IsValid)
        //    {
        //        ViewBag.MemberInfo = member;

        //        ViewData["MemberId"] = new SelectList(
        //            _context.Members,
        //            "Id",
        //            "MemberFullName",
        //            loanMasterRequest.MemberId);

        //        ViewData["RequestedLeaderId"] = new SelectList(
        //            _context.SocietyLeaders.Where(l => l.IsActive && !l.IsDeleted),
        //            "Id",
        //            "LeaderName",
        //            loanMasterRequest.RequestedLeaderId);

        //        return View(loanMasterRequest);
        //    }

        //    // Save Loan Request
        //    loanMasterRequest.Status = "Pending";
        //    loanMasterRequest.RequestedAt = DateTime.Now;
        //    loanMasterRequest.ActionBy = User.Identity?.Name ?? "System";

        //    _context.Add(loanMasterRequest);
        //    await _context.SaveChangesAsync();

        //    var notification = new SystemNotification
        //    {
        //        Title = "New Loan Request",
        //        Message = $"{member.MemberFullName} requested a loan of ₹{loanMasterRequest.LoanAmount:N2} for {loanMasterRequest.DurationMonths} months.",
        //        CreatedAt = DateTime.Now,
        //        IsRead = false
        //    };

        //    _context.SystemNotifications.Add(notification);
        //    await _context.SaveChangesAsync();



        //    TempData["Success"] = "Loan request sent successfully. Society approval pending.";

        //    return RedirectToAction("RequestSubmitted", new { memberCode = memberCode });
        //}




        //public IActionResult RequestSubmitted(string memberCode)
        //{
        //    ViewBag.MemberCode = memberCode;
        //    return View();
        //}


        //[HttpGet]
        //public async Task<IActionResult> GetMemberInfo(int id)
        //{
        //    var member = await _context.Members
        //        .Where(m => m.Id == id)
        //        .Select(m => new {
        //            name = m.MemberFullName,
        //            code = m.MemberCode,
        //            contact = m.MobileNumber,
        //            activeLoans = _context.LoanMasters.Count(l => l.MemberId == m.Id && l.IsActive),
        //            activeEmergencyLoans = _context.EmergencyLoans.Count(e => e.MemberId == m.Id && e.IsActive)
        //        })
        //        .FirstOrDefaultAsync();

        //    if (member == null) return NotFound();
        //    return Json(member);
        //}



        //[HttpGet]
        //public IActionResult GetMemberBankAmountByCode(string memberCode)
        //{
        //    var memberId = _context.Members
        //        .Where(m => m.MemberCode == memberCode)
        //        .Select(m => m.Id)
        //        .FirstOrDefault();

        //    if (memberId == 0)
        //        return Json(new { totalAmount = (decimal?)null });

        //    var totalAmount = _context.BankAccounts
        //        .Where(b => b.MemberId == memberId && b.IsActive)
        //        .Sum(b => (decimal?)b.PayLoanAmount);

        //    return Json(new { totalAmount });
        //}

        //[HttpGet]
        //public async Task<IActionResult> Edit(int? id)
        //{
        //    if (id == null)
        //        return NotFound();

        //    var loanMasterRequest = await _context.LoanMasterRequest
        //        .Include(x => x.Member)
        //            .ThenInclude(m => m.BankAccounts)
        //        .Include(x => x.Member)
        //            .ThenInclude(m => m.LoanMasters)
        //        .FirstOrDefaultAsync(x => x.Id == id);

        //    if (loanMasterRequest == null)
        //        return NotFound();

        //    if (loanMasterRequest.Status == "Disbursed")
        //    {
        //        TempData["Error"] = "Loan already created. You cannot edit this request.";
        //        return RedirectToAction(nameof(Index));
        //    }

        //    ViewBag.MemberInfo = loanMasterRequest.Member;

        //    ViewData["MemberId"] = new SelectList(
        //        _context.Members, "Id", "MemberFullName", loanMasterRequest.MemberId);

        //    ViewData["RequestedLeaderId"] = new SelectList(
        //        _context.SocietyLeaders.Where(x => x.IsActive),
        //        "Id", "LeaderName", loanMasterRequest.RequestedLeaderId);

        //    return View(loanMasterRequest);
        //}


        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> Edit(int id, [Bind("Id,MemberId,LoanAmount,InterestRate,DurationMonths,Reason,RequestedLeaderId,Status,RequestedAt,ActionAt,ActionBy")] LoanMasterRequest loanMasterRequest)
        //{
        //    if (id != loanMasterRequest.Id)
        //        return NotFound();

        //    if (loanMasterRequest.Status == "Disbursed")
        //    {
        //        TempData["Error"] = "Loan already created. Update not allowed.";
        //        return RedirectToAction(nameof(Index));
        //    }


        //    var member = await _context.Members
        //        .FirstOrDefaultAsync(x => x.Id == loanMasterRequest.MemberId);

        //    if (member == null)
        //    {
        //        ModelState.AddModelError("MemberId", "Invalid member selected.");
        //    }

        //    if (ModelState.IsValid)
        //    {
        //        try
        //        {
        //            _context.Update(loanMasterRequest);
        //            await _context.SaveChangesAsync();


        //            var updateNotification = new SystemNotification
        //            {
        //                Title = "Loan Request Updated",
        //                Message = $"{member.MemberFullName} updated loan request of ₹{loanMasterRequest.LoanAmount:N2}. Status: {loanMasterRequest.Status}.",
        //                CreatedAt = DateTime.Now,
        //                IsRead = false
        //            };

        //            _context.SystemNotifications.Add(updateNotification);
        //            await _context.SaveChangesAsync();
        //        }
        //        catch (DbUpdateConcurrencyException)
        //        {
        //            if (!LoanMasterRequestExists(loanMasterRequest.Id))
        //                return NotFound();
        //            else
        //                throw;
        //        }

        //        TempData["Success"] = "Loan request sent successfully. Society approval is required to proceed.";
        //        return RedirectToAction("RequestSubmitted");
        //    }

        //    ViewData["MemberId"] = new SelectList(_context.Members, "Id", "MemberFullName", loanMasterRequest.MemberId);
        //    ViewData["RequestedLeaderId"] = new SelectList(_context.SocietyLeaders, "Id", "LeaderName", loanMasterRequest.RequestedLeaderId);

        //    return View(loanMasterRequest);
        //}


        //public async Task<IActionResult> Delete(int? id)
        //{
        //    if (id == null)
        //        return NotFound();

        //    var loanMasterRequest = await _context.LoanMasterRequest
        //        .Include(l => l.Member)
        //        .Include(l => l.SocietyLeader)
        //        .FirstOrDefaultAsync(m => m.Id == id);

        //    if (loanMasterRequest == null)
        //        return NotFound();

        //    if (loanMasterRequest.Status == "Disbursed")
        //    {
        //        TempData["Error"] = "Loan already disbursed. Delete not allowed.";
        //        return RedirectToAction(nameof(Index));
        //    }

        //    return View(loanMasterRequest);
        //}



        //[HttpPost, ActionName("Delete")]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> DeleteConfirmed(int id)
        //{
        //    var loanMasterRequest = await _context.LoanMasterRequest
        //        .Include(x => x.Member)
        //        .FirstOrDefaultAsync(x => x.Id == id);

        //    if (loanMasterRequest == null)
        //    {
        //        TempData["Error"] = "Loan not found.";
        //        return RedirectToAction(nameof(Index));
        //    }

        //    if (loanMasterRequest.Status == "Disbursed")
        //    {
        //        TempData["Error"] = "Loan already disbursed. Delete not allowed.";
        //        return RedirectToAction(nameof(Index));
        //    }

        //    var memberName = loanMasterRequest.Member?.MemberFullName;
        //    var memberCode = loanMasterRequest.Member?.MemberCode;
        //    var loanAmount = loanMasterRequest.LoanAmount;

        //    _context.LoanMasterRequest.Remove(loanMasterRequest);
        //    await _context.SaveChangesAsync();


        //    var notification = new SystemNotification
        //    {
        //        Title = "Loan Request Deleted",
        //        Message = $"{memberName} ({memberCode}) loan request of ₹{loanAmount:N2} was deleted.",
        //        CreatedAt = DateTime.Now,
        //        IsRead = false
        //    };

        //    _context.SystemNotifications.Add(notification);
        //    await _context.SaveChangesAsync();

        //    TempData["Success"] = "Loan request deleted successfully.";

        //    return RedirectToAction(nameof(Index));
        //}






        //public IActionResult FlexibleLoan(int memberId)
        //{
        //    var member = _context.Members.FirstOrDefault(m => m.Id == memberId);

        //    if (member == null)
        //    {

        //        ViewBag.ErrorMessage = "This member is not available right now.";
        //        return View("MemberNotAvailable");
        //    }


        //    var loanData = _context.LoanMasters
        //                    .Where(l => l.MemberId == memberId)
        //                    .ToList();

        //    ViewBag.MemberCode = member.MemberCode;
        //    return View(loanData);
        //}





        //private bool LoanMasterRequestExists(int id)
        //{
        //    return _context.LoanMasterRequest.Any(e => e.Id == id);
        //}
    }
}
