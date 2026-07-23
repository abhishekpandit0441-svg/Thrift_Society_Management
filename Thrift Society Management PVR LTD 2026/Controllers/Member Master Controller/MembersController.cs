using DinkToPdf;
using DinkToPdf.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Polly;
using Rotativa;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Threading.Tasks;
using Thrift_Society_Management_PVR_LTD_2026.Data;
using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Bank_Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.FD_Master_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Member_ShareMoney_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Members_Model;
using Thrift_Society_Management_PVR_LTD_2026.Services;
using static System.Web.Razor.Parser.SyntaxConstants;
using TransactionType = Thrift_Society_Management_PVR_LTD_2026.Models.Bank_Account_Model.TransactionType;


namespace Thrift_Society_Management_PVR_LTD_2026.Controllers
{
    [Authorize(AuthenticationSchemes = "MyCookieAuth")]
    [NoCache]
    public class MembersController : BaseController
    {
        private readonly IConverter _converter;
        private readonly ApplicationDbContext _context;
        private readonly AllServiceClass _allserviceclass;
        private readonly IWebHostEnvironment _hostEnvironment;
        private readonly IRazorViewEngine _viewEngine;
        private readonly ITempDataProvider _tempDataProvider;
        private readonly IServiceProvider _serviceProvider;
       
        
        
        public MembersController(ApplicationDbContext context, AllServiceClass allserviceclass,
            IWebHostEnvironment hostEnvironment, IConverter converter,
             IRazorViewEngine viewEngine,
             ITempDataProvider tempDataProvider,
             IServiceProvider serviceProvider)
        {
            _context = context;
            _allserviceclass = allserviceclass;
            _hostEnvironment = hostEnvironment;
            _converter = converter;
            _viewEngine = viewEngine;
            _tempDataProvider = tempDataProvider;
            _serviceProvider = serviceProvider;
        }



        [HttpGet]
        public async Task<IActionResult> MemberDashboard(string memberCode)
        {
            if (string.IsNullOrEmpty(memberCode))
                return BadRequest("Member Code is required.");

            var member = await _context.Members
                .Include(m => m.LoanMasters)
                .Include(m => m.BankAccounts)
                .Include(m => m.BankTransactions)
                .Include(m => m.MemberLoanLedger)
                .Include(m => m.EmergencyLoans)
                .Include(m => m.EmergencyLoanLedgers)
                .Include(m => m.FDMasters)
                .FirstOrDefaultAsync(m => m.MemberCode == memberCode);

            if (member == null)
                return NotFound($"No member found with Member Code: {memberCode}");




            var emergencyLoanCount = await _context.EmergencyLoans
                .CountAsync(l =>
                l.MemberId == member.Id &&
                !l.IsDeleted);
            var totalLoans = member.LoanMasters.Count + emergencyLoanCount;

            var activeNormalLoans = member.LoanMasters
               .Count(l => l.IsActive && !l.IsClosed);

            var activeEmergencyLoans = await _context.EmergencyLoans
                .CountAsync(l =>
                    l.MemberId == member.Id &&
                    l.IsActive &&
                    !l.IsClosed &&
                    !l.IsDeleted);

            var totalActiveLoans = activeNormalLoans + activeEmergencyLoans;

            var totalBankAccounts = member.BankAccounts.Count;
            var totalBalance = member.BankAccounts.Sum(b => (decimal?)b.CurrentBalance) ?? 0;
            var totalLoanAmount = member.LoanMasters
                                   .Where(l => !l.IsClosed)
                                   .Sum(l => (decimal?)l.LoanAmount) ?? 0;

            var totalPayable = member.LoanMasters.Sum(l => (decimal?)l.TotalPayable) ?? 0;
            var totalInterest = member.LoanMasters.Sum(l => (decimal?)l.TotalInterest) ?? 0;


            //// Latest 5 EMI Ledger Entries
            //var recentLedger = await _context.MemberLoanLedger
            //    .Include(x => x.LoanMaster)
            //    .Include(x => x.Member)
            //    .Where(x => x.MemberId == member.Id)
            //    .OrderByDescending(x => x.CreatedAt)
            //    .Take(5)
            //    .ToListAsync();

            // Latest 5 Bank Transactions
            //var recentTransactions = await _context.BankTransactions
            //    .Include(x => x.FromBankAccount)
            //    .Include(x => x.ToBankAccount)
            //    .Where(x => x.MemberId == member.Id)
            //    .OrderByDescending(x => x.CreatedAt)
            //    .Take(5)
            //    .ToListAsync();

            var recentTransactions = await _context.BankTransactions
                                       .Include(x => x.FromBankAccount)
                                       .Include(x => x.ToBankAccount)
                                       .Include(x => x.FDMaster)
                                       .ThenInclude(fd => fd.Member)
                                       .Include(x => x.LoanMaster)
                                       .ThenInclude(l => l.Member)
                                       .Include(x => x.EmergencyLoan)
                                       .ThenInclude(el => el.Member)
                         
                           .Where(x =>
                                 (x.FDId != null && x.FDMaster.MemberId == member.Id)
                                  ||
                                 (x.LoanId != null && x.LoanMaster.MemberId == member.Id)
                                  ||
                                 (x.EmergencyLoanId != null && x.EmergencyLoan.MemberId == member.Id)
                           )
                          .OrderByDescending(x => x.CreatedAt)
                             .Take(5)
                          .ToListAsync();




            var fdTransactions = await _context.BankTransactions
      .Include(x => x.FromBankAccount)
      .Include(x => x.ToBankAccount)
      .Where(x =>
          x.MemberId == member.Id &&
          x.FDId != null
      )
      .OrderByDescending(x => x.CreatedAt)
      .Take(5)
      .ToListAsync();



            var activeLoans = await _context.LoanMasters
                .Where(l => l.MemberId == member.Id && l.IsActive && !l.IsClosed)
                .ToListAsync();

            var upcomingList = new List<object>();

            foreach (var loan in activeLoans)
            {
                var payments = await _context.MemberLoanLedger
                    .Where(x => x.LoanId == loan.Id && x.LoanCr > 0 && !x.IsDeleted)
                    .OrderBy(x => x.EMIDate)
                    .ToListAsync();

                decimal runningAmount = 0;
                int completedEMIs = 0;

                foreach (var p in payments)
                {
                    runningAmount += p.LoanCr;

                    if (runningAmount >= loan.MonthlyEMI)
                    {
                        completedEMIs++;
                        runningAmount -= loan.MonthlyEMI; // carry forward
                    }
                }

                if (completedEMIs >= loan.TotalEMIs)
                    continue;

               
                DateTime nextDueDate = loan.StartDate.AddMonths(completedEMIs);

                if (loan.EndDate != null && nextDueDate > loan.EndDate.Value)
                    continue;

               
                decimal remainingEMI = loan.MonthlyEMI - runningAmount;


                decimal penalty = 0;
                if (DateTime.Now.Date > nextDueDate.Date)
                {
                    DateTime today = DateTime.Now.Date;
                    int monthsLate = ((today.Year - nextDueDate.Year) * 12)
                                   + (today.Month - nextDueDate.Month);
                    if (today.Day > nextDueDate.Day) monthsLate++;
                    if (monthsLate < 1) monthsLate = 1;
                    penalty = Math.Round(loan.MonthlyEMI * 0.03m * monthsLate, 2);
                }

                upcomingList.Add(new
                {
                    Id = loan.Id,
                    LoanName = "LoanID " + loan.Id,
                    DueDate = nextDueDate,
                    MonthlyEMI = loan.MonthlyEMI,
                    StartDate = loan.StartDate,
                    EndDate = loan.EndDate,
                    FinalUpcoming = penalty,
                    RemainingEMI = remainingEMI,
                    Penalty = penalty,

                    TotalUpcomingAmount = remainingEMI + penalty,

                    CompletedEMIs = completedEMIs
                });
            }





            ViewBag.UpcomingPayments = upcomingList;





         



            var totalLoanCredit = await _context.MemberLoanLedger
                .Where(t => t.MemberId == member.Id
               && t.LoanCr > 0
               && t.LoanMaster.IsClosed == false)
              .SumAsync(t => (decimal?)t.LoanCr) ?? 0;


            var totalLoanDebit = await _context.MemberLoanLedger
                .Where(t => t.MemberId == member.Id && t.LoanDr > 0)
                .SumAsync(t => (decimal?)t.PayEMIAmount) ?? 0;

            var totalOutstanding = totalLoanDebit - totalLoanCredit;

            var loanSummaries = await _context.LoanMasters
                .Where(l => l.MemberId == member.Id)
                .Select(l => new
                {
                    LoanId = l.Id,
                    l.LoanAmount,
                    l.TotalPayable,
                    TotalLoanCr = _context.MemberLoanLedger
                        .Where(x => x.LoanId == l.Id)
                        .Sum(x => (decimal?)x.LoanCr) ?? 0,
                    TotalLoanDr = _context.MemberLoanLedger
                        .Where(x => x.LoanId == l.Id)
                        .Sum(x => (decimal?)x.LoanDr) ?? 0,
                    LedgerEntries = _context.MemberLoanLedger
                        .Where(x => x.LoanId == l.Id)
                        .OrderBy(x => x.PaymentDate)
                        .ToList()
                })
                .ToListAsync();


            var recentLedger = await _context.MemberLoanLedger
               .Include(x => x.LoanMaster)
                  .Include(x => x.Member)
                  .Where(x => x.MemberId == member.Id)
                  .OrderByDescending(x => x.CreatedAt) 
                  .Take(5)
                  .ToListAsync();



            foreach (var loan in member.LoanMasters)
            {
                loan.IsClosed = loan.TotalPaid >= loan.TotalPayable;
                loan.IsActive = !loan.IsClosed && loan.TotalPaid > 0;
            }

       
            var paidToday = await _context.MemberLoanLedger
                .Where(x => x.MemberId == member.Id && x.PaymentDate.Date == DateTime.Today)
                .Select(x => new
                {
                    Id = x.Id,
                    LoanId = x.LoanId,
                    TotalPaidAmount = x.TotalPaidAmount,
                    PaymentDate = x.PaymentDate,
                
                    MemberName = x.Member != null ? x.Member.MemberFullName : null,
                    MemberCode = x.Member != null ? x.Member.MemberCode : null
                })
                .ToListAsync();
      
            var bank = await _context.BankAccounts
              .FirstOrDefaultAsync(b => b.MemberId == member.Id);




        
            var shareLedgers = await _context.ShareLedgers
                .Where(x => x.MemberId == member.Id && !x.IsDeleted)
                .OrderBy(x => x.Date)
                .ThenBy(x => x.Id)
                .ToListAsync();

            decimal shareBalance = shareLedgers.LastOrDefault()?.Balance ?? 0;


            //var compulsoryLedgers = await _context.CompulsoryDepositLedgers
            //    .Where(x => x.MemberId == member.Id && !x.IsDeleted)
            //          .OrderBy(x => x.Date)
            //          .ThenBy(x => x.Id)
            //         .ToListAsync();


            //decimal compulsoryBalance = 0m;
            //var lastEntry = compulsoryLedgers.LastOrDefault();
            //if (lastEntry != null)
            //{
            //    compulsoryBalance = lastEntry.Balance;
            //}

            var cdLedger = await _context.CompulsoryDepositLedgers
       .Where(x => x.MemberId == member.Id && !x.IsDeleted)
       .OrderBy(x => x.Date)
       .Select(x => new MemberLedgerVM
       {
           Date = x.Date,
           LedgerType = "CD",
           Particulars = x.Particulars,
           Debit = x.Withdraw,
           Credit = x.Deposit
       }).ToListAsync();

            // Running balance
            decimal cdBalance = 0;
            foreach (var row in cdLedger)
            {
                cdBalance = cdBalance + row.Credit - row.Debit;
                row.Balance = cdBalance;
            }


            var otherDepositLedgers = await _context.OtherDepositLedgers
                .Where(x => x.MemberId == member.Id && !x.IsDeleted)
                .OrderBy(x => x.Date)
                .ThenBy(x => x.Id)
                .ToListAsync();

            decimal otherDepositBalance = otherDepositLedgers.LastOrDefault()?.Balance ?? 0;





            var emergencyLoans = await _context.EmergencyLoans
                .Where(l =>
                    l.MemberId == member.Id &&
                    l.IsActive &&
                    !l.IsClosed &&
                    !l.IsDeleted)
                .Include(l => l.Ledgers.Where(x => !x.IsDeleted))
                .ToListAsync();

            var emergencyUpcomingList = new List<object>();

            foreach (var loan in emergencyLoans)
            {
                var lastPaid = loan.Ledgers
                    .Where(x => x.Credit > 0 && !x.IsDeleted)
                    .OrderByDescending(x => x.DueDate)
                    .FirstOrDefault();

                DateTime nextDueDate;

                if (lastPaid != null && lastPaid.DueDate.HasValue)
                {
                    nextDueDate = lastPaid.DueDate.Value.AddMonths(1);
                }
                else
                {
                    nextDueDate = loan.StartDate;
                }

                int paidEmiCount = loan.Ledgers
                    .Count(x => x.Credit >= loan.MonthlyEMI && !x.IsDeleted);

                if (paidEmiCount >= loan.TotalEMIs)
                    continue;

                decimal penalty = 0;

                if (DateTime.Today > nextDueDate)
                {
                    int daysLate = (DateTime.Today - nextDueDate).Days;
                    int monthsLate = Math.Max(1, (int)Math.Ceiling(daysLate / 30m));
                    penalty = Math.Round(loan.MonthlyEMI * 0.03m * monthsLate, 2);
                }

                emergencyUpcomingList.Add(new
                {
                    LoanId = loan.Id,
                    DueDate = nextDueDate,
                    LoanType = "Emergency Loan",
                    MonthlyEMI = loan.MonthlyEMI,
                    Penalty = penalty,
                    TotalDue = loan.MonthlyEMI + penalty
                });
            }







            decimal totalLoanTaken = member.LoanMasters
                .Sum(l => (decimal?)l.LoanAmount) ?? 0;






            decimal totalEmergencyLoan = await _context.EmergencyLoans
                        .Where(l => l.MemberId == member.Id && !l.IsDeleted)
                        .SumAsync(l => (decimal?)l.LoanAmount) ?? 0;

            decimal currentEmergencyLoan = await _context.EmergencyLoans
                .Where(l =>
                    l.MemberId == member.Id &&
                    l.IsActive &&
                    !l.IsClosed &&
                    !l.IsDeleted)
                .SumAsync(l => (decimal?)l.LoanAmount) ?? 0;

            var emergencyLoanSummaries = await _context.EmergencyLoans
                .Where(l => l.MemberId == member.Id && !l.IsDeleted)
                .Select(l => new
                {
                    LoanId = l.Id,
                    l.LoanAmount,
                    l.TotalPayable,
                    l.MonthlyEMI,
                    l.TotalEMIs,
                    l.InterestRate,
                    l.Status,
                    l.IsClosed,
                    l.IsActive,
                    l.StartDate,
                    l.EndDate,

                  
                    PaidAmount = l.Ledgers
                        .Where(x => !x.IsDeleted && x.Credit > 0)
                        .Sum(x => (decimal?)x.Credit) ?? 0,

                  
                    Remaining = l.TotalPayable -
                        (l.Ledgers
                            .Where(x => !x.IsDeleted && x.Credit > 0)
                            .Sum(x => (decimal?)x.Credit) ?? 0),

                  
                    TotalPenalty = l.Ledgers
                        .Where(x => !x.IsDeleted && x.Penalty > 0)
                        .Sum(x => (decimal?)x.Penalty) ?? 0,

                
                    PaidEmiCount = l.Ledgers
                        .Where(x => !x.IsDeleted && x.EmiNumber != null)
                        .Select(x => x.EmiNumber)
                        .Distinct()
                        .Count(),

                  
                    PendingEmiCount = l.TotalEMIs -
                        l.Ledgers
                            .Where(x => !x.IsDeleted && x.EmiNumber != null)
                            .Select(x => x.EmiNumber)
                            .Distinct()
                            .Count(),

                   
                    LastPaymentDate = l.Ledgers
                        .Where(x => !x.IsDeleted && x.Credit > 0)
                        .OrderByDescending(x => x.Date)
                        .Select(x => (DateTime?)x.Date)
                        .FirstOrDefault(),
                })
                .ToListAsync();


            // Pending Loan Transfer Check

            var pendingLoanTransfers = await _context.LoanMasters
    .Where(l =>
        l.MemberId == member.Id &&     
        !l.IsClosed &&
        !_context.BankTransactions.Any(t => t.LoanId == l.Id)
    )
    .Include(l => l.Member)
    .Select(l => new
    {
        LoanId = l.Id,
        MemberCode = l.Member.MemberCode,
        MemberName = l.Member.MemberFullName,
        LoanAmount = l.LoanAmount,
        Date = l.TranstionDate
    })
    .ToListAsync();

            ViewBag.PendingLoanTransfers = pendingLoanTransfers;



            ViewBag.TotalLoanTaken = totalLoanTaken;
            ViewBag.TotalEmergencyLoan = totalEmergencyLoan;
            ViewBag.CurrentEmergencyLoan = currentEmergencyLoan;
            ViewBag.TotalActiveLoans = totalActiveLoans;


            ViewBag.EmergencyLoanSummaries = emergencyLoanSummaries;
            ViewBag.EmergencyUpcomingPayments = emergencyUpcomingList;

            ViewBag.ShareBalance = shareBalance;
            ViewBag.CompulsoryBalance = cdBalance; 
            ViewBag.OtherDepositBalance = otherDepositBalance;
            ViewBag.RecentShareLedgers = shareLedgers
                .OrderByDescending(x => x.Date)
                .Take(5)
                .ToList();

            ViewBag.BankAccountId = bank?.BankAccountId;
            ViewBag.PaidToday = paidToday;
            ViewBag.Member = member;
            ViewBag.UpcomingPayments = upcomingList;
            ViewBag.FDTransactions = fdTransactions;
            ViewBag.Member = member;
            ViewBag.LoanSummaries = loanSummaries;
            ViewBag.TotalLoanCredit = totalLoanCredit;
            ViewBag.TotalLoanDebit = totalLoanDebit;
            ViewBag.TotalOutstanding = totalOutstanding;
            ViewBag.TotalLoans = totalLoans;
            ViewBag.TotalBankAccounts = totalBankAccounts;
            ViewBag.TotalBalance = totalBalance;
            ViewBag.TotalLoanAmount = totalLoanAmount;
            ViewBag.TotalPayable = totalPayable;
            ViewBag.TotalInterest = totalInterest;
            ViewBag.RecentLedger = recentLedger;
            ViewBag.RecentTransactions = recentTransactions;
            //ViewBag.LoanList = member.LoanMasters;
            ViewBag.LoanList = member.LoanMasters.Select(l => new
            {
                l.Id,
                l.LoanAmount,
                l.InterestRate,
                l.DurationMonths,
                l.MonthlyEMI,
                l.TotalInterest,
                l.TotalPayable,
                TotalPaid = l.TotalPaid,
                RemainingBalance = l.TotalPayable - l.TotalPaid,
                l.StartDate,
                l.EndDate,
                l.IsClosed,
                l.IsActive
            }).ToList();



            return View();
        }




        public async Task<IActionResult> GetMemberFDs(int memberId)
        {
            var fds = await _context.FDMasters
                .Where(f => f.MemberId == memberId)
                .Select(f => new { f.Id, Display = $"FD-{f.Id} | Balance: ₹{f.CurrentBalance}" })
                .ToListAsync();

            return Json(fds);
        }


        [HttpGet]
        public IActionResult GetMemberInfo(int id)
        {
            var member = _context.Members
                .Include(m => m.LoanMasters)
                .FirstOrDefault(m => m.Id == id);

            if (member == null)
                return NotFound();

            return Json(new
            {
                name = member.MemberFullName,
                code = member.MemberCode,
                contact = member.MobileNumber,
                activeLoans = member.LoanMasters.Count(l => !l.IsClosed)
              
            });
        }


        //public async Task<IActionResult> GetMemberFDs(int memberId)
        //{
        //    var fds = await _context.FDMasters
        //        .Where(f => f.MemberId == memberId)
        //        .Select(f => new { f.Id, Display = $"FD-{f.Id} | Balance: ₹{f.CurrentBalance}" })
        //        .ToListAsync();

        //    return Json(fds);
        //}







        public async Task<IActionResult> Ledger(int memberId)
        {
            var member = await _context.Members.FindAsync(memberId);


         

            var shareLedger = await _context.ShareLedgers
                .Where(x => x.MemberId == memberId && !x.IsDeleted)
                 .OrderBy(x => x.Date).ThenBy(x => x.Id)
                 .Select(x => new MemberLedgerVM
                 {
                     Id = x.Id,
                     Date = x.Date,
                     LedgerType = "Share",

                     Debit = x.Debit,
                     Credit = x.Credit,
                     Balance = x.Balance,

                     InterestRate = x.InterestRateApplied,
                     InterestAmount = x.LastComputedInterestAmount,
                     FinancialYear = x.LastInterestAppliedFinancialYear,
                     Status = x.Status
                 })
               .ToListAsync();


            var cdLedger = await _context.CompulsoryDepositLedgers
                .Where(x => x.MemberId == memberId && !x.IsDeleted)
                .OrderBy(x => x.Date)
                .Select(x => new MemberLedgerVM
                {
                    Id = x.Id,
                    Date = x.Date,
                    LedgerType = "CD",
                    Particulars = x.Particulars,
                    Debit = x.Withdraw,
                    Credit = x.Deposit
                }).ToListAsync();

            
            var odLedger = await _context.OtherDepositLedgers
                .Where(x => x.MemberId == memberId && !x.IsDeleted)
                .OrderBy(x => x.Date)
                .Select(x => new MemberLedgerVM
                {
                    Id = x.Id,
                    Date = x.Date,
                    LedgerType = "OD",
                    Particulars = x.Particulars,
                    Debit = x.Withdraw,
                    Credit = x.Deposit
                }).ToListAsync();

           
            decimal cdBalance = 0;
            foreach (var row in cdLedger)
            {
                cdBalance = cdBalance + row.Credit - row.Debit;
                row.Balance = cdBalance;
            }

            
            decimal odBalance = 0;
            foreach (var row in odLedger)
            {
                odBalance = odBalance + row.Credit - row.Debit;
                row.Balance = odBalance;
            }

        
            var ledger = shareLedger
                .Concat(cdLedger)
                .Concat(odLedger)
                .OrderBy(x => x.Date)
                .ToList();

          
            ViewBag.ShareBalance = shareLedger.LastOrDefault()?.Balance ?? 0;
            ViewBag.CDBalance = cdBalance;
            ViewBag.ODBalance = odBalance;
            ViewBag.Member = member;

            return View(ledger);
        }







        public async Task<IActionResult> GetAllMember(string? status, string? searchMemberId, int page = 1)
        {
            int pageSize = 10;

            var allMembers = await _context.Members
                .Include(m => m.BankAccounts)
                .Include(m => m.LoanMasters)
                .ToListAsync();



            var expiredMembers = allMembers
                .Where(m => m.IsDeleted && m.UpdatedAt.HasValue &&
                            (DateTime.UtcNow - m.UpdatedAt.Value).TotalDays > 45)
                .ToList();

            if (expiredMembers.Any())
            {
                _context.Members.RemoveRange(expiredMembers);
                await _context.SaveChangesAsync();

                TempData["Warning"] = $"{expiredMembers.Count} member(s) permanently deleted (exceeded 45 days limit).";
            }


            IEnumerable<Member> filteredMembers = allMembers;
            
            filteredMembers = filteredMembers.Where(m =>
                m.BankAccounts == null ||
                !m.BankAccounts.Any(b => b.IsSocietyAccount == true)
            );

            switch (status)
            {

                case "active":
                    filteredMembers = allMembers.Where(m => !m.IsDeleted);
                    break;
                case "deleted":
                    filteredMembers = allMembers.Where(m => m.IsDeleted);
                    break;
                default:
                    break;
            }


          
            if (!string.IsNullOrEmpty(searchMemberId))
            {
                filteredMembers = filteredMembers.Where(m =>
                    (!string.IsNullOrEmpty(m.MemberCode) && m.MemberCode.Contains(searchMemberId, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(m.MemberFullName) && m.MemberFullName.Contains(searchMemberId, StringComparison.OrdinalIgnoreCase))
                );
            }


            int totalRecords = filteredMembers.Count();
            int totalPages = (int)Math.Ceiling(totalRecords / (double)pageSize);

            var pagedMembers = filteredMembers
                .OrderBy(m => m.MemberFullName)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();


            ViewBag.CurrentStatus = status ?? "all";
            ViewBag.SearchMemberId = searchMemberId;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
          
            return View(pagedMembers);
        }









        public async Task<IActionResult> MemberDetails(int? id)
        {
            if (id == null) return NotFound();

            var member = await _context.Members
                .Include(m => m.Guarantors)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (member == null) return NotFound();

            return View(member);
        }





        [HttpGet]
        public IActionResult AddMemberCreate()
        {
           
            string generatedId = HttpContext.Session.GetString("GeneratedMemberId");
            if (string.IsNullOrEmpty(generatedId))
            {
                generatedId = "MEM" + DateTime.UtcNow.ToString("yyyyMMddHHmmss");
                HttpContext.Session.SetString("GeneratedMemberId", generatedId);
            }
            ViewBag.MemberCreated = true;
            ViewData["GeneratedMemberId"] = generatedId;

            ModelState.Clear();

            Response.Headers["Cache-Control"] = "no-cache, no-store, must-revalidate";
            Response.Headers["Pragma"] = "no-cache";
            Response.Headers["Expires"] = "0";

            return View();
        }









        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddMemberCreate(Member member)
        {
            try
            {
                
                member.MemberCode = HttpContext.Session.GetString("GeneratedMemberId");
                ModelState.Remove("Email");

                if (ModelState.IsValid)
                {
                    member.Email = string.IsNullOrWhiteSpace(member.Email) ? "NULL" : member.Email;
                    member.IsMemberCreated = true;
                    member.CreatedAt = DateTime.UtcNow;
                    member.IsActive = true;
                    member.CreatedBy = User?.Identity?.Name ?? "Admin";
                    string baseDir = Path.Combine(_hostEnvironment.WebRootPath, "uploads");
                    Directory.CreateDirectory(baseDir);

                    // --- Upload Profile Photo ---
                    if (member.ProfilePhoto != null)
                    {
                        string photoDir = Path.Combine(baseDir, "Photo");
                        Directory.CreateDirectory(photoDir);

                        string fileName = $"{Guid.NewGuid()}_{member.ProfilePhoto.FileName}";
                        string filePath = Path.Combine(photoDir, fileName);

                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await member.ProfilePhoto.CopyToAsync(stream);
                        }

                        member.PhotoPath = "/uploads/Photo/" + fileName;
                    }

                    // --- Upload Aadhaar ---
                    if (member.UploadAdharFile != null)
                    {
                        string adharDir = Path.Combine(baseDir, "Adhar");
                        Directory.CreateDirectory(adharDir);

                        string fileName = $"{Guid.NewGuid()}_{member.UploadAdharFile.FileName}";
                        string filePath = Path.Combine(adharDir, fileName);

                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await member.UploadAdharFile.CopyToAsync(stream);
                        }

                        member.UploadAdhar = "/uploads/Adhar/" + fileName;
                    }

                    // --- Upload PAN ---
                    if (member.UploadPanCardFile != null)
                    {
                        string panDir = Path.Combine(baseDir, "Pancard");
                        Directory.CreateDirectory(panDir);

                        string fileName = $"{Guid.NewGuid()}_{member.UploadPanCardFile.FileName}";
                        string filePath = Path.Combine(panDir, fileName);

                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await member.UploadPanCardFile.CopyToAsync(stream);
                        }

                        member.UploadPanCard = "/uploads/Pancard/" + fileName;
                    }

                    // --- Upload Residential ---
                    if (member.UploadResidentialFile != null)
                    {
                        string resDir = Path.Combine(baseDir, "Residential");
                        Directory.CreateDirectory(resDir);

                        string fileName = $"{Guid.NewGuid()}_{member.UploadResidentialFile.FileName}";
                        string filePath = Path.Combine(resDir, fileName);

                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await member.UploadResidentialFile.CopyToAsync(stream);
                        }

                        member.UploadResidential = "/uploads/Residential/" + fileName;
                    }
                    // --- Upload Signature ---
                    if (member.SignaturePhoto != null)
                    {
                        string resDir = Path.Combine(baseDir, "Signature");
                        Directory.CreateDirectory(resDir);

                        string fileName = $"{Guid.NewGuid()}_{member.SignaturePhoto.FileName}";
                        string filePath = Path.Combine(resDir, fileName);

                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await member.SignaturePhoto.CopyToAsync(stream);
                        }

                        member.UplodeSignature = "/uploads/Signature/" + fileName;
                    }
                    // --- Upload Agreement ---
                    if (member.AgreementFile != null)
                    {
                        string resDir = Path.Combine(baseDir, "Agreement");
                        Directory.CreateDirectory(resDir);

                        string fileName = $"{Guid.NewGuid()}_{member.AgreementFile.FileName}";
                        string filePath = Path.Combine(resDir, fileName);

                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await member.AgreementFile.CopyToAsync(stream);
                        }

                        member.UploadAgreement = "/uploads/Agreement/" + fileName;
                    }
                    _context.Add(member);
                    await _context.SaveChangesAsync();

                    _context.SystemNotifications.Add(new SystemNotification
                    {
                        Title = "New Member Registered",
                        Message = $"Member {member.MemberFullName} (Code: {member.MemberCode}) has been successfully registered.",
                        Module = "Member",
                        ReferenceId = member.Id,
                        IsRead = false,
                        CreatedAt = DateTime.Now
                    });
                    await _context.SaveChangesAsync();

                    List<MemberTransaction> entries = new List<MemberTransaction>();

                    //  Membership Joining Fee (100)
                    entries.Add(new MemberTransaction
                    {
                        MemberId = member.Id,
                        Amount = 100,
                        TransactionType = Thrift_Society_Management_PVR_LTD_2026.Models.Members_Model.TransactionType.Debit,
                        Description = "Membership Joining Fee",
                        PaymentMode = Thrift_Society_Management_PVR_LTD_2026.Models.Members_Model.PaymentMode.Cash,
                        LedgerAccount = "Membership Fee",
                        CreatedAt = DateTime.Now
                    });

                    //  Billing Fund (200)
                    entries.Add(new MemberTransaction
                    {
                        MemberId = member.Id,
                        Amount = 200,
                        TransactionType = Thrift_Society_Management_PVR_LTD_2026.Models.Members_Model.TransactionType.Debit,
                        Description = "Initial Billing Fund",
                        PaymentMode = Thrift_Society_Management_PVR_LTD_2026.Models.Members_Model.PaymentMode.Cash,
                        LedgerAccount = "Billing Fund",
                        CreatedAt = DateTime.Now
                    });

                    //  Monthly CD (100)
                    entries.Add(new MemberTransaction
                    {
                        MemberId = member.Id,
                        Amount = 1200,
                        TransactionType = Thrift_Society_Management_PVR_LTD_2026.Models.Members_Model.TransactionType.Debit,
                        Description = "Monthly Contribution (CD)",
                        PaymentMode = Thrift_Society_Management_PVR_LTD_2026.Models.Members_Model.PaymentMode.Cash,
                        LedgerAccount = "Monthly CD",
                        CreatedAt = DateTime.Now
                    });

                   
                    _context.MemberTransactions.AddRange(entries);
                    await _context.SaveChangesAsync();

                  
                    HttpContext.Session.Remove("GeneratedMemberId");
                    ViewBag.MemberCreated = true;
                    TempData["SuccessMessage"] = "Member Create successfully! Now add  Guarantors  Details.";
                    return RedirectToAction("Create", "Guarantors", new { memberId = member.Id });

                }


                ViewData["GeneratedMemberId"] = HttpContext.Session.GetString("GeneratedMemberId");
                return View(member);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in AddMemberCreate: {ex.Message}");
                ViewData["GeneratedMemberId"] = HttpContext.Session.GetString("GeneratedMemberId");
                ModelState.AddModelError(string.Empty, "An unexpected error occurred while processing your request. Please try again.");
                return View(member);
            }
        }












        [HttpGet]
        public JsonResult GetCitiesByState(int stateId)
        {
            var cities = _allserviceclass.GetCitiesByState(stateId);
            return Json(cities);
        }








        [HttpGet]
        public async Task<IActionResult> GetMemberNameByCode(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return Json(new { memberName = "" });

            var member = await _context.Members
                .FirstOrDefaultAsync(m => m.MemberCode == code);

            if (member == null)
                return Json(new { memberName = "" });

            return Json(new { memberName = member.MemberFullName });
        }









        [HttpGet]
        public async Task<IActionResult> UpdateMember(int? id)
        {
            if (id == null) return NotFound();

            var member = await _context.Members.FindAsync(id);
            if (member == null || member.IsDeleted) return NotFound();

            return View(member);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateMember(int id, Member member)
        {
            if (id != member.Id)
                return NotFound();
            ModelState.Remove("ProfilePhoto");
            ModelState.Remove("UploadAdharFile");
            ModelState.Remove("UploadPanCardFile");
            ModelState.Remove("UploadResidentialFile");
            ModelState.Remove("SignaturePhoto");
            ModelState.Remove("AgreementFile");
            ModelState.Remove("MemberCode");
            ModelState.Remove("CreatedBy");
            ModelState.Remove("UpdatedBy");
            if (!ModelState.IsValid)
                return View(member);

            var existingMember = await _context.Members.FindAsync(id);
            if (existingMember == null || existingMember.IsDeleted)
                return NotFound();

            // Update Basic Fields
            existingMember.MemberFullName = member.MemberFullName;
            existingMember.FatherOrHusbandName = member.FatherOrHusbandName;
            existingMember.Gender = member.Gender;
            existingMember.DateOfBirth = member.DateOfBirth;
            existingMember.Address = member.Address;
            existingMember.State = member.State;
            existingMember.PinCode = member.PinCode;
            existingMember.Email = member.Email;
            existingMember.Phone = member.Phone;
            existingMember.MobileNumber = member.MobileNumber;
            existingMember.AadharNumber = member.AadharNumber;
            existingMember.PanCardNumber = member.PanCardNumber;
            existingMember.Education = member.Education;
            existingMember.Occupation = member.Occupation;
            existingMember.Post = member.Post;
            existingMember.MonthlyIncome = member.MonthlyIncome;
            existingMember.OccupationAddress = member.OccupationAddress;
            existingMember.UpdatedAt = DateTime.UtcNow;
            existingMember.UpdatedBy = User?.Identity?.Name ?? "Admin";

            string baseDir = Path.Combine(_hostEnvironment.WebRootPath, "uploads", "members");
            Directory.CreateDirectory(baseDir);

            void DeleteOldFile(string? oldPath)
            {
                if (!string.IsNullOrEmpty(oldPath))
                {
                    string oldFilePath = Path.Combine(_hostEnvironment.WebRootPath, oldPath.TrimStart('/').Replace("/", "\\"));
                    if (System.IO.File.Exists(oldFilePath))
                        System.IO.File.Delete(oldFilePath);
                }
            }

            // Profile Photo
            if (member.ProfilePhoto != null && member.ProfilePhoto.Length > 0)
            {
                DeleteOldFile(existingMember.PhotoPath);
                string photoDir = Path.Combine(baseDir, "Photo");
                Directory.CreateDirectory(photoDir);
                string fileName = $"{Guid.NewGuid()}_{member.ProfilePhoto.FileName}";
                string filePath = Path.Combine(photoDir, fileName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                    await member.ProfilePhoto.CopyToAsync(stream);
                existingMember.PhotoPath = "/uploads/members/Photo/" + fileName;
            }
           

            // Aadhaar Upload
            if (member.UploadAdharFile != null && member.UploadAdharFile.Length > 0)
            {
                DeleteOldFile(existingMember.UploadAdhar);
                string adharDir = Path.Combine(baseDir, "Adhar");
                Directory.CreateDirectory(adharDir);
                string fileName = $"{Guid.NewGuid()}_{member.UploadAdharFile.FileName}";
                string filePath = Path.Combine(adharDir, fileName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                    await member.UploadAdharFile.CopyToAsync(stream);
                existingMember.UploadAdhar = "/uploads/members/Adhar/" + fileName;
            }
         
            // PAN Card Upload
            if (member.UploadPanCardFile != null && member.UploadPanCardFile.Length > 0)
            {
                DeleteOldFile(existingMember.UploadPanCard);
                string panDir = Path.Combine(baseDir, "Pancard");
                Directory.CreateDirectory(panDir);
                string fileName = $"{Guid.NewGuid()}_{member.UploadPanCardFile.FileName}";
                string filePath = Path.Combine(panDir, fileName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                    await member.UploadPanCardFile.CopyToAsync(stream);
                existingMember.UploadPanCard = "/uploads/members/Pancard/" + fileName;
            }
          

            // Residential Proof Upload
            if (member.UploadResidentialFile != null && member.UploadResidentialFile.Length > 0)
            {
                DeleteOldFile(existingMember.UploadResidential);
                string resDir = Path.Combine(baseDir, "Residential");
                Directory.CreateDirectory(resDir);
                string fileName = $"{Guid.NewGuid()}_{member.UploadResidentialFile.FileName}";
                string filePath = Path.Combine(resDir, fileName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                    await member.UploadResidentialFile.CopyToAsync(stream);
                existingMember.UploadResidential = "/uploads/members/Residential/" + fileName;
            }
          
            // Signature Upload
            if (member.SignaturePhoto != null && member.SignaturePhoto.Length > 0)
            {
                DeleteOldFile(existingMember.UplodeSignature);
                string signDir = Path.Combine(baseDir, "Signature");
                Directory.CreateDirectory(signDir);
                string fileName = $"{Guid.NewGuid()}_{member.SignaturePhoto.FileName}";
                string filePath = Path.Combine(signDir, fileName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                    await member.SignaturePhoto.CopyToAsync(stream);
                existingMember.UplodeSignature = "/uploads/members/Signature/" + fileName;
            }
         
            // Agreement Upload
            if (member.AgreementFile != null && member.AgreementFile.Length > 0)
            {
                DeleteOldFile(existingMember.UploadAgreement);
                string agreeDir = Path.Combine(baseDir, "Agreement");
                Directory.CreateDirectory(agreeDir);
                string fileName = $"{Guid.NewGuid()}_{member.AgreementFile.FileName}";
                string filePath = Path.Combine(agreeDir, fileName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                    await member.AgreementFile.CopyToAsync(stream);
                existingMember.UploadAgreement = "/uploads/members/Agreement/" + fileName;
            }
           

            try
            {
                await _context.SaveChangesAsync();

                _context.SystemNotifications.Add(new SystemNotification
                {
                    Title = "Member Updated",
                    Message = $"Member {existingMember.MemberFullName} (Code: {existingMember.MemberCode}) has been successfully updated.",
                    Module = "Member",
                    ReferenceId = existingMember.Id,
                    IsRead = false,
                    CreatedAt = DateTime.Now
                });
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Member updated successfully!";
                return RedirectToAction("MemberDetails", "Members", new { id = existingMember.Id });
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!_context.Members.Any(e => e.Id == existingMember.Id))
                    return NotFound();
                else
                    throw;
            }
        }







        ////  Excel Upload 
        //[HttpGet]
        //public IActionResult UploadExcel()
        //{
        //    return View();
        //}

        //[HttpPost]
        //public async Task<IActionResult> UploadExcel(IFormFile file)
        //{
        //    if (file == null || file.Length == 0)
        //    {
        //        TempData["Error"] = "Please upload a valid Excel file.";
        //        return RedirectToAction("UploadExcel");
        //    }

        //    try
        //    {
        //        ExcelPackage.License = new OfficeOpenXml.LicenseContext(OfficeOpenXml.eLicenseContext.NonCommercial);

        //        using (var stream = new MemoryStream())
        //        {
        //            await file.CopyToAsync(stream);
        //            using (var package = new OfficeOpenXml.ExcelPackage(stream))
        //            {
        //                var worksheet = package.Workbook.Worksheets.FirstOrDefault();
        //                if (worksheet == null)
        //                {
        //                    TempData["Error"] = "Excel file does not contain any worksheet.";
        //                    return RedirectToAction("UploadExcel");
        //                }

        //                int rowCount = worksheet.Dimension.Rows;
        //                int successCount = 0, failCount = 0;

        //                for (int row = 2; row <= rowCount; row++)
        //                {
        //                    try
        //                    {
        //                        string generatedMemberCode = $"MEM{DateTime.UtcNow:yyyyMMddHHmmssfff}{row}";

        //                        var member = new Member
        //                        {
        //                            MemberCode = generatedMemberCode,
        //                            MemberFullName = worksheet.Cells[row, 1].Text?.Trim(),
        //                            FatherOrHusbandName = worksheet.Cells[row, 2].Text?.Trim(),
        //                            Address = worksheet.Cells[row, 3].Text?.Trim(),
        //                            DateOfBirth = DateTime.TryParse(worksheet.Cells[row, 4].Text, out var dob) ? dob : (DateTime?)null,
        //                            JoinDate = DateTime.TryParse(worksheet.Cells[row, 5].Text, out var joinDate) ? joinDate : DateTime.Now,
        //                            Education = worksheet.Cells[row, 6].Text?.Trim(),
        //                            Occupation = worksheet.Cells[row, 7].Text?.Trim(),
        //                            Post = worksheet.Cells[row, 8].Text?.Trim(),
        //                            OccupationAddress = worksheet.Cells[row, 9].Text?.Trim(),
        //                            Phone = worksheet.Cells[row, 10].Text?.Trim(),
        //                            Gender = worksheet.Cells[row, 11].Text?.Trim(),
        //                            Email = worksheet.Cells[row, 12].Text?.Trim(),
        //                            MobileNumber = worksheet.Cells[row, 13].Text?.Trim(),
        //                            MonthlyIncome = worksheet.Cells[row, 14].Text?.Trim(),
        //                            PropertyDetails = worksheet.Cells[row, 15].Text?.Trim(),
        //                            CurrentValue = worksheet.Cells[row, 16].Text?.Trim(),
        //                            // Property_Type = int.TryParse(worksheet.Cells[row, 17].Text, out var propType) ? propType : 0,
        //                            NameOfSuccessor = worksheet.Cells[row, 18].Text?.Trim(),
        //                            AgeOfSuccessor = worksheet.Cells[row, 19].Text?.Trim(),
        //                            Relationship = worksheet.Cells[row, 20].Text?.Trim(),
        //                            AddressOfSuccessor = worksheet.Cells[row, 21].Text?.Trim(),
        //                            AadharNumber = worksheet.Cells[row, 22].Text?.Trim(),
        //                            PanCardNumber = worksheet.Cells[row, 23].Text?.Trim(),
        //                            State = worksheet.Cells[row, 24].Text?.Trim(),
        //                            PinCode = worksheet.Cells[row, 25].Text?.Trim(),
        //                            MemberCodeId = worksheet.Cells[row, 26].Text?.Trim(),
        //                            MemberName = worksheet.Cells[row, 27].Text?.Trim(),
        //                            IsActive = true,
        //                            CreatedAt = DateTime.UtcNow,
        //                            UpdatedAt = DateTime.UtcNow,
        //                            IsDeleted = false
        //                        };

        //                        // Validate mandatory fields
        //                        if (string.IsNullOrWhiteSpace(member.MemberFullName) || string.IsNullOrWhiteSpace(member.AadharNumber))
        //                        {
        //                            failCount++;
        //                            continue;
        //                        }

        //                        _context.Members.Add(member);
        //                        successCount++;
        //                    }
        //                    catch (Exception ex)
        //                    {
        //                        Console.WriteLine($"❌ Error Row {row}: {ex.Message}");
        //                        failCount++;
        //                        continue;
        //                    }
        //                }

        //                await _context.SaveChangesAsync();

        //                TempData["Success"] = $"{successCount} members uploaded successfully! {failCount} failed.";
        //            }
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        TempData["Error"] = $"Unexpected error: {ex.Message}";
        //    }

        //    return RedirectToAction("GetAllMember");
        //}



        //[HttpGet]
        //public async Task<IActionResult> ExportToExcel()
        //{
        //    OfficeOpenXml.ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;

        //    var members = _context.Members.ToList();

        //    using (var package = new OfficeOpenXml.ExcelPackage())
        //    {
        //        var ws = package.Workbook.Worksheets.Add("Members");

        //        // Header Row
        //        string[] headers = new string[]
        //        {
        //            "Id", "MemberCode", "MemberFullName", "PhotoPath", "FatherOrHusbandName",
        //            "Address", "DateOfBirth", "JoinDate", "Education", "Occupation",
        //            "Post", "OccupationAddress", "Phone", "Gender", "Email", "MobileNumber",
        //            "MonthlyIncome", "PropertyDetails", "CurrentValue", "Property_Type",
        //            "NameOfSuccessor", "AgeOfSuccessor", "Relationship", "AddressOfSuccessor",
        //            "AadharNumber", "PanCardNumber", "UploadAdhar", "UploadPanCard",
        //            "UploadResidential", "IsActive", "State", "PinCode", "MemberCodeId",
        //            "MemberName", "CreatedAt", "UpdatedAt", "IsDeleted"
        //        };

        //        for (int i = 0; i < headers.Length; i++)
        //        {
        //            ws.Cells[1, i + 1].Value = headers[i];
        //            ws.Cells[1, i + 1].Style.Font.Bold = true;
        //            ws.Cells[1, i + 1].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
        //            ws.Cells[1, i + 1].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);
        //        }

        //        int row = 2;
        //        foreach (var m in members)
        //        {
        //            ws.Cells[row, 1].Value = m.Id;
        //            ws.Cells[row, 2].Value = m.MemberCode ?? "null";
        //            ws.Cells[row, 3].Value = m.MemberFullName ?? "null";
        //            ws.Cells[row, 4].Value = m.PhotoPath ?? "null";
        //            ws.Cells[row, 5].Value = m.FatherOrHusbandName ?? "null";
        //            ws.Cells[row, 6].Value = m.Address ?? "null";
        //            ws.Cells[row, 7].Value = m.DateOfBirth?.ToString("yyyy-MM-dd") ?? "null";
        //            ws.Cells[row, 8].Value = m.JoinDate.ToString("yyyy-MM-dd");
        //            ws.Cells[row, 9].Value = m.Education ?? "null";
        //            ws.Cells[row, 10].Value = m.Occupation ?? "null";
        //            ws.Cells[row, 11].Value = m.Post ?? "null";
        //            ws.Cells[row, 12].Value = m.OccupationAddress ?? "null";
        //            ws.Cells[row, 13].Value = m.Phone ?? "null";
        //            ws.Cells[row, 14].Value = m.Gender ?? "null";
        //            ws.Cells[row, 15].Value = m.Email ?? "null";
        //            ws.Cells[row, 16].Value = m.MobileNumber ?? "null";
        //            ws.Cells[row, 17].Value = m.MonthlyIncome ?? "null";
        //            ws.Cells[row, 18].Value = m.PropertyDetails ?? "null";
        //            ws.Cells[row, 19].Value = m.CurrentValue ?? "null";
        //            ws.Cells[row, 20].Value = m.Property_Type;
        //            ws.Cells[row, 21].Value = m.NameOfSuccessor ?? "null";
        //            ws.Cells[row, 22].Value = m.AgeOfSuccessor ?? "null";
        //            ws.Cells[row, 23].Value = m.Relationship ?? "null";
        //            ws.Cells[row, 24].Value = m.AddressOfSuccessor ?? "null";
        //            ws.Cells[row, 25].Value = m.AadharNumber ?? "null";
        //            ws.Cells[row, 26].Value = m.PanCardNumber ?? "null";
        //            ws.Cells[row, 27].Value = m.UploadAdhar ?? "null";
        //            ws.Cells[row, 28].Value = m.UploadPanCard ?? "null";
        //            ws.Cells[row, 29].Value = m.UploadResidential ?? "null";
        //            ws.Cells[row, 30].Value = m.IsActive ? "True" : "False";
        //            ws.Cells[row, 31].Value = m.State ?? "null";
        //            ws.Cells[row, 32].Value = m.PinCode ?? "null";
        //            //ws.Cells[row, 33].Value = m.MemberCodeId ?? "null";
        //            //ws.Cells[row, 34].Value = m.MemberName ?? "null";
        //            ws.Cells[row, 35].Value = m.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss");
        //            ws.Cells[row, 36].Value = m.UpdatedAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? "null";
        //            ws.Cells[row, 37].Value = m.IsDeleted ? "True" : "False";
        //            row++;
        //        }

        //        ws.Cells.AutoFitColumns();

        //        var fileBytes = package.GetAsByteArray();
        //        string fileName = $"Members_{DateTime.Now:yyyyMMddHHmmss}.xlsx";

        //        return File(fileBytes,
        //            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        //            fileName);
        //    }
        //}









        private bool MemberExists(int id)
        {
            return _context.Members.Any(e => e.Id == id && !e.IsDeleted);
        }





        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var member = await _context.Members
                .Include(m => m.State)
               
                .FirstOrDefaultAsync(m => m.Id == id && !m.IsDeleted);

            if (member == null)
                return NotFound();

            return View(member);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var member = await _context.Members.FindAsync(id);

            if (member == null)
                return NotFound();


            bool hasFD = await _context.FDMasters
                   .AnyAsync(x => x.MemberId == id &&
                    (x.Status == FDStatus.Active || x.Status == FDStatus.Matured));

            bool hasLoan = await _context.LoanMasters
                .AnyAsync(x => x.MemberId == id && !x.IsDeleted);

       
            bool hasShareMoney = await _context.ShareLedgers
                .AnyAsync(x => x.MemberId == id && !x.IsDeleted);

           
            bool hasEmergencyLoan = await _context.EmergencyLoans
                .AnyAsync(x => x.MemberId == id && !x.IsDeleted);

            if (hasFD || hasLoan || hasShareMoney || hasEmergencyLoan)
            {
                TempData["error"] = "Member cannot be deleted because financial records exist.";
                return RedirectToAction(nameof(GetAllMember));
            }

            member.IsDeleted = true;
            _context.Members.Update(member);

            await _context.SaveChangesAsync();

            TempData["success"] = "Member deleted successfully";

            return RedirectToAction(nameof(GetAllMember));
        }



        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restore(int id)
        {
            var member = await _context.Members.FindAsync(id);
            if (member == null)
                return NotFound();


            if (member.IsActive && !member.IsDeleted)
            {
                TempData["Warning"] = $"Member '{member.MemberFullName}' is already active.";
                return RedirectToAction(nameof(GetAllMember));
            }


            if (member.UpdatedAt.HasValue)
            {
                var daysSinceDeletion = (DateTime.UtcNow - member.UpdatedAt.Value).TotalDays;
                if (daysSinceDeletion > 45)
                {
                    _context.Members.Remove(member);
                    await _context.SaveChangesAsync();

                    TempData["Error"] = $"Member '{member.MemberFullName}' could not be restored — record permanently deleted (over 45 days old).";
                    return RedirectToAction(nameof(GetAllMember));
                }
            }


            member.IsActive = true;
            member.IsDeleted = false;
            member.UpdatedAt = DateTime.UtcNow;

            _context.Members.Update(member);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Member '{member.MemberFullName}' has been successfully restored!";
            return RedirectToAction(nameof(GetAllMember));
        }




        [HttpGet]
        public async Task<IActionResult> MemberBankDetails([FromQuery] int? memberId, int? id)
        {
            int memberIdToUse = memberId ?? id ?? 0; 
            if (memberIdToUse == 0) return BadRequest();

            var member = await _context.Members.FirstOrDefaultAsync(m => m.Id == memberIdToUse);
            if (member == null) return NotFound();

            var bankAccount = await _context.BankAccounts.FirstOrDefaultAsync(b => b.MemberId == memberIdToUse);
            var cheques = await _context.SecurityCheques.Where(c => c.MemberId == memberIdToUse).ToListAsync();
            var guarantors = await _context.Guarantors.Where(g => g.MemberId == memberIdToUse)
                                                      .Include(g => g.GuarantorMember)
                                                      .Take(4)
                                                      .ToListAsync();
            var transactions = await _context.MemberTransactions
                                             .Where(x => x.MemberId == memberIdToUse)
                                             .OrderByDescending(x => x.TransactionDate)
                                             .ToListAsync();

            var viewModel = new MemberBankViewModel
            {
                Member = member,
                BankAccount = bankAccount,
                SecurityCheques = cheques,
                MemberTransactions = transactions
            };

            ViewBag.Guarantors = guarantors;
            ViewBag.GuarantorAdded = guarantors.Any();
            ViewBag.MemberCreated = true;
            ViewBag.BankAdded = bankAccount != null;
            ViewBag.ChequeAdded = cheques.Any();

            return View(viewModel);
        }





        [HttpGet]
        public async Task<IActionResult> GetMemberIdByCode(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return Json(new { success = false, message = "Member Code is required." });

            var member = await _context.Members
                .FirstOrDefaultAsync(m => m.MemberCode == code && !m.IsDeleted);

            if (member == null)
                return Json(new { success = false, message = "No member found for this code." });


            return Json(new { success = true, id = member.Id });
        }






      

        [HttpGet]
        public async Task<IActionResult> DownloadMemberFullProfilePdf(int memberId)
        {
            if (memberId <= 0)
                return BadRequest("Invalid Member Id");

            var member = await _context.Members
                .Include(m => m.BankAccounts)
                .Include(m => m.FDMasters)
                .Include(m => m.LoanMasters)
                .Include(m => m.ShareLedgers)
                .Include(m => m.CompulsoryDepositLedgers)   
                .Include(m => m.OtherDepositLedgers)        
                .Include(m => m.EmergencyLoans)
                .Include(m => m.EmergencyLoanLedgers)       
                .Include(m => m.SecurityCheques)
                .Include(m => m.Guarantors)
                    .ThenInclude(g => g.GuarantorMember)     
                .Include(m => m.MemberTransactions)
                .Include(m => m.BankTransactions)
                .FirstOrDefaultAsync(m => m.Id == memberId);

            if (member == null)
                return NotFound("Member not found");

            ViewBag.BaseUrl = $"{Request.Scheme}://{Request.Host}";

            var vm = new MemberBankViewModel
            {
                Member = member,
                MemberFullName = member.MemberFullName,
               
                BankAccounts = member.BankAccounts.ToList(),
                SecurityCheques = member.SecurityCheques.ToList(),
                MemberTransactions = member.MemberTransactions.ToList(),
                BankTransactions = member.BankTransactions.ToList(),
            };

           
            var htmlContent = await RenderViewToStringAsync(
                "/Views/Members/DownloadMemberFullProfilePdf.cshtml", vm);

            var doc = new HtmlToPdfDocument
            {
                   GlobalSettings =
                   {
                      PaperSize   = PaperKind.A4,
                      Orientation = Orientation.Portrait,
                      Margins     = new MarginSettings { Top = 8, Bottom = 8, Left = 10, Right = 10, Unit = Unit.Millimeters }
                   },

                   Objects =
            {
            new ObjectSettings
                   {
                     HtmlContent  = htmlContent,
                     WebSettings  = { DefaultEncoding = "utf-8" },
                     LoadSettings = { BlockLocalFileAccess = false }
                   }
            }
            };

            var pdf = _converter.Convert(doc);

           

            return File(
                pdf,
                "application/pdf",
                $"Member_{member.MemberCode}_{member.MemberFullName.Replace(" ", "_")}_FullProfile.pdf"
            );
        }












        //public async Task<IActionResult> MemberBankDetails(string memberId)
        //{
        //    if (string.IsNullOrEmpty(memberId))
        //        return NotFound();


        //    var member = await _context.Members
        //        .Include(m => m.City)
        //        .Include(m => m.State)
        //        .FirstOrDefaultAsync(m => m.MemberId == memberId);

        //    if (member == null)
        //        return NotFound();


        //    var bankAccount = await _context.BankAccounts
        //        .FirstOrDefaultAsync(b => b.MemberId == memberId);


        //    var viewModel = new MemberBankViewModel
        //    {
        //        Member = member,
        //        BankAccount = bankAccount
        //    };

        //    return View(viewModel);
        //}












        private async Task<string> RenderViewToStringAsync(string viewPath, object model)
        {
            var actionContext = new ActionContext(HttpContext, RouteData, ControllerContext.ActionDescriptor, ModelState);

            using (var sw = new StringWriter())
            {

                var viewResult = _viewEngine.GetView(executingFilePath: null, viewPath: viewPath, isMainPage: true);


                if (viewResult.View == null)
                {
                    viewResult = _viewEngine.FindView(actionContext, viewPath, isMainPage: true);
                }

                if (viewResult.View == null)
                {

                    var searchedLocations = viewResult?.SearchedLocations ?? new List<string>();
                    var locations = string.Join(Environment.NewLine, searchedLocations);
                    throw new FileNotFoundException($"❌ View file not found at: {viewPath}{Environment.NewLine}Searched locations:{Environment.NewLine}{locations}");
                }

                var viewDictionary = new ViewDataDictionary(new EmptyModelMetadataProvider(), ModelState)
                {
                    Model = model
                };

                var viewContext = new ViewContext(
                    actionContext,
                    viewResult.View,
                    viewDictionary,
                    new TempDataDictionary(HttpContext, _tempDataProvider),
                    sw,
                    new HtmlHelperOptions()
                );

                await viewResult.View.RenderAsync(viewContext);
                return sw.ToString();
            }
        }




    }
}

