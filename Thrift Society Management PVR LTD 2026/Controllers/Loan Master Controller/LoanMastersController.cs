using DocumentFormat.OpenXml.Spreadsheet;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Data;
using Thrift_Society_Management_PVR_LTD_2026.Data;
using Thrift_Society_Management_PVR_LTD_2026.DTO;
using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Emergency_Loan;
using Thrift_Society_Management_PVR_LTD_2026.Models.Loan_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Members_Model;
using Thrift_Society_Management_PVR_LTD_2026.Services;
using static System.Web.Razor.Parser.SyntaxConstants;

namespace Thrift_Society_Management_PVR_LTD_2026.Controllers
{
    [Authorize(AuthenticationSchemes = "MyCookieAuth")]
    [NoCache]
    public class LoanMastersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public LoanMastersController(ApplicationDbContext context)
        {
            _context = context;
        }

                

        [HttpGet]
        public async Task<IActionResult> Index(
            string search = "",
            string memberCode = "",
            string fromDate = "",
            string toDate = "",
            int pageNumber = 1,
            int pageSize = 10)
        {
            var query = _context.LoanMasters
                .Include(l => l.Member)
                .Include(l => l.BankTransactions)
                    .ThenInclude(bt => bt.Member)
                .Include(l => l.MemberLoanLedgers)
                .Where(l => !l.IsDeleted)
                .AsQueryable();

          
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(l =>
                    l.Member.MemberFullName.Contains(search) ||
                    l.Member.MemberCode.Contains(search));
            }

         
            if (!string.IsNullOrEmpty(memberCode))
            {
                query = query.Where(l => l.Member.MemberCode.Contains(memberCode));
            }

           
            if (!string.IsNullOrEmpty(fromDate) && DateTime.TryParse(fromDate, out DateTime from))
            {
                query = query.Where(l => l.CreatedAt >= from);
            }

          
            if (!string.IsNullOrEmpty(toDate) && DateTime.TryParse(toDate, out DateTime to))
            {
                query = query.Where(l => l.CreatedAt <= to.AddDays(1));
            }

            int totalRecords = await query.CountAsync();
            int totalPages = (int)Math.Ceiling(totalRecords / (double)pageSize);

            var data = await query
                .OrderByDescending(l => l.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            foreach (var loan in data)
            {
                loan.BankTransactions = await _context.BankTransactions
                    .Where(b => b.LoanId == loan.Id && !b.IsDeleted)
                    .ToListAsync();
            }

            var allActiveLoans = await _context.LoanMasters
                .Include(l => l.Member)
                .Include(l => l.BankTransactions)
                .Where(l => !l.IsDeleted && !l.IsClosed)
                .ToListAsync();

            var pendingTransferLoans = allActiveLoans
                .Where(l => !_context.BankTransactions
                    .Any(t => t.LoanId == l.Id && !t.IsDeleted))
                .Select(l => new
                {
                    LoanId = l.Id,
                    MemberCode = l.Member?.MemberCode,
                    MemberName = l.Member?.MemberFullName,
                    LoanAmount = l.LoanAmount,
                    CreatedAt = l.CreatedAt,
                    PendingDays = (DateTime.Now - l.CreatedAt).Days
                })
                .OrderByDescending(x => x.PendingDays)
                .ToList();

            ViewBag.PendingTransferLoans = pendingTransferLoans;
            ViewBag.PendingCount = pendingTransferLoans.Count;

            
            ViewBag.CurrentSearch = search;
            ViewBag.FilterMemberCode = memberCode;
            ViewBag.FilterFromDate = fromDate;
            ViewBag.FilterToDate = toDate;
            ViewBag.PageNumber = pageNumber;
            ViewBag.TotalPages = totalPages;
            ViewBag.PageSize = pageSize;

            return View(data);
        }




        [HttpGet]
        public async Task<IActionResult> GetTodaysEMIPayments()
        {
            var today = DateTime.Today;

            var data = await _context.LoanEMIPayments
                .Where(x => !x.IsDeleted && x.PaymentDate.Date == today)
                .Include(x => x.Member)
                .OrderByDescending(x => x.PaymentDate)
                .ToListAsync();

            var result = data.Select(x => new {
                Date = x.PaymentDate.ToString("dd-MMM-yyyy"),
                MemberName = x.Member.MemberFullName,
                MemberCode = x.Member.MemberCode,
                EMIAmount = x.EMIAmount,
                Method = x.PaymentMethod,
                TransactionNo = x.TransactionNumber ?? "----",
                OldBalance = x.OldBalance,
                NewBalance = x.NewBalance
            });

            return Json(result);
        }






        [HttpGet]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var loanMaster = await _context.LoanMasters
                .Include(l => l.Member)
                .Include(l => l.MemberLoanLedgers)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (loanMaster == null)
                return NotFound();

        
            var bankTransactions = await _context.BankTransactions
                .Where(b => b.LoanId == id && !b.IsDeleted)
                .OrderByDescending(b => b.TransactionDate)
                .ToListAsync();

            
            loanMaster.BankTransactions = bankTransactions;

            decimal totalPaid = loanMaster.MemberLoanLedgers?.Sum(x => x.LoanCr) ?? 0;
            decimal totalPayable = loanMaster.TotalPayable;
            decimal remainingBalance = totalPayable - totalPaid;

            ViewBag.ActualLoan = loanMaster.LoanAmount;
            ViewBag.TotalPayable = totalPayable;
            ViewBag.TotalPaid = totalPaid;
            ViewBag.RemainingBalance = remainingBalance;

            return View(loanMaster);
        }







        private List<EmiScheduleViewModel> BuildLoanEmiSchedule(LoanMaster loan)
        {
            var list = new List<EmiScheduleViewModel>();

            decimal balance = loan.LoanAmount;
            decimal monthlyRate = loan.InterestRate / 12m / 100m;
            DateTime dueDate = loan.StartDate;

            var payments = loan.MemberLoanLedgers
                .Where(x => !x.IsDeleted && x.PayEMIAmount > 0)
                .OrderBy(x => x.PaymentDate)
                .ToList();

            decimal totalPaidSoFar = 0;

            for (int i = 1; i <= loan.DurationMonths; i++)
            {
                decimal interest = Math.Round(balance * monthlyRate, 2);
                decimal principal = Math.Round(loan.MonthlyEMI - interest, 2);
                if (principal > balance) principal = balance;

                decimal closing = Math.Max(0, balance - principal);

                decimal paidTillThisMonth = payments
                    .Where(p => p.PaymentDate <= dueDate)
                    .Sum(p => p.PayEMIAmount);

                decimal paidForThisEmi = Math.Max(0, paidTillThisMonth - totalPaidSoFar);
                totalPaidSoFar += paidForThisEmi;

                list.Add(new EmiScheduleViewModel
                {
                    EmiNo = i,
                    DueDate = dueDate,
                    OpeningBalance = balance,
                    EmiAmount = loan.MonthlyEMI,
                    Interest = interest,
                    Principal = principal,
                    PaidAmount = paidForThisEmi,
                    ClosingBalance = closing
                });

                balance = closing;
                dueDate = dueDate.AddMonths(1);
            }

            return list;
        }








        [HttpGet]
        public async Task<IActionResult> EMISchedule(int? loanId, int? memberId)
        {
            LoanMaster loan = null;

            if (loanId.HasValue)
            {
                loan = await _context.LoanMasters
                    .Include(l => l.Member)
                    .Include(l => l.MemberLoanLedgers.Where(x => !x.IsDeleted))
                    .FirstOrDefaultAsync(l => l.Id == loanId.Value);
            }
            else if (memberId.HasValue)
            {
                loan = await _context.LoanMasters
                    .Include(l => l.Member)
                    .Include(l => l.MemberLoanLedgers.Where(x => !x.IsDeleted))
                    .FirstOrDefaultAsync(l => l.MemberId == memberId && l.IsActive);
            }

            if (loan == null)
            {
                TempData["ErrorMessage"] = "Loan not found.";
                return RedirectToAction("Index");
            }

            var schedule = BuildSmartLoanEmiSchedule(loan);

            ViewBag.MemberName = loan.Member?.MemberFullName;
            ViewBag.MemberCode = loan.Member?.MemberCode;
            ViewBag.LoanAmount = loan.LoanAmount;
            ViewBag.TotalPayable = loan.TotalPayable;
            ViewBag.Remaining = loan.RemainingBalance;
            ViewBag.LoanId = loan.Id;

            return View(schedule);
        }




        private List<EmiScheduleViewModel> BuildSmartLoanEmiSchedule(LoanMaster loan)
        {
            var list = new List<EmiScheduleViewModel>();

            decimal openingBalance = loan.LoanAmount;
            decimal emi = loan.MonthlyEMI;
            decimal rate = loan.InterestRate / 100m / 12m;

            var ledgers = loan.MemberLoanLedgers
                .Where(x => !x.IsDeleted)
                .ToList();

            decimal totalCrPaid = ledgers.Sum(x => x.LoanCr);
            decimal mappedCrPaid = ledgers.Where(x => x.EMINumber.HasValue && x.EMINumber.Value > 0).Sum(x => x.LoanCr);
            decimal unallocatedPaid = Math.Max(0, totalCrPaid - mappedCrPaid);

            for (int i = 1; i <= loan.TotalEMIs; i++)
            {
                DateTime dueDate = loan.StartDate.AddMonths(i - 1);

                decimal interest = Math.Round(openingBalance * rate, 2);
                decimal principal = Math.Round(emi - interest, 2);

                if (principal > openingBalance)
                    principal = openingBalance;

                var emiLedgers = ledgers.Where(x => x.EMINumber == i).ToList();
                decimal paid = emiLedgers.Sum(x => x.LoanCr);
                decimal paidPenalty = emiLedgers.Sum(x => x.Penalty ?? 0m);

                if (paid < emi && unallocatedPaid > 0)
                {
                    decimal fill = Math.Min(emi - paid, unallocatedPaid);
                    paid += fill;
                    unallocatedPaid -= fill;
                }

                decimal actualPrincipalPaid = Math.Min(principal, Math.Max(0, paid - interest));
                decimal closing = Math.Round(openingBalance - actualPrincipalPaid, 2);
                if (closing < 0) closing = 0;

                decimal penalty = paidPenalty;

                if (paid < emi && DateTime.Today > dueDate)
                {
                    DateTime today = DateTime.Today;
                    int monthsLate = ((today.Year - dueDate.Year) * 12)
                                   + (today.Month - dueDate.Month);

                    if (today.Day > dueDate.Day) monthsLate++;

                    if (monthsLate < 1) monthsLate = 1;
                    
                    decimal calculatedPenalty = Math.Round(emi * 0.03m * monthsLate, 2);
                    penalty = Math.Max(calculatedPenalty, paidPenalty);
                }

                list.Add(new EmiScheduleViewModel
                {
                    EmiNo = i,
                    DueDate = dueDate,
                    OpeningBalance = openingBalance,
                    EmiAmount = emi,
                    Interest = interest,
                    Principal = principal,
                    PaidAmount = paid,
                    PaidPenalty = paidPenalty,
                    ClosingBalance = closing,
                    Penalty = penalty
                });

                openingBalance = closing;
            }

            return list;
        }












        [HttpGet]
        public async Task<IActionResult> FlexibleLoan(int? loanId, int? memberId)
        {
            try
            {
                LoanMaster model;

               
                if (loanId.HasValue)
                {
                    model = await _context.LoanMasters
                                .Include(l => l.Member)
                                .Include(l => l.MemberLoanLedgers)
                                .FirstOrDefaultAsync(l => l.Id == loanId.Value);

                    if (model == null) return NotFound();

                    ModelState.Remove(nameof(model.PayLoanAmountActualy));
                }
                else
                {
                   
                    model = new LoanMaster
                    {
                        MemberId = memberId ?? 0,
                        TranstionDate = DateTime.Now,
                        StartDate = DateTime.Now,
                        CreatedAt = DateTime.Now,
                        CreatedBy = "Admin",
                        IsActive = true,
                        IsClosed = false,
                        LoanType = LoanType.Flexible
                    };

                    if (memberId.HasValue && memberId.Value > 0)
                    {
                       
                        var bankAccount = await _context.BankAccounts
                            .AsNoTracking()
                            .Where(b => b.MemberId == memberId.Value && !b.IsSocietyAccount)
                            .OrderByDescending(b => b.BankAccountId)
                            .FirstOrDefaultAsync();

                        model.PayLoanAmountActualy = Math.Round(bankAccount?.PayLoanAmount ?? 0, 2);
                        ModelState.Remove(nameof(model.PayLoanAmountActualy));

                       
                        model.Member = await _context.Members
                                            .AsNoTracking()
                                            .FirstOrDefaultAsync(m => m.Id == memberId.Value);
                    }
                }

                ViewBag.MemberId = new SelectList(
                    _context.Members.Where(x => x.IsActive).ToList(),
                    "Id",
                    "MemberCode"
                );

                ViewBag.Loan = model;

                TempData["ShowFlexibleEMIInfo"] = true;

                return View("FlexibleLoan", model);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[FlexibleLoan GET Error] {ex}");
                ViewBag.ErrorMessage = "Unable to open Flexible Loan page. " + (ex.Message ?? "");
                return View("FlexibleLoan", new LoanMaster { LoanType = LoanType.Flexible });
            }
        }




        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> FlexibleLoan(LoanMaster model)
        {
            try
            {
               
                if (model.MemberId <= 0)
                    ModelState.AddModelError(nameof(model.MemberId), "Please select a member.");
                if (model.LoanAmount <= 0)
                    ModelState.AddModelError(nameof(model.LoanAmount), "Enter valid loan amount.");
                if (model.InterestRate <= 0)
                    ModelState.AddModelError(nameof(model.InterestRate), "Enter valid interest rate.");

                if (!ModelState.IsValid)
                {
                    ViewBag.Loan = model;
                    return View("FlexibleLoan", model);
                }

               
                model.LoanType = LoanType.Flexible;

                model.TotalInterest = 0;               
                model.TotalPayable = model.LoanAmount; 
                model.MonthlyEMI = 0;               
                model.DurationMonths = 0;       
                model.EndDate = null;               

                model.CreatedAt = DateTime.Now;
                model.CreatedBy ??= "Admin";
                model.IsActive = true;
                model.IsClosed = false;

                _context.LoanMasters.Add(model);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Flexible Loan Created Successfully!";
                return RedirectToAction("Create", "BankTransactions", new { id = model.Id });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[FlexibleLoan POST Error] {ex}");
                ViewBag.ErrorMessage = "Error while creating flexible loan.";
                ViewBag.Loan = model;
                return View("FlexibleLoan", model);
            }
        }













        //[HttpGet]      ////////////222222222
        //public async Task<IActionResult> FlexibleLoan(int? loanId, int? memberId)
        //{

        //    if (loanId.HasValue)
        //    {
        //        var loan = await _context.LoanMasters
        //            .Include(l => l.Member)
        //            .Include(l => l.MemberLoanLedgers)
        //            .FirstOrDefaultAsync(l => l.Id == loanId.Value);

        //        if (loan == null) return NotFound();


        //        ViewBag.Loan = loan;
        //        return View("FlexibleLoan", loan);
        //    }


        //    var model = new LoanMaster
        //    {
        //        MemberId = memberId ?? 0,
        //        TranstionDate = DateTime.Now,
        //        CreatedAt = DateTime.Now,
        //        CreatedBy = "Admin",
        //        IsActive = true,
        //        IsClosed = false,
        //        LoanType = LoanType.Flexible
        //    };

        //    if (memberId.HasValue && memberId.Value > 0)
        //    {
        //        var bankAccount = await _context.BankAccounts
        //            .AsNoTracking()
        //            .Where(b => b.MemberId == memberId.Value && !b.IsSocietyAccount)
        //            .OrderByDescending(b => b.BankAccountId)
        //            .FirstOrDefaultAsync();

        //        model.PayLoanAmountActualy = bankAccount?.PayLoanAmount ?? 0;
        //        model.PayLoanAmountActualy = Math.Round(model.PayLoanAmountActualy, 2);
        //    }

        //    ViewBag.Loan = model;
        //    return View("FlexibleLoan", model);
        //}




        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> FlexibleLoan(LoanMaster model)
        //{
        //    // validate primitive values (MemberId is int)
        //    if (model.MemberId <= 0)
        //        ModelState.AddModelError("MemberId", "Please select a member.");

        //    if (model.LoanAmount <= 0)
        //        ModelState.AddModelError("LoanAmount", "Enter valid loan amount.");

        //    if (model.InterestRate <= 0)
        //        ModelState.AddModelError("InterestRate", "Enter valid interest rate.");


        //    if (!ModelState.IsValid)
        //    {
        //        ViewBag.Loan = model;
        //        return View(model);
        //    }


        //    decimal P = model.LoanAmount;
        //    decimal R = model.InterestRate;
        //    decimal M = model.DurationMonths > 0 ? model.DurationMonths : 1;

        //    decimal T = M / 12m;
        //    decimal interest = Math.Round((P * R * T) / 100m, 2);
        //    decimal totalPayable = Math.Round(P + interest, 2);
        //    decimal monthlyEMI = Math.Round(totalPayable / M, 2);

        //    model.TotalInterest = interest;
        //    model.TotalPayable = totalPayable;
        //    model.MonthlyEMI = monthlyEMI;
        //    model.LoanType = LoanType.Flexible;
        //    model.CreatedAt = DateTime.Now;
        //    model.CreatedBy ??= "Admin";
        //    model.IsActive = true;
        //    model.IsClosed = false;


        //    _context.LoanMasters.Add(model);
        //    await _context.SaveChangesAsync();

        //    TempData["SuccessMessage"] = "Flexible Loan Created Successfully!";

        //    ViewBag.StepLoanDone = false;
        //    ViewBag.StepBankDone = false;
        //    ViewBag.StepReviewDone = false;
        //    //return RedirectToAction("Details", new { id = model.Id });
        //    return RedirectToAction("Create", "BankTransactions", new { id = model.Id });

        //}




        [HttpGet]
        public async Task<IActionResult> FullEMIPayment(int loanId)
        {
            var loan = await _context.LoanMasters
                .Include(x => x.Member)
                .Include(x => x.MemberLoanLedgers.Where(l => !l.IsDeleted))
                .FirstOrDefaultAsync(x => x.Id == loanId && !x.IsDeleted);

            if (loan == null)
            {
                TempData["ErrorMessage"] = "Loan not found.";
                return RedirectToAction("Index", "LoanMasters");
            }

            if (loan.IsClosed)
            {
                TempData["ErrorMessage"] = "Yeh loan pehle se close ho chuka hai.";
                return RedirectToAction("LoanDetails", "LoanMasters", new { id = loanId });
            }

            // ── Calculations ──────────────────────────────────────────
            decimal paidPrincipal = loan.MemberLoanLedgers.Sum(x => x.PrincipalPart ?? 0);
            decimal paidInterest = loan.MemberLoanLedgers.Sum(x => x.InterestPart ?? 0);
            decimal totalPaid = loan.MemberLoanLedgers.Sum(x => x.LoanCr);

            decimal totalInterest = loan.TotalPayable - loan.LoanAmount;
            decimal remainingInterest = Math.Max(0, totalInterest - paidInterest);
            decimal remainingPrincipal = Math.Max(0, loan.LoanAmount - paidPrincipal);
            decimal remaining = remainingInterest + remainingPrincipal;

            decimal alreadyPaidPenalty = loan.MemberLoanLedgers.Sum(x => x.Penalty ?? 0);
            decimal totalPenalty = CalculateOverduePenalty(loan);
            decimal pendingPenalty = Math.Max(0, totalPenalty - alreadyPaidPenalty);
            decimal finalPayable = remaining + pendingPenalty;

            int paidFullEMIs = loan.MemberLoanLedgers
                .Where(x => x.IsFullEMIPaid && !x.IsDeleted)
                .Select(x => x.EMINumber)
                .Distinct()
                .Count();

            // ── Build model for View ──────────────────────────────────
            var model = new MemberLoanLedger
            {
                LoanId = loan.Id,
                MemberId = loan.MemberId,
                PayEMIAmount = finalPayable,
                LoanCr = finalPayable,
                LoanDr = 0,
                InterestRate = loan.InterestRate,
                TotalPaidAmount = finalPayable,
                EMIDate = DateTime.Now,
                EMINumber = paidFullEMIs + 1,
                VoucherNo = GenerateVoucherNumber(),
                InterestPart = remainingInterest,
                PrincipalPart = remainingPrincipal,
                Penalty = pendingPenalty,
                Balance = 0,
                PrincipalBalance = 0,
                Description = $"Full Loan Settlement | Remaining ₹{remaining:N2} | Penalty ₹{pendingPenalty:N2}",
                CreatedAt = DateTime.Now,
                CreatedBy = User?.Identity?.Name ?? "Admin",
            };

            // ── ViewBag ───────────────────────────────────────────────
            ViewBag.Loan = loan;
            ViewBag.MemberName = loan.Member?.MemberFullName;
            ViewBag.MemberCode = loan.Member?.MemberCode;
            ViewBag.Remaining = remaining;
            ViewBag.TotalPenalty = totalPenalty;
            ViewBag.AlreadyPaidPenalty = alreadyPaidPenalty;
            ViewBag.PendingPenalty = pendingPenalty;
            ViewBag.FinalPayable = finalPayable;
            ViewBag.RemainingPrincipal = remainingPrincipal;
            ViewBag.RemainingInterest = remainingInterest;
            ViewBag.TotalPaid = totalPaid;
            ViewBag.TotalPayable = loan.TotalPayable;
            ViewBag.PaidEMIs = paidFullEMIs;
            ViewBag.TotalEMIs = loan.DurationMonths;

            return View(model);
        }


      
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> FullEMIPayment(MemberLoanLedger ledger)
        {
            try
            {
              
                var loan = await _context.LoanMasters
                    .Include(x => x.MemberLoanLedgers.Where(l => !l.IsDeleted))
                    .FirstOrDefaultAsync(x => x.Id == ledger.LoanId && !x.IsDeleted);

                if (loan == null)
                {
                    TempData["ErrorMessage"] = "Loan not found!";
                    return View(ledger);
                }

                if (loan.IsClosed)
                {
                    TempData["ErrorMessage"] = "Loan pehle se close hai!";
                    return View(ledger);
                }

             
                decimal paidPrincipal = loan.MemberLoanLedgers.Sum(x => x.PrincipalPart ?? 0);
                decimal paidInterest = loan.MemberLoanLedgers.Sum(x => x.InterestPart ?? 0);

                decimal totalInterest = loan.TotalPayable - loan.LoanAmount;
                decimal remainingInterest = Math.Max(0, totalInterest - paidInterest);
                decimal remainingPrincipal = Math.Max(0, loan.LoanAmount - paidPrincipal);
                decimal remaining = remainingInterest + remainingPrincipal;

                decimal alreadyPaidPenalty = loan.MemberLoanLedgers.Sum(x => x.Penalty ?? 0);
                decimal totalPenalty = CalculateOverduePenalty(loan);
                decimal pendingPenalty = Math.Max(0, totalPenalty - alreadyPaidPenalty);
                decimal finalPayable = remaining + pendingPenalty;

                int paidFullEMIs = loan.MemberLoanLedgers
                    .Where(x => x.IsFullEMIPaid && !x.IsDeleted)
                    .Select(x => x.EMINumber)
                    .Distinct()
                    .Count();

                decimal previousCumulative = loan.MemberLoanLedgers.Sum(x => x.TotalPaidAmount);
                decimal cumulativePaid = previousCumulative + finalPayable;

                string description =
                    $"Full Loan Settlement | " +
                    $"Principal ₹{remainingPrincipal:N2} | " +
                    $"Interest ₹{remainingInterest:N2} | " +
                    $"Penalty ₹{pendingPenalty:N2} | " +
                    $"Total ₹{finalPayable:N2} | LOAN CLOSED";

                string notificationMsg =
                    $"{loan.Member?.MemberFullName ?? "Member"} has fully settled " +
                    $"the loan of ₹{finalPayable:N2}. Loan has been closed successfully.";

                string createdBy = User?.Identity?.Name ?? "Admin";

               
                var pResultCode = new SqlParameter("@ResultCode", SqlDbType.Int)
                { Direction = ParameterDirection.Output };

                var pResultMessage = new SqlParameter("@ResultMessage", SqlDbType.NVarChar, 500)
                { Direction = ParameterDirection.Output };

                // INPUT parameters
                var parameters = new[]
                {
            new SqlParameter("@LoanId",              ledger.LoanId),
            new SqlParameter("@MemberId",            loan.MemberId),
            new SqlParameter("@EMINumber",           paidFullEMIs + 1),
            new SqlParameter("@InterestPart",        remainingInterest),
            new SqlParameter("@PrincipalPart",       remainingPrincipal),
            new SqlParameter("@Penalty",             pendingPenalty),
            new SqlParameter("@FinalPayable",        finalPayable),
            new SqlParameter("@CumulativePaid",      cumulativePaid),
            new SqlParameter("@EMIDate",             ledger.EMIDate ?? DateTime.Now),
            new SqlParameter("@VoucherNo",           GenerateVoucherNumber()),
            new SqlParameter("@TransactionMode",     (int)(ledger.TransactionMode ?? TransactionMode.Cash)),
            new SqlParameter("@Remarks",             (object?)ledger.Remarks         ?? DBNull.Value),
            new SqlParameter("@UpiId",               (object?)ledger.UpiId            ?? DBNull.Value),
            new SqlParameter("@UpiReferenceNumber",  (object?)ledger.UpiReferenceNumber ?? DBNull.Value),
            new SqlParameter("@BankName",            (object?)ledger.BankName         ?? DBNull.Value),
            new SqlParameter("@AccountNumber",       (object?)ledger.AccountNumber    ?? DBNull.Value),
            new SqlParameter("@IFSC",                (object?)ledger.IFSC             ?? DBNull.Value),
            new SqlParameter("@ChequeNumber",        (object?)ledger.ChequeNumber     ?? DBNull.Value),
            new SqlParameter("@ChequeDate",          (object?)ledger.ChequeDate       ?? DBNull.Value),
            new SqlParameter("@IssuingBank",         (object?)ledger.IssuingBank      ?? DBNull.Value),
            new SqlParameter("@Description",         description),
            new SqlParameter("@NotificationMessage", notificationMsg),
            new SqlParameter("@CreatedBy",           createdBy),
            pResultCode,
            pResultMessage
        };

                // Execute SP
                await _context.Database.ExecuteSqlRawAsync(
                    "EXEC sp_FullEMIPayment " +
                    "@LoanId, @MemberId, @EMINumber, @InterestPart, @PrincipalPart, @Penalty, " +
                    "@FinalPayable, @CumulativePaid, @EMIDate, @VoucherNo, @TransactionMode, " +
                    "@Remarks, @UpiId, @UpiReferenceNumber, @BankName, @AccountNumber, @IFSC, " +
                    "@ChequeNumber, @ChequeDate, @IssuingBank, @Description, @NotificationMessage, " +
                    "@CreatedBy, @ResultCode OUTPUT, @ResultMessage OUTPUT",
                    parameters
                );

                
                int resultCode = (int)pResultCode.Value;
                string resultMessage = pResultMessage.Value?.ToString() ?? "Unknown error";

                if (resultCode == 0)
                {
                    
                    TempData["SuccessMessage"] = $"Loan fully closed! Total settled: ₹{finalPayable:N2}";
                    return RedirectToAction("LoanDetails", "LoanMasters", new { id = ledger.LoanId });
                }
                else
                {
                    
                    TempData["ErrorMessage"] = resultMessage;
                    return View(ledger);
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error: " + ex.Message;
                return View(ledger);
            }
        }


       
        private decimal CalculateOverduePenalty(LoanMaster loan)
        {
            if (loan == null) return 0;

            decimal totalPenalty = 0;
            var today = DateTime.Today;

            for (int emiNo = 1; emiNo <= loan.TotalEMIs; emiNo++)
            {
                DateTime dueDate = loan.StartDate.AddMonths(emiNo - 1);

                if (today <= dueDate) continue;

                decimal totalPaidForEMI = loan.MemberLoanLedgers
                    .Where(x => x.EMINumber == emiNo && !x.IsDeleted)
                    .Sum(x => x.LoanCr);

                if (totalPaidForEMI < loan.MonthlyEMI)
                {
                    int monthsLate = ((today.Year - dueDate.Year) * 12)
                                   + (today.Month - dueDate.Month);
                    if (today.Day > dueDate.Day) monthsLate++;
                    if (monthsLate < 1) monthsLate = 1;

                    decimal penalty = loan.MonthlyEMI * 0.03m * monthsLate;
                    totalPenalty += penalty;
                }
            }

            return Math.Round(totalPenalty, 2);
        }


        //[HttpGet]
        //public async Task<IActionResult> FullEMIPayment(int loanId)
        //{
        //    var loan = await _context.LoanMasters
        //        .Include(x => x.Member)
        //        .Include(x => x.MemberLoanLedgers.Where(l => !l.IsDeleted))
        //        .FirstOrDefaultAsync(x => x.Id == loanId && !x.IsDeleted);

        //    if (loan == null)
        //    {
        //        TempData["ErrorMessage"] = "Loan not found.";
        //        return RedirectToAction("Index", "LoanMasters");
        //    }

        //    if (loan.IsClosed)
        //    {
        //        TempData["ErrorMessage"] = "Yeh loan pehle se close ho chuka hai.";
        //        return RedirectToAction("LoanDetails", "LoanMasters", new { id = loanId });
        //    }

        //    decimal paidPrincipal = loan.MemberLoanLedgers.Sum(x => x.PrincipalPart ?? 0);
        //    decimal paidInterest = loan.MemberLoanLedgers.Sum(x => x.InterestPart ?? 0);
        //    decimal totalPaid = loan.MemberLoanLedgers.Sum(x => x.LoanCr);

        //    decimal totalInterest = loan.TotalPayable - loan.LoanAmount;
        //    decimal remainingInterest = Math.Max(0, totalInterest - paidInterest);
        //    decimal remainingPrincipal = Math.Max(0, loan.LoanAmount - paidPrincipal);
        //    decimal remaining = remainingInterest + remainingPrincipal;


        //    decimal alreadyPaidPenalty = loan.MemberLoanLedgers.Sum(x => x.Penalty ?? 0);
        //    decimal totalPenalty = CalculateOverduePenalty(loan);
        //    decimal pendingPenalty = Math.Max(0, totalPenalty - alreadyPaidPenalty);

        //    decimal finalPayable = remaining + pendingPenalty;

        //    int paidFullEMIs = loan.MemberLoanLedgers
        //        .Where(x => x.IsFullEMIPaid && !x.IsDeleted)
        //        .Select(x => x.EMINumber)
        //        .Distinct()
        //        .Count();
        //    int nextEMINumber = paidFullEMIs + 1;

        //    var model = new MemberLoanLedger
        //    {
        //        LoanId = loan.Id,
        //        MemberId = loan.MemberId,
        //        PayEMIAmount = finalPayable,
        //        LoanCr = finalPayable,
        //        LoanDr = 0,
        //        InterestRate = loan.InterestRate,
        //        TotalPaidAmount = finalPayable,
        //        EMIDate = DateTime.Now,
        //        EMINumber = nextEMINumber,
        //        VoucherNo = GenerateVoucherNumber(),
        //        InterestPart = remainingInterest,
        //        PrincipalPart = remainingPrincipal,
        //        Penalty = pendingPenalty,
        //        Balance = 0,
        //        PrincipalBalance = 0,
        //        Description = $"Full Loan Settlement | Remaining ₹{remaining:N2} | Penalty ₹{pendingPenalty:N2}",
        //        CreatedAt = DateTime.Now,
        //        CreatedBy = User?.Identity?.Name ?? "Admin",
        //    };

        //    ViewBag.Loan = loan;
        //    ViewBag.MemberName = loan.Member?.MemberFullName;
        //    ViewBag.MemberCode = loan.Member?.MemberCode;
        //    ViewBag.Remaining = remaining;
        //    ViewBag.TotalPenalty = totalPenalty;
        //    ViewBag.AlreadyPaidPenalty = alreadyPaidPenalty;
        //    ViewBag.PendingPenalty = pendingPenalty;
        //    ViewBag.FinalPayable = finalPayable;
        //    ViewBag.RemainingPrincipal = remainingPrincipal;
        //    ViewBag.RemainingInterest = remainingInterest;
        //    ViewBag.TotalPaid = totalPaid;
        //    ViewBag.TotalPayable = loan.TotalPayable;
        //    ViewBag.PaidEMIs = paidFullEMIs;
        //    ViewBag.TotalEMIs = loan.DurationMonths;

        //    return View(model);
        //}








        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> FullEMIPayment(MemberLoanLedger ledger)
        //{
        //    await using var tx = await _context.Database.BeginTransactionAsync();

        //    try
        //    {
        //        var loan = await _context.LoanMasters
        //            .Include(x => x.MemberLoanLedgers.Where(l => !l.IsDeleted))
        //            .FirstOrDefaultAsync(x => x.Id == ledger.LoanId && !x.IsDeleted);

        //        if (loan == null)
        //        {
        //            TempData["ErrorMessage"] = "Loan not found!";
        //            return View(ledger);
        //        }

        //        if (loan.IsClosed)
        //        {
        //            TempData["ErrorMessage"] = "Loan pehle se close hai!";
        //            return View(ledger);
        //        }

        //        decimal paidPrincipal = loan.MemberLoanLedgers.Sum(x => x.PrincipalPart ?? 0);
        //        decimal paidInterest = loan.MemberLoanLedgers.Sum(x => x.InterestPart ?? 0);
        //        decimal totalPaid = loan.MemberLoanLedgers.Sum(x => x.LoanCr);

        //        decimal totalInterest = loan.TotalPayable - loan.LoanAmount;
        //        decimal remainingInterest = Math.Max(0, totalInterest - paidInterest);
        //        decimal remainingPrincipal = Math.Max(0, loan.LoanAmount - paidPrincipal);
        //        decimal remaining = remainingInterest + remainingPrincipal;


        //        decimal alreadyPaidPenalty = loan.MemberLoanLedgers.Sum(x => x.Penalty ?? 0);
        //        decimal totalPenalty = CalculateOverduePenalty(loan);
        //        decimal pendingPenalty = Math.Max(0, totalPenalty - alreadyPaidPenalty);

        //        decimal finalPayable = remaining + pendingPenalty;

        //        int paidFullEMIs = loan.MemberLoanLedgers
        //            .Where(x => x.IsFullEMIPaid && !x.IsDeleted)
        //            .Select(x => x.EMINumber)
        //            .Distinct()
        //            .Count();

        //        decimal previousCumulative = loan.MemberLoanLedgers.Sum(x => x.TotalPaidAmount);

        //        ledger.EMINumber = paidFullEMIs + 1;
        //        ledger.InterestPart = remainingInterest;
        //        ledger.PrincipalPart = remainingPrincipal;
        //        ledger.Penalty = pendingPenalty;
        //        ledger.TotalPaidAmount = finalPayable;
        //        ledger.LoanCr = finalPayable;
        //        ledger.LoanDr = 0;
        //        ledger.Balance = 0;
        //        ledger.PrincipalBalance = 0;
        //        ledger.CumulativePaid = previousCumulative + finalPayable;
        //        ledger.IsClosed = true;
        //        ledger.IsFullEMIPaid = true;
        //        ledger.PaymentDate = DateTime.Now;
        //        ledger.EMIDate = DateTime.Now;
        //        ledger.VoucherNo = GenerateVoucherNumber();
        //        ledger.CreatedAt = DateTime.Now;
        //        ledger.CreatedBy = User?.Identity?.Name ?? "Admin";
        //        ledger.IsDeleted = false;
        //        ledger.MemberId = loan.MemberId;

        //        ledger.Description =
        //            $"Full Loan Settlement | " +
        //            $"Principal ₹{remainingPrincipal:N2} | " +
        //            $"Interest ₹{remainingInterest:N2} | " +
        //            $"Penalty ₹{pendingPenalty:N2} | " +
        //            $"Total ₹{finalPayable:N2} | LOAN CLOSED";


        //        var member = await _context.Members
        //           .FirstOrDefaultAsync(x => x.Id == loan.MemberId);

        //        _context.MemberLoanLedger.Add(ledger);

        //        loan.IsClosed = true;
        //        loan.IsActive = false;
        //        loan.UpdatedAt = DateTime.Now;
        //        loan.UpdatedBy = User?.Identity?.Name ?? "Admin";
        //        _context.LoanMasters.Update(loan);

        //        var loanRequest = await _context.LoanMasterRequest
        //      .FirstOrDefaultAsync(x => x.MemberId == loan.MemberId && x.Status == "Disbursed");

        //        if (loanRequest != null)
        //        {
        //            loanRequest.Status = "Closed";
        //            loanRequest.ActionAt = DateTime.Now;
        //            loanRequest.ActionBy = User?.Identity?.Name ?? "Admin";
        //            _context.LoanMasterRequest.Update(loanRequest);
        //        }

        //        var notification = new SystemNotification
        //        {
        //            Title = "Loan Fully Settled",
        //            Message = $"{member?.MemberFullName ?? "Member"} has fully settled the loan of ₹{finalPayable:N2}. Loan has been closed successfully.",
        //            CreatedAt = DateTime.Now,
        //            IsRead = false
        //        };

        //        _context.SystemNotifications.Add(notification);

        //        await _context.SaveChangesAsync();
        //        await tx.CommitAsync();


        //        TempData["SuccessMessage"] = $"Loan fully closed! Total settled: ₹{finalPayable:N2}";
        //        return RedirectToAction("LoanDetails", "LoanMasters", new { id = loan.Id });
        //    }
        //    catch (Exception ex)
        //    {
        //        await tx.RollbackAsync();
        //        TempData["ErrorMessage"] = "Error: " + ex.Message;
        //        return View(ledger);
        //    }
        //}


        //private decimal CalculateOverduePenalty(LoanMaster loan)
        //{
        //    if (loan == null)
        //        return 0;

        //    decimal totalPenalty = 0;
        //    var today = DateTime.Today;

        //    for (int emiNo = 1; emiNo <= loan.TotalEMIs; emiNo++)
        //    {
        //        DateTime dueDate = loan.StartDate.AddMonths(emiNo - 1); 

        //        if (today <= dueDate)
        //            continue;

        //        decimal totalPaidForEMI = loan.MemberLoanLedgers
        //            .Where(x => x.EMINumber == emiNo && !x.IsDeleted)
        //            .Sum(x => x.LoanCr);

        //        if (totalPaidForEMI < loan.MonthlyEMI)
        //        {
        //            int monthsLate = ((today.Year - dueDate.Year) * 12)
        //                           + (today.Month - dueDate.Month);
        //            if (today.Day < dueDate.Day) monthsLate--;
        //            if (monthsLate < 1) monthsLate = 1;

        //            decimal penalty = loan.MonthlyEMI * 0.03m * monthsLate;
        //            totalPenalty += penalty;
        //        }
        //    }

        //    return Math.Round(totalPenalty, 2);
        //}





















        //[HttpGet]
        //public async Task<IActionResult> FullEMIPayment(int loanId)
        //{
        //    var loan = await _context.LoanMasters
        //        .Include(x => x.Member)
        //        .Include(x => x.MemberLoanLedgers)
        //        .FirstOrDefaultAsync(x => x.Id == loanId);

        //    if (loan == null)
        //    {
        //        TempData["ErrorMessage"] = "Loan not found.";
        //        return RedirectToAction("Index", "LoanMasters");
        //    }

        //    var lastLedger = loan.MemberLoanLedgers
        //                 .OrderByDescending(x => x.EMIDate)
        //                 .FirstOrDefault();
        //    decimal paidPrincipal = loan.MemberLoanLedgers.Sum(x => x.PrincipalPart ?? 0);
        //    decimal paidInterest = loan.MemberLoanLedgers.Sum(x => x.InterestPart ?? 0);
        //    decimal totalPenalty = loan.MemberLoanLedgers.Sum(x => x.Penalty ?? 0);


        //    decimal totalInterest = loan.TotalPayable - loan.LoanAmount;


        //    decimal remainingInterest = totalInterest - paidInterest;
        //    decimal remainingPrincipal = loan.LoanAmount - paidPrincipal;

        //    decimal remaining = remainingInterest + remainingPrincipal;


        //    var model = new MemberLoanLedger
        //    {
        //        LoanId = loan.Id,
        //        MemberId = loan.MemberId,
        //        PayEMIAmount = remaining,
        //        EMIDate = DateTime.Now,
        //        VoucherNo = GenerateVoucherNumber(),
        //        InterestRate = loan.InterestRate,
        //        InterestPart = remainingInterest,
        //        PrincipalPart = remainingPrincipal,
        //        Penalty = totalPenalty,
        //        Description = $"Full Loan Settlement | Remaining Balance: ₹{remaining:N2}"
        //    };

        //    ViewBag.Loan = loan;
        //    ViewBag.Remaining = remaining;
        //    ViewBag.TotalPenalty = totalPenalty;
        //    return View("FullEMIPayment", model);
        //}


        //[HttpGet]
        //public async Task<IActionResult> FullEMIPayment(int loanId)                     ////// Now
        //{
        //    var loan = await _context.LoanMasters
        //        .Include(x => x.Member)
        //        .Include(x => x.MemberLoanLedgers.Where(l => !l.IsDeleted))
        //        .FirstOrDefaultAsync(x => x.Id == loanId);

        //    if (loan == null)
        //    {
        //        TempData["ErrorMessage"] = "Loan not found.";
        //        return RedirectToAction("Index", "LoanMasters");
        //    }

        //    decimal paidPrincipal = loan.MemberLoanLedgers.Sum(x => x.PrincipalPart ?? 0);
        //    decimal paidInterest = loan.MemberLoanLedgers.Sum(x => x.InterestPart ?? 0);

        //    decimal totalInterest = loan.TotalPayable - loan.LoanAmount;

        //    decimal remainingInterest = Math.Max(0, totalInterest - paidInterest);
        //    decimal remainingPrincipal = Math.Max(0, loan.LoanAmount - paidPrincipal);
        //    decimal remaining = remainingInterest + remainingPrincipal;

        //    decimal totalPenalty = CalculateOverduePenalty(loan);

        //    decimal finalPayable = remaining + totalPenalty;

        //    var model = new MemberLoanLedger
        //    {
        //        LoanId = loan.Id,
        //        MemberId = loan.MemberId,
        //        PayEMIAmount = finalPayable,
        //        InterestRate = loan.InterestRate,
        //        TotalPaidAmount = finalPayable,
        //        EMIDate = DateTime.Now,
        //        VoucherNo = GenerateVoucherNumber(),
        //        InterestPart = remainingInterest,
        //        PrincipalPart = remainingPrincipal,
        //        Penalty = totalPenalty,
        //        Description = $"Full Loan Settlement | Remaining ₹{remaining:N2} | Penalty ₹{totalPenalty:N2}"
        //    };

        //    ViewBag.Loan = loan;
        //    ViewBag.Remaining = remaining;
        //    ViewBag.TotalPenalty = totalPenalty;

        //    return View(model);
        //}

        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> FullEMIPayment(MemberLoanLedger ledger)                      ////// Now
        //{
        //    if (!ModelState.IsValid)
        //    {
        //        TempData["ErrorMessage"] = "Invalid data!";
        //        return View(ledger);
        //    }

        //    var loan = await _context.LoanMasters
        //        .Include(x => x.MemberLoanLedgers.Where(l => !l.IsDeleted))
        //        .FirstOrDefaultAsync(x => x.Id == ledger.LoanId);

        //    if (loan == null)
        //    {
        //        TempData["ErrorMessage"] = "Loan not found!";
        //        return View(ledger);
        //    }

        //    decimal paidPrincipal = loan.MemberLoanLedgers.Sum(x => x.PrincipalPart ?? 0);
        //    decimal paidInterest = loan.MemberLoanLedgers.Sum(x => x.InterestPart ?? 0);

        //    decimal totalInterest = loan.TotalPayable - loan.LoanAmount;

        //    decimal remainingInterest = Math.Max(0, totalInterest - paidInterest);
        //    decimal remainingPrincipal = Math.Max(0, loan.LoanAmount - paidPrincipal);
        //    decimal remaining = remainingInterest + remainingPrincipal;

        //    decimal totalPenalty = CalculateOverduePenalty(loan);
        //    decimal finalPayable = remaining + totalPenalty;

        //    // Security check
        //    if (ledger.TotalPaidAmount != finalPayable)
        //    {
        //        TempData["ErrorMessage"] = "Settlement amount mismatch!";
        //        return View(ledger);
        //    }

        //    // Ledger update
        //    ledger.InterestPart = remainingInterest;
        //    ledger.PrincipalPart = remainingPrincipal;
        //    ledger.Penalty = totalPenalty;
        //    ledger.TotalPaidAmount = finalPayable;
        //    ledger.LoanCr = finalPayable;

        //    ledger.Balance = 0;
        //    ledger.PrincipalBalance = 0;
        //    ledger.IsClosed = true;
        //    ledger.IsFullEMIPaid = true;
        //    ledger.PaymentDate = DateTime.Now;
        //    ledger.EMIDate = DateTime.Now;
        //    ledger.VoucherNo = GenerateVoucherNumber();

        //    ledger.Description =
        //        $"Full Loan Settlement | Principal ₹{remainingPrincipal:N2}, " +
        //        $"Interest ₹{remainingInterest:N2}, " +
        //        $"Penalty ₹{totalPenalty:N2}, " +
        //        $"Final ₹{finalPayable:N2}";

        //    _context.MemberLoanLedger.Add(ledger);

        //    // Close Loan
        //    loan.IsClosed = true;
        //    loan.IsActive = false;

        //    await _context.SaveChangesAsync();

        //    TempData["SuccessMessage"] = "Loan Closed Successfully!";

        //    return RedirectToAction("LoanDetails", "LoanMasters", new { id = loan.Id });
        //}

        //// Overdue Penalty Calculation
        //private decimal CalculateOverduePenalty(LoanMaster loan)                           ////// Now
        //{
        //    decimal totalPenalty = 0;

        //    if (loan == null)
        //        return 0;

        //    decimal emiAmount = loan.MonthlyEMI;

        //    for (int emiNo = 1; emiNo <= loan.TotalEMIs; emiNo++)
        //    {
        //        DateTime dueDate = loan.StartDate.AddMonths(emiNo - 1);

        //        if (dueDate >= DateTime.Today)
        //            continue;

        //        // Total paid towards this EMI
        //        decimal paidForEMI = loan.MemberLoanLedgers
        //            .Where(x => x.EMINumber == emiNo && !x.IsDeleted)
        //            .Sum(x => x.PayEMIAmount);

        //        // If unpaid or partially paid
        //        if (paidForEMI < emiAmount)
        //        {
        //            int daysLate = (DateTime.Today - dueDate).Days;
        //            int monthsLate = Math.Max(1, (int)Math.Ceiling(daysLate / 30.0m));

        //            totalPenalty += monthsLate * loan.PenaltyPerMonth;
        //        }
        //    }

        //    return totalPenalty;
        //}





        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> FullEMIPayment(MemberLoanLedger ledger)
        //{
        //    if (!ModelState.IsValid)
        //    {
        //        TempData["ErrorMessage"] = "Invalid data!";
        //        return View(ledger);
        //    }

        //    var loan = await _context.LoanMasters
        //                .Include(x => x.MemberLoanLedgers)
        //                .FirstOrDefaultAsync(x => x.Id == ledger.LoanId);

        //    if (loan == null)
        //    {
        //        TempData["ErrorMessage"] = "Loan not found!";
        //        return View(ledger);
        //    }


        //    var lastLedger = loan.MemberLoanLedgers
        //                    .OrderByDescending(x => x.EMIDate)
        //                    .FirstOrDefault();
        //    decimal paidPrincipal = loan.MemberLoanLedgers.Sum(x => x.PrincipalPart ?? 0);
        //    decimal paidInterest = loan.MemberLoanLedgers.Sum(x => x.InterestPart ?? 0);

        //    decimal totalInterest = loan.TotalPayable - loan.LoanAmount;
        //    decimal remainingInterest = totalInterest - paidInterest;

        //    decimal remainingPrincipal = loan.LoanAmount - paidPrincipal;

        //    decimal remaining = remainingInterest + remainingPrincipal;
        //    decimal totalPenalty = loan.MemberLoanLedgers.Sum(x => x.Penalty ?? 0);
        //    decimal finalPayable = remaining + totalPenalty;

        //    if (ledger.TotalPaidAmount != finalPayable)
        //    {
        //        TempData["ErrorMessage"] = "Invalid settlement amount!";
        //        return View(ledger);
        //    }

        //    ledger.InterestPart = remainingInterest;
        //    ledger.PrincipalPart = remainingPrincipal;

        //    var penaltyValue = ledger.Penalty ?? 0m;
        //    ledger.Penalty = penaltyValue; 


        //    ledger.TotalPaidAmount = remaining + penaltyValue;


        //    if (ledger.TotalPaidAmount != remaining + penaltyValue)
        //    {
        //        TempData["ErrorMessage"] = "Full payment must match remaining loan amount!";
        //        return View(ledger);
        //    }

        //    ledger.Penalty = totalPenalty;
        //    ledger.VoucherNo = GenerateVoucherNumber();
        //    ledger.PaymentDate = DateTime.Now;
        //    ledger.EMIDate = DateTime.Now;

        //    ledger.LoanCr = ledger.TotalPaidAmount;
        //    ledger.Balance = 0;
        //    ledger.PrincipalBalance = 0;
        //    ledger.IsClosed = true;
        //    ledger.IsDeleted = false;
        //    ledger.Description =
        //             $"Full Loan Settlement | " +
        //             $"Principal ₹{remainingPrincipal:N2}, " +
        //             $"Interest ₹{remainingInterest:N2}, " +
        //             $"Penalty ₹{totalPenalty:N2}, " +
        //             $"Final Payable ₹{finalPayable:N2}";

        //    _context.MemberLoanLedger.Add(ledger);
        //    await _context.SaveChangesAsync();

        //    loan.IsClosed = true;
        //    loan.IsActive = false;
        //    await _context.SaveChangesAsync();

        //    TempData["SuccessMessage"] = "Full EMI Payment Successful! Loan Closed.";


        //    var memberName = loan.Member?.MemberFullName ?? (await _context.Members.FindAsync(ledger.MemberId))?.MemberFullName ?? "N/A";
        //    var memberCode = loan.Member?.MemberCode ?? (await _context.Members.FindAsync(ledger.MemberId))?.MemberCode ?? "N/A";

        //    TempData["MemberName"] = memberName;
        //    TempData["MemberId"] = memberCode;
        //    TempData["LoanId"] = loan.Id.ToString();
        //    TempData["LoanAmount"] = loan.TotalPayable.ToString("N2");   
        //    TempData["PaidAmount"] = ledger.LoanCr.ToString("N2");     


        //    return RedirectToAction("LoanDetails", "LoanMasters", new { id = ledger.LoanId });
        //}







        private string GenerateVoucherNumber()
        {
            string prefix = "VCH";
            string datePart = DateTime.Now.ToString("yyyyMMdd");
            int randomNum = new Random().Next(100, 999); 
            return $"{prefix}{datePart}-{randomNum}";
        }






        [HttpGet]
        public async Task<IActionResult> LoanDetails(int id)
        {
            var loan = await _context.LoanMasters
                .Include(x => x.Member)
                .Include(x => x.MemberLoanLedgers)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (loan == null)
            {
                TempData["ErrorMessage"] = "Loan not found!";
                return RedirectToAction("Index");
            }

           
            decimal totalPaid = loan.MemberLoanLedgers
                                    .Where(x => x.LoanCr > 0)
                                    .Sum(x => x.LoanCr);

            decimal remaining = loan.TotalPayable - totalPaid;
          
            ViewBag.TotalPaid = totalPaid;
            ViewBag.RemainingBalance = remaining;

            return View(loan);
        }

     




[HttpGet]
public IActionResult Create(int? memberId)
{
    var societyMemberIds = _context.BankAccounts
        .Where(b => b.IsSocietyAccount)
        .Select(b => b.MemberId)
        .ToList();

    ViewData["MemberId"] = new SelectList(
        _context.Members.Where(m => !societyMemberIds.Contains(m.Id)).ToList(),
        "Id",
        "MemberCode",
        memberId
    );

    var loanMaster = new LoanMaster();

    if (memberId.HasValue)
    {
        loanMaster.Member = _context.Members.FirstOrDefault(m => m.Id == memberId.Value);

        // ✅ GET mein sirf warning — SP POST mein handle karega
        var activeLoan = _context.LoanMasters
            .FirstOrDefault(l => l.MemberId == memberId 
                              && l.IsActive  == true 
                              && l.IsClosed  == false 
                              && l.IsDeleted == false);

        if (activeLoan != null)
        {
            TempData["ErrorMessage"] =
                $"This member already has an active loan (Loan No: {activeLoan.Id}). " +
                $"Please close the existing loan first.";
            return View(loanMaster);
        }

        var loanRequest = _context.LoanMasterRequest
            .Include(x => x.Member)
            .FirstOrDefault(x => x.MemberId == memberId && x.Status == "Pending");

        if (loanRequest != null)
        {
            loanMaster.MemberId       = loanRequest.MemberId;
            loanMaster.LoanAmount     = loanRequest.LoanAmount;
            loanMaster.InterestRate   = loanRequest.InterestRate;
            loanMaster.DurationMonths = loanRequest.DurationMonths;
            ViewBag.LoanRequest       = loanRequest;
        }

        var bankAccount = _context.BankAccounts
            .Where(b => b.MemberId == memberId)
            .OrderByDescending(b => b.BankAccountId)
            .FirstOrDefault();

        loanMaster.PayLoanAmountActualy = bankAccount?.OpeningBalance ?? 0;
        loanMaster.MemberId             = memberId.Value;
    }

    loanMaster.TranstionDate = DateTime.Now;
    loanMaster.CreatedAt     = DateTime.Now;
    loanMaster.CreatedBy     = User.Identity?.Name ?? "Admin";
    loanMaster.LoanType      = LoanType.Monthly;
    ViewBag.LoanTypeText     = loanMaster.LoanType?.ToString();

    return View(loanMaster);
}


[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Create(LoanMaster loanMaster)
{
    try
    {
        var member = await _context.Members
            .FirstOrDefaultAsync(m => m.Id == loanMaster.MemberId);

        if (member == null)
        {
            TempData["ErrorMessage"] = "Invalid member.";
            ViewData["MemberId"] = new SelectList(
                _context.Members, "Id", "MemberCode", loanMaster.MemberId);
            return View(loanMaster);
        }

        // ✅ Bank account se PayLoanAmountActualy fetch karo
        var bankAccount = await _context.BankAccounts
            .Where(b => b.MemberId == loanMaster.MemberId)
            .OrderByDescending(b => b.BankAccountId)
            .FirstOrDefaultAsync();

        decimal payLoanAmountActualy = bankAccount?.PayLoanAmount ?? 0;

        // SP Output Parameters
        var newLoanIdParam = new SqlParameter("@NewLoanId", SqlDbType.Int)
            { Direction = ParameterDirection.Output };

        var resultCodeParam = new SqlParameter("@ResultCode", SqlDbType.Int)
            { Direction = ParameterDirection.Output };

        var resultMsgParam = new SqlParameter("@ResultMessage", SqlDbType.NVarChar, 500)
            { Direction = ParameterDirection.Output };

        // Handle Default Dates to avoid SqlDateTime overflow (1753 min value for DateTime)
        var safeStartDate = loanMaster.StartDate == default ? DateTime.Now.Date : loanMaster.StartDate;
        
        // ✅ Using clean positional EXEC syntax
        await _context.Database.ExecuteSqlRawAsync(
            "EXEC sp_CreateLoanMaster " +
            "@MemberId, @LoanAmount, @InterestRate, @DurationMonths, " +
            "@StartDate, @CreatedBy, @TranstionDate, @PayLoanAmountActualy, " +
            "@NewLoanId OUTPUT, @ResultCode OUTPUT, @ResultMessage OUTPUT",

            new SqlParameter("@MemberId",             loanMaster.MemberId),
            new SqlParameter("@LoanAmount",           loanMaster.LoanAmount),
            new SqlParameter("@InterestRate",         loanMaster.InterestRate),
            new SqlParameter("@DurationMonths",       loanMaster.DurationMonths),
            new SqlParameter("@StartDate",            SqlDbType.Date) { Value = safeStartDate },
            new SqlParameter("@CreatedBy",            User.Identity?.Name ?? "Admin"),
            new SqlParameter("@TranstionDate",        SqlDbType.Date) { Value = loanMaster.TranstionDate ?? (object)DBNull.Value },
            new SqlParameter("@PayLoanAmountActualy", payLoanAmountActualy),
            newLoanIdParam,
            resultCodeParam,
            resultMsgParam
        );

        int resultCode = (int)resultCodeParam.Value;

        // ✅ SP se error aaya
        if (resultCode != 0)
        {
            string errorMsg = resultMsgParam.Value?.ToString() ?? "Kuch galat hua.";
            TempData["ErrorMessage"] = errorMsg;
            ViewData["MemberId"] = new SelectList(
                _context.Members, "Id", "MemberCode", loanMaster.MemberId);
            return View(loanMaster);
        }

        int newLoanId = (int)newLoanIdParam.Value;

       
        _context.SystemNotifications.Add(new SystemNotification
        {
            Title       = "New Loan Created",
            Message     = $"Loan of ₹{loanMaster.LoanAmount:N2} created for " +
                          $"{member.MemberCode} | {loanMaster.DurationMonths} months.",
            Module      = "Loan",
            ReferenceId = newLoanId,
            IsRead      = false,
            CreatedAt   = DateTime.Now
        });
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Loan successfully create ho gaya! Bank transfer karo.";
        return RedirectToAction("CreateForLoan", "BankTransactions", 
               new { loanId = newLoanId });
    }
    catch (Exception ex)
    {
        TempData["ErrorMessage"] = $"Error: {ex.Message}";
        ViewData["MemberId"] = new SelectList(
            _context.Members, "Id", "MemberCode", loanMaster.MemberId);
        return View(loanMaster);
    }
}

        // [HttpGet]
        // public IActionResult Create(int? memberId)
        // {

        //     //if (!memberId.HasValue)
        //     //    return RedirectToAction("Dashboard", "Members");

        //     //var bondAcceptedMemberId = HttpContext.Session.GetInt32("BondAcceptedMemberId");

        //     //if (bondAcceptedMemberId != memberId)
        //     //{
        //     //    TempData["ErrorMessage"] = "Please review and accept the bond before creating a loan.";
        //     //    return RedirectToAction("Bond", "ShareLedgers", new { memberId });
        //     //}



        //     var societyMemberIds = _context.BankAccounts
        //         .Where(b => b.IsSocietyAccount)
        //         .Select(b => b.MemberId)
        //         .ToList();

           


        //     ViewData["MemberId"] = new SelectList(
        //         _context.Members.Where(m => !societyMemberIds.Contains(m.Id)).ToList(),
        //         "Id",
        //         "MemberCode",
        //         memberId
        //     );

            
         
        //     var loanMaster = new LoanMaster();

        
        //     if (memberId.HasValue)
        //     {
              
        //         var activeLoan = _context.LoanMasters
        //             .FirstOrDefault(l => l.MemberId == memberId && l.IsClosed == false);

        //         if (activeLoan != null)
        //         {
        //             TempData["ErrorMessage"] =
        //                  $"This member already has an active loan (Loan No: {activeLoan.Id}). Please close the existing loan first or visit the society agent for assistance.";

        //             return View(loanMaster); 
        //         }


        //         var loanRequest = _context.LoanMasterRequest
        //                   .Include(x => x.Member)
        //                   .FirstOrDefault(x => x.MemberId == memberId && x.Status == "Pending");

        //         if (loanRequest != null)
        //         {
        //             loanMaster.MemberId = loanRequest.MemberId;
        //             loanMaster.LoanAmount = loanRequest.LoanAmount;
        //             loanMaster.InterestRate = loanRequest.InterestRate;
        //             loanMaster.DurationMonths = loanRequest.DurationMonths;

        //             ViewBag.LoanRequest = loanRequest; 
        //         }




        //         var bankAccount = _context.BankAccounts
        //             .Where(b => b.MemberId == memberId)
        //             .OrderByDescending(b => b.BankAccountId)
        //             .FirstOrDefault();

              
        //         loanMaster.PayLoanAmountActualy = bankAccount?.OpeningBalance ?? 0;

              
        //         loanMaster.MemberId = memberId.Value;
        //     }
        //     loanMaster.TranstionDate = DateTime.Now;
        //     loanMaster.CreatedAt = DateTime.Now;
        //     loanMaster.CreatedBy = User.Identity?.Name ?? "Admin";
        //     loanMaster.LoanType = LoanType.Monthly;
        //     ViewBag.LoanTypeText = loanMaster.LoanType?.ToString();


        //     return View(loanMaster);
        // }

        // [HttpPost]
        // [ValidateAntiForgeryToken]
        // public async Task<IActionResult> Create(LoanMaster loanMaster)
        // {
        //     try
        //     {
        //         var member = await _context.Members
        //             .FirstOrDefaultAsync(m => m.Id == loanMaster.MemberId);

        //         if (member == null)
        //         {
        //             TempData["ErrorMessage"] = "Invalid member.";
        //             ViewData["MemberId"] = new SelectList(_context.Members, "Id", "MemberCode", loanMaster.MemberId);
        //             return View(loanMaster);
        //         }

              
        //         var bankAccount = await _context.BankAccounts
        //             .Where(b => b.MemberId == loanMaster.MemberId)
        //             .OrderByDescending(b => b.BankAccountId)
        //             .FirstOrDefaultAsync();

        //         decimal payLoanAmountActualy = bankAccount?.PayLoanAmount ?? 0;

        //         // SP Parameters
        //         var newLoanIdParam = new SqlParameter("@NewLoanId", SqlDbType.Int)
        //         { Direction = ParameterDirection.Output };

        //         var resultCodeParam = new SqlParameter("@ResultCode", SqlDbType.Int)
        //         { Direction = ParameterDirection.Output };

        //         var resultMsgParam = new SqlParameter("@ResultMessage", SqlDbType.NVarChar, 500)
        //         { Direction = ParameterDirection.Output };

        //         await _context.Database.ExecuteSqlRawAsync(
        //             "EXEC sp_CreateLoanMaster " +
        //             "@MemberId, @LoanAmount, @InterestRate, @DurationMonths, " +
        //             "@StartDate, @CreatedBy, @TranstionDate, @PayLoanAmountActualy, " +
        //             "@NewLoanId OUTPUT, @ResultCode OUTPUT, @ResultMessage OUTPUT",

        //             new SqlParameter("@MemberId", loanMaster.MemberId),
        //             new SqlParameter("@LoanAmount", loanMaster.LoanAmount),
        //             new SqlParameter("@InterestRate", loanMaster.InterestRate),
        //             new SqlParameter("@DurationMonths", loanMaster.DurationMonths),
        //             new SqlParameter("@StartDate", loanMaster.StartDate),
        //             new SqlParameter("@CreatedBy", User.Identity?.Name ?? "Admin"),
        //             new SqlParameter("@TranstionDate", loanMaster.TranstionDate ?? (object)DBNull.Value),
        //             new SqlParameter("@PayLoanAmountActualy", payLoanAmountActualy),  
        //             newLoanIdParam, resultCodeParam, resultMsgParam
        //         );

        //         int resultCode = (int)resultCodeParam.Value;

        //         if (resultCode != 0)
        //         {
        //             string errorMsg = resultMsgParam.Value?.ToString() ?? "Kuch galat hua.";
        //             TempData["ErrorMessage"] = errorMsg;
        //             ViewData["MemberId"] = new SelectList(_context.Members, "Id", "MemberCode", loanMaster.MemberId);
        //             return View(loanMaster);
        //         }

        //         int newLoanId = (int)newLoanIdParam.Value;

        //         // Notification
        //         _context.SystemNotifications.Add(new SystemNotification
        //         {
        //             Title = "New Loan Created",
        //             Message = $"Loan of ₹{loanMaster.LoanAmount:N2} created for {member.MemberCode}.",
        //             Module = "Loan",
        //             ReferenceId = newLoanId,
        //             IsRead = false,
        //             CreatedAt = DateTime.Now
        //         });
        //         await _context.SaveChangesAsync();

        //         TempData["SuccessMessage"] = "Loan created successfully! Please complete the bank transfer.";
        //         return RedirectToAction("CreateForLoan", "BankTransactions", new { loanId = newLoanId });
        //     }
        //     catch (Exception ex)
        //     {
        //         TempData["ErrorMessage"] = $"Error: {ex.Message}";
        //         ViewData["MemberId"] = new SelectList(_context.Members, "Id", "MemberCode", loanMaster.MemberId);
        //         return View(loanMaster);
        //     }
        // }





        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> Create(LoanMaster loanMaster)
        //{
        //    try
        //    {


        //        var member = _context.Members.FirstOrDefault(m => m.Id == loanMaster.MemberId);
        //        if (member == null)
        //        {
        //            TempData["ErrorMessage"] = "Invalid member. Loan cannot be created.";
        //            return View(loanMaster);
        //        }


        //        var activeLoan = await _context.LoanMasters
        //            .Where(l => l.MemberId == loanMaster.MemberId && l.IsClosed == false)
        //            .FirstOrDefaultAsync();

        //        if (activeLoan != null)
        //        {
        //            TempData["ErrorMessage"] =
        //               $"Loan No {activeLoan.Id} is already active under your name. Please clear the existing loan first or contact the society manager for assistance.";

        //            ViewData["MemberId"] = new SelectList(_context.Members, "Id", "MemberCode", loanMaster.MemberId);
        //            return View(loanMaster);
        //        }


        //        //bool alreadyCreated = _context.LoanMasterRequest
        //        //  .Any(x => x.MemberId == loanMaster.MemberId && x.Status == "Disbursed");

        //        //if (alreadyCreated)
        //        //{
        //        //    TempData["Error"] = "Loan already created for this request.";
        //        //    return RedirectToAction("Index", "LoanMasterRequests");
        //        //}



        //        var bankAccount = await _context.BankAccounts
        //                .Where(b => b.MemberId == loanMaster.MemberId)
        //                .OrderByDescending(b => b.BankAccountId)
        //                 .FirstOrDefaultAsync();

        //        loanMaster.PayLoanAmountActualy = bankAccount?.PayLoanAmount ?? 0;
        //        loanMaster.CreatedAt = DateTime.UtcNow;
        //        loanMaster.CreatedBy = User.Identity?.Name ?? "Admin";
        //        loanMaster.LoanType = LoanType.Monthly;
        //        loanMaster.IsActive = true;
        //        loanMaster.IsClosed = false;


        //        if (loanMaster.LoanAmount > 0 && loanMaster.InterestRate > 0 && loanMaster.DurationMonths > 0)
        //        {
        //            decimal P = loanMaster.LoanAmount;
        //            decimal R = loanMaster.InterestRate;
        //            int M = loanMaster.DurationMonths;


        //            decimal T = M / 12m;
        //            decimal interest = Math.Round((P * R * T) / 100m, 2);
        //            decimal totalPayable = Math.Round(P + interest, 2);


        //            decimal rawEMI = totalPayable / M;
        //            decimal monthlyEMI = Math.Round(rawEMI, 2);


        //            decimal totalCalculated = monthlyEMI * M;
        //            decimal difference = totalPayable - totalCalculated;

        //            if (difference != 0)
        //            {

        //                monthlyEMI = Math.Round(monthlyEMI + (difference / M), 2);
        //            }

        //            loanMaster.MonthlyEMI = monthlyEMI;
        //            loanMaster.TotalInterest = interest;
        //            loanMaster.TotalPayable = totalPayable;
        //            loanMaster.EndDate = loanMaster.StartDate.AddMonths(M);
        //        }


        //        _context.Add(loanMaster);
        //        await _context.SaveChangesAsync();

        //        _context.SystemNotifications.Add(new SystemNotification
        //        {
        //            Title = "New Loan Created",
        //            Message = $"Loan of ₹{loanMaster.LoanAmount:N2} created for member {member.MemberCode} | EMI: ₹{loanMaster.MonthlyEMI:N2}/month for {loanMaster.DurationMonths} months.",
        //            Module = "Loan",
        //            ReferenceId = loanMaster.Id,
        //            IsRead = false,
        //            CreatedAt = DateTime.Now
        //        });
        //        await _context.SaveChangesAsync();

        //        var ledger = new MemberLoanLedger
        //        {
        //            LoanId = loanMaster.Id,
        //            MemberId = loanMaster.MemberId,
        //            PaymentDate = DateTime.Now,
        //            EMIDate = loanMaster.StartDate,
        //            LoanDr = loanMaster.LoanAmount,
        //            LoanCr = 0,
        //            VoucherNo = GenerateVoucherNumber(),
        //            PayEMIAmount = 0,
        //            Balance = loanMaster.TotalPayable,

        //            Description = "Loan Disbursement",
        //            CreatedAt = DateTime.UtcNow,
        //            CreatedBy = User?.Identity?.Name ?? "Admin"
        //        };

        //        _context.MemberLoanLedger.Add(ledger);
        //        await _context.SaveChangesAsync();

        //        var request = await _context.LoanMasterRequest
        //          .FirstOrDefaultAsync(x => x.MemberId == loanMaster.MemberId && x.Status != "Disbursed");

        //        if (request != null)
        //        {
        //            request.Status = "Disbursed";
        //            request.ActionAt = DateTime.Now;
        //            request.ActionBy = User.Identity?.Name;
        //            _context.Update(request);
        //            await _context.SaveChangesAsync();
        //        }


        //        ViewBag.StepLoanDone = false;
        //        ViewBag.StepBankDone = false;
        //        ViewBag.StepReviewDone = false;
        //        TempData["SuccessMessage"] = "Loan created successfully! Please transfer loan to a member bank account.";
        //        // return RedirectToAction("Create", "BankTransactions", new { id = loanMaster.Id });
        //        return RedirectToAction("CreateForLoan", "BankTransactions",
        //        new { loanId = loanMaster.Id });

        //    }
        //    catch (Exception ex)
        //    {
        //        Console.WriteLine($"[Loan Create Error] {ex.Message}");
        //        TempData["ErrorMessage"] = $"Error: {ex.Message}";
        //        ViewData["MemberId"] = new SelectList(_context.Members, "Id", "MemberCode", loanMaster.MemberId);
        //        return View(loanMaster);
        //    }
        //}

















        [HttpGet]
        public async Task<IActionResult> GetMemberDetailsByCode(string memberCode)
        {
            if (string.IsNullOrWhiteSpace(memberCode))
                return Json(new { success = false, message = "Please enter Member Code." });

            var member = await _context.Members
                .Where(m => m.MemberCode == memberCode)
                .Select(m => new
                {
                    memberId = m.Id,
                    memberName = m.MemberFullName,
                    mobile = m.MobileNumber,
                    aadhar = m.AadharNumber
                })
                .FirstOrDefaultAsync();

            if (member == null)
                return Json(new { success = false, message = "Invalid Member Code. Please check and try again." });

           
            var activeLoan = await _context.LoanMasters
                .Where(l => l.MemberId == member.memberId && !l.IsClosed)
                .FirstOrDefaultAsync();

            if (activeLoan != null)
                return Json(new
                {
                    success = false,
                    message = $"This member already has an active loan (Loan No: {activeLoan.Id})."
                });

          
            var bankAccount = await _context.BankAccounts
                .Where(b => b.MemberId == member.memberId)
                .OrderByDescending(b => b.BankAccountId)
                .FirstOrDefaultAsync();

            if (bankAccount == null)
                return Json(new { success = false, message = "No bank account found for this member." });

            return Json(new
            {
                success = true,
                memberId = member.memberId,
                memberName = member.memberName,
                mobile = member.mobile,
                aadhar = member.aadhar,
                openingBalance = bankAccount.OpeningBalance
            });
        }



        [HttpGet]
        public async Task<JsonResult> GetOpeningBalance(int memberId)
        {
            if (memberId <= 0)
                return Json(0);

            var bankAccount = await _context.BankAccounts
                .AsNoTracking()
                .FirstOrDefaultAsync(b => b.MemberId == memberId && b.IsSocietyAccount == false);

            if (bankAccount == null)
                return Json(0);

            return Json(bankAccount.OpeningBalance ?? 0);
        }









        [HttpGet]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var loanMaster = await _context.LoanMasters
                .Include(l => l.Member) 
                .FirstOrDefaultAsync(l => l.Id == id);

            if (loanMaster == null)
                return NotFound();

            ViewData["MemberId"] = new SelectList(_context.Members, "Id", "MemberCode", loanMaster.MemberId);

           
            ViewBag.MemberCode = loanMaster.Member?.MemberCode ?? "";
            ViewBag.MemberName = loanMaster.Member?.MemberFullName ?? "";

            return View(loanMaster);
        }




        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, LoanMaster loanMaster)
        {
            if (id != loanMaster.Id)
                return NotFound();

            try
            {
                var existingLoan = await _context.LoanMasters.FindAsync(id);
                if (existingLoan == null)
                    return NotFound();

              
                existingLoan.UpdatedBy = "Admin";
                existingLoan.UpdatedAt = DateTime.UtcNow;

             
                existingLoan.LoanAmount = loanMaster.LoanAmount;
                existingLoan.InterestRate = loanMaster.InterestRate;
                existingLoan.DurationMonths = loanMaster.DurationMonths;
              
                var bank = await _context.BankAccounts
              .FirstOrDefaultAsync(b => b.MemberId == loanMaster.MemberId);
                if (bank != null)
                {
                    loanMaster.PayLoanAmountActualy = bank.PayLoanAmount;
                }

                if (loanMaster.LoanAmount > 0 && loanMaster.InterestRate > 0 && loanMaster.DurationMonths > 0)
                {
                    decimal P = loanMaster.LoanAmount;
                    decimal R = loanMaster.InterestRate;
                    int M = loanMaster.DurationMonths;

                  
                    decimal T = M / 12m;
                    decimal interest = Math.Round((P * R * T) / 100m, 2);
                    decimal totalPayable = Math.Round(P + interest, 2);

                   
                    decimal rawEMI = totalPayable / M;
                    decimal monthlyEMI = Math.Round(rawEMI, 2);

                  
                    decimal totalCalculated = monthlyEMI * M;
                    decimal difference = totalPayable - totalCalculated;

                    if (difference != 0)
                    {
                       
                        monthlyEMI = Math.Round(monthlyEMI + (difference / M), 2);
                    }

                    loanMaster.MonthlyEMI = monthlyEMI;
                    loanMaster.TotalInterest = interest;
                    loanMaster.TotalPayable = totalPayable;
                    loanMaster.EndDate = loanMaster.StartDate.AddMonths(M);
                }


                _context.Update(existingLoan);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Loan updated successfully!";
                return RedirectToAction("Details", new { id = existingLoan.Id });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Loan Edit Error] {ex.Message}");
                TempData["ErrorMessage"] = $"Error: {ex.Message}";
                ViewData["MemberId"] = new SelectList(_context.Members, "Id", "MemberCode", loanMaster.MemberId);
                return View(loanMaster);
            }
        }





        public async Task<IActionResult> TodayEMIPayments(DateTime? date = null)
        {
            DateTime selectedDate = date ?? DateTime.Today;

            var payments = await _context.MemberLoanLedger
                .Include(x => x.Member)
                .Include(x => x.LoanMaster)
                .Where(x =>
                    x.IsDeleted == false &&
                    x.IsFullEMIPaid == true &&
                    x.PaymentDate.Date == selectedDate.Date)
                .OrderByDescending(x => x.PaymentDate)
                .Select(x => new TodayEMIPaymentDto
                {
                    Id = x.Id,
                    MemberName = x.Member != null ? x.Member.MemberFullName : "",
                    MemberCode = x.Member != null ? x.Member.MemberCode : "",
                    LoanId = x.LoanId,
                    EMIAmount = x.PayEMIAmount,
                    Penalty = x.Penalty ?? 0,
                    PaidOn = x.CreatedAt,
                    PaymentDate = x.PaymentDate
                })
                .ToListAsync();

            ViewBag.SelectedDate = selectedDate.ToString("yyyy-MM-dd");
            ViewBag.DisplayDate = selectedDate.ToString("dd MMM yyyy");
            ViewBag.TotalEMI = payments.Sum(x => x.EMIAmount);
            ViewBag.TotalPenalty = payments.Sum(x => x.Penalty);
            ViewBag.TotalCount = payments.Count;

            return View(payments);
        }



        //public async Task<IActionResult> TodayEMIPayments()   // Used Stored  Procedure
        //{
        //    List<TodayEMIPaymentDto> payments = new();

        //    using (var conn = _context.Database.GetDbConnection())
        //    {
        //        await conn.OpenAsync();

        //        using (var cmd = conn.CreateCommand())
        //        {
        //            cmd.CommandText = "sp_GetTodayEMIPayments";
        //            cmd.CommandType = CommandType.StoredProcedure;

        //            using (var reader = await cmd.ExecuteReaderAsync())
        //            {
        //                while (await reader.ReadAsync())
        //                {
        //                    payments.Add(new TodayEMIPaymentDto
        //                    {
        //                        Id = reader["Id"] != DBNull.Value ? Convert.ToInt32(reader["Id"]) : 0,

        //                        MemberName = reader["MemberName"]?.ToString() ?? "",

        //                        MemberCode = reader["MemberCode"]?.ToString() ?? "",

        //                        LoanId = reader["LoanId"] != DBNull.Value ? Convert.ToInt32(reader["LoanId"]) : 0,

        //                        EMIAmount = reader["EMIAmount"] != DBNull.Value ? Convert.ToDecimal(reader["EMIAmount"]) : 0,

        //                        Penalty = reader["Penalty"] != DBNull.Value ? Convert.ToDecimal(reader["Penalty"]) : 0,

        //                        PaidOn = reader["PaidOn"] != DBNull.Value
        //                                    ? Convert.ToDateTime(reader["PaidOn"])
        //                                    : (DateTime?)null,

        //                        PaymentDate = reader["PaymentDate"] != DBNull.Value
        //                                    ? Convert.ToDateTime(reader["PaymentDate"])
        //                                    : (DateTime?)null
        //                    });
        //                }
        //            }
        //        }
        //    }

        //    return View(payments);
        //}






        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var loanMaster = await _context.LoanMasters
                .Include(l => l.Member)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (loanMaster == null)
            {
                return NotFound();
            }

            return View(loanMaster);
        }






      
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var loanMaster = await _context.LoanMasters.FindAsync(id);
            if (loanMaster != null)
            {
                _context.LoanMasters.Remove(loanMaster);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool LoanMasterExists(int id)
        {
            return _context.LoanMasters.Any(e => e.Id == id);
        }
    }
}
