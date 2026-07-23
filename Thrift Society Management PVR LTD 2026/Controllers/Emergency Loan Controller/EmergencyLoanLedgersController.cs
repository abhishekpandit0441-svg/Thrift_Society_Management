using Thrift_Society_Management_PVR_LTD_2026.Data;
using Thrift_Society_Management_PVR_LTD_2026.Models.Emergency_Loan;
using Thrift_Society_Management_PVR_LTD_2026.Models.Members_Model;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualBasic;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Thrift_Society_Management_PVR_LTD_2026.Controllers
{
    [Authorize(AuthenticationSchemes = "MyCookieAuth")]
    public class EmergencyLoanLedgersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public EmergencyLoanLedgersController(ApplicationDbContext context)
        {
            _context = context;
        }






        //public async Task<IActionResult> Create(int? memberId, int? loanId)
        //{
        //    if (memberId.HasValue)
        //    {
        //        var member = await _context.Members
        //            .AsNoTracking()
        //            .FirstOrDefaultAsync(m => m.Id == memberId.Value);

        //        if (member == null)
        //        {
        //            TempData["ErrorMessage"] = "Member not found.";
        //            return RedirectToAction("GetAllMember", "Members");
        //        }

        //        ViewBag.Member = member;


        //        var loans = await _context.EmergencyLoans
        //            .AsNoTracking()
        //            .Where(l => l.MemberId == memberId.Value && !l.IsClosed && l.IsActive)
        //            .OrderByDescending(l => l.CreatedAt)
        //            .ToListAsync();
        //        ViewBag.Loans = new SelectList(loans, "Id", "LoanAmount");

        //        var model = new EmergencyLoanLedger
        //        {
        //            MemberId = member.Id,
        //            EmergencyLoanId = loanId ?? 0,
        //            Date = DateTime.Today,

        //        };
        //        return View(model);
        //    }

        //    var members = await _context.Members
        //        .AsNoTracking()
        //        .OrderBy(m => m.MemberFullName)
        //        .ToListAsync();

        //    ViewBag.Members = new SelectList(members, "Id", "MemberFullName");
        //    ViewBag.Loans = new SelectList(Enumerable.Empty<object>(), "Id", "LoanAmount");
        //    return View(new EmergencyLoanLedger { Date = DateTime.Today });
        //}





        [HttpGet]
        public async Task<IActionResult> Create(int? memberId, int? loanId)
        {
            if (!memberId.HasValue)
            {
                ViewBag.Members = new SelectList(
                    await _context.Members
                        .AsNoTracking()
                        .OrderBy(m => m.MemberFullName)
                        .ToListAsync(),
                    "Id", "MemberFullName"
                );
                return View(new EmergencyLoanLedger { Date = DateTime.Today });
            }

            var member = await _context.Members
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == memberId.Value);

            if (member == null)
            {
                TempData["ErrorMessage"] = "Member not found.";
                return RedirectToAction("GetAllMember", "Members");
            }

            ViewBag.Member = member;

            EmergencyLoan? loan;

            if (loanId.HasValue && loanId > 0)
            {
                loan = await _context.EmergencyLoans
                    .Include(x => x.Ledgers)
                    .FirstOrDefaultAsync(l =>
                        l.Id == loanId &&
                        l.MemberId == member.Id &&
                        l.IsActive &&
                        !l.IsClosed);
            }
            else
            {
                loan = await _context.EmergencyLoans
                    .Include(x => x.Ledgers)
                    .Where(l => l.MemberId == member.Id && l.IsActive && !l.IsClosed)
                    .OrderByDescending(l => l.CreatedAt)
                    .FirstOrDefaultAsync();
            }

            if (loan == null)
            {
                TempData["ErrorMessage"] = "No active emergency loan found for this member.";
                return RedirectToAction("Index");
            }

            int paidEmiCount = loan.Ledgers.Count(x => x.Debit > 0 && !x.IsDeleted);
            DateTime dueDate = (loan.RepaymentStartDate ?? loan.StartDate).AddMonths(paidEmiCount);

            decimal emi = loan.MonthlyEMI;
            decimal penalty = CalculatePenalty(dueDate, DateTime.Today, emi);

            decimal lastBalance = loan.Ledgers
                .Where(x => !x.IsDeleted)
                .OrderByDescending(x => x.Date)
                .ThenByDescending(x => x.Id)
                .Select(x => (decimal?)x.Balance)
                .FirstOrDefault() ?? loan.TotalPayable;

            string emiMonth = dueDate.ToString("MMM yyyy");
            int emiNumber = paidEmiCount + 1;
            string particulars =
                $"EMI #{emiNumber} for {emiMonth} | " +
                $"Due: {dueDate:dd-MMM-yyyy} | " +
                $"EMI: ₹{emi:N2} | " +
                $"Penalty: ₹{penalty:N2}";

            var model = new EmergencyLoanLedger
            {
                MemberId = member.Id,
                EmergencyLoanId = loan.Id,
                EmiNumber = emiNumber,
                Date = DateTime.Today,
                DueDate = dueDate,
                Debit = emi,
                Penalty = penalty,
                Balance = Math.Round(lastBalance, 2),
                Particulars = particulars,
                CreatedBy = User.Identity?.Name
            };

            ViewBag.EmergencyLoanDetails = new
            {
                StartDate = loan.StartDate,
                EndDate = loan.EndDate,
                Id = loan.Id,
                LoanAmount = loan.LoanAmount,
                TotalPayable = loan.TotalPayable,
                TotalPaid = loan.TotalPayable - lastBalance,
                Remaining = lastBalance
            };

           
            return View(model);
        }


        [HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Create(EmergencyLoanLedger model)
{
    
    if (!ModelState.IsValid)
    {
        
        await LoadDropdowns(model.MemberId, model.EmergencyLoanId);

        
        var member = await _context.Members.AsNoTracking().FirstOrDefaultAsync(m => m.Id == model.MemberId);
        var loan = await _context.EmergencyLoans.AsNoTracking().FirstOrDefaultAsync(l => l.Id == model.EmergencyLoanId);

        if (member != null && loan != null)
        {
            
            int paidEmiCount = loan.Ledgers.Count(x => x.Debit > 0 && !x.IsDeleted);
            DateTime dueDate = (loan.RepaymentStartDate ?? loan.StartDate).AddMonths(paidEmiCount);
            decimal emi = loan.MonthlyEMI;
            decimal penalty = CalculatePenalty(dueDate, DateTime.Today, emi);
            decimal lastBalance = loan.Ledgers
                .Where(x => !x.IsDeleted)
                .OrderByDescending(x => x.Date)
                .ThenByDescending(x => x.Id)
                .Select(x => (decimal?)x.Balance)
                .FirstOrDefault() ?? loan.TotalPayable;

            ViewBag.EmergencyLoanDetails = new
            {
                StartDate = loan.StartDate,
                EndDate = loan.EndDate,
                Id = loan.Id,
                LoanAmount = loan.LoanAmount,
                TotalPayable = loan.TotalPayable,
                TotalPaid = loan.TotalPayable - lastBalance,
                Remaining = lastBalance
            };
        }
        return View(model);
    }

    
    var memberRec = await _context.Members.FirstOrDefaultAsync(m => m.Id == model.MemberId);
    var loanRec = await _context.EmergencyLoans
        .Include(l => l.Ledgers)
        .FirstOrDefaultAsync(l => l.Id == model.EmergencyLoanId);

    if (memberRec == null || loanRec == null)
    {
        TempData["ErrorMessage"] = "Member or loan not found.";
        return RedirectToAction(nameof(Index));
    }

    
    int paidCount = loanRec.Ledgers.Count(x => x.Debit > 0 && !x.IsDeleted);
    DateTime due = (loanRec.RepaymentStartDate ?? loanRec.StartDate).AddMonths(paidCount);
    decimal emiAmt = loanRec.MonthlyEMI;
    decimal pen = CalculatePenalty(due, model.Date, emiAmt);
    decimal lastBal = loanRec.Ledgers
        .Where(x => !x.IsDeleted)
        .OrderByDescending(x => x.Date)
        .ThenByDescending(x => x.Id)
        .Select(x => (decimal?)x.Balance)
        .FirstOrDefault() ?? loanRec.TotalPayable;

    model.EmergencyLoanId = loanRec.Id;
    model.MemberId = memberRec.Id;
    model.EmiNumber = paidCount + 1;
    model.DueDate = due;
    model.Debit = emiAmt;
    model.Penalty = pen;
    model.Balance = Math.Round(lastBal, 2);
    model.Particulars = $"EMI #{model.EmiNumber} for {due.ToString("MMM yyyy")} | Due: {due:dd-MMM-yyyy} | EMI: {emiAmt:N2} | Penalty: {pen:N2}";
    model.CreatedBy = User.Identity?.Name;

    
    _context.EmergencyLoanLedgers.Add(model);
    await _context.SaveChangesAsync();

    TempData["SuccessMessage"] = "Payment recorded successfully.";
    return RedirectToAction(nameof(Index));
}








        decimal CalculatePenalty(DateTime dueDate, DateTime paidDate, decimal monthlyEmi)
        {
            if (paidDate <= dueDate)
                return 0m;

            int daysLate = (paidDate.Date - dueDate.Date).Days;
            int monthsLate = Math.Max(1, (int)Math.Ceiling(daysLate / 30m));

            return Math.Round(monthlyEmi * 0.03m * monthsLate, 2);
        }





        private async Task LoadDropdowns(int? memberId = null, int? loanId = null)
        {
            if (memberId.HasValue)
            {
                ViewBag.Member = await _context.Members
                    .AsNoTracking()
                    .FirstOrDefaultAsync(m => m.Id == memberId);

                var loans = await _context.EmergencyLoans
                    .AsNoTracking()
                    .Where(l => l.MemberId == memberId && !l.IsDeleted)
                    .OrderByDescending(l => l.CreatedAt)
                    .ToListAsync();

                ViewBag.Loans = new SelectList(loans, "Id", "LoanAmount", loanId);
            }
            else
            {
                var members = await _context.Members
                    .AsNoTracking()
                    .OrderBy(m => m.MemberFullName)
                    .ToListAsync();

                ViewBag.Members = new SelectList(members, "Id", "MemberFullName");
                ViewBag.Loans = new SelectList(Enumerable.Empty<object>(), "Id", "LoanAmount");
            }
        }



        [HttpGet]
        public async Task<IActionResult> GetLastBalance(int memberId)
        {
            if (memberId == 0)
                return Json(new { lastBalance = 0 });

            var lastEntry = await _context.EmergencyLoanLedgers
                .Where(x => x.MemberId == memberId)
                .OrderByDescending(x => x.Date)
                .ThenByDescending(x => x.Id)
                .Select(x => x.Balance)
                .FirstOrDefaultAsync();

            return Json(new { lastBalance = lastEntry });
        }








        //[HttpGet]
        //public async Task<JsonResult> GetLastBalance(int? memberId)
        //{
        //    if (!memberId.HasValue)
        //        return Json(new { success = false, lastBalance = 0m });

        //    var last = await _context.EmergencyLoanLedgers
        //        .Where(l => l.MemberId == memberId.Value && !l.IsDeleted)
        //        .OrderByDescending(l => l.Date).ThenByDescending(l => l.Id)
        //        .Select(l => (decimal?)l.Balance)
        //        .FirstOrDefaultAsync();

        //    return Json(new { success = true, lastBalance = last ?? 0m });
        //}





        [HttpGet]
        public async Task<JsonResult> GetMemberDetails(int? memberId)
        {
            if (!memberId.HasValue)
                return Json(new { success = false });

            var m = await _context.Members
                .AsNoTracking()
                .Where(x => x.Id == memberId.Value)
                .Select(x => new
                {
                    memberCode = x.MemberCode,
                    memberFullName = x.MemberFullName,
                    mobileNumber = x.MobileNumber,
                    fatherOrHusbandName = x.FatherOrHusbandName,
                    aadharNumber = x.AadharNumber,
                    panCardNumber = x.PanCardNumber
                })
                .FirstOrDefaultAsync();

            if (m == null) return Json(new { success = false });

            return Json(new { success = true, member = m });
        }


        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var ledgers = await _context.EmergencyLoanLedgers
                .Where(x => !x.IsDeleted)
                .Include(x => x.Member)
                .Include(x => x.EmergencyLoan)
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync();

            return View(ledgers);
        }





        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var loan = await _context.EmergencyLoans
                .Include(x => x.Member)
                .Include(x => x.Guarantor)
                .Include(x => x.Ledgers.Where(l => !l.IsDeleted))
                .ThenInclude(l => l.Member)
                .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);

            if (loan == null)
            {
                return NotFound();
            }

            return View(loan);
        }



    }
}