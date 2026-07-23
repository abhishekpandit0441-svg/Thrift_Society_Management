using Thrift_Society_Management_PVR_LTD_2026.Data;
using Thrift_Society_Management_PVR_LTD_2026.Models.Loan_Model;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static Thrift_Society_Management_PVR_LTD_2026.Models.Loan_Model.EmiScheduleViewModel;

namespace Thrift_Society_Management_PVR_LTD_2026.Controllers.Loan_Master_Controller
{
    public class MemberLoanDashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public MemberLoanDashboardController(ApplicationDbContext context)
        {
            _context = context;
        }


        [HttpGet]
        public async Task<IActionResult> MemberLoanDashboard()
        {
            var vm = new LoanMasterDashboardVM();

           
            var requests = await _context.LoanMasterRequest
                .Include(r => r.Member)
                .Include(r => r.SocietyLeader)
                .ToListAsync();

            vm.TotalRequests = requests.Count;
            vm.PendingRequests = requests.Count(r => r.Status == "Pending");
            vm.ApprovedRequests = requests.Count(r => r.Status == "Approved");
            vm.RejectedRequests = requests.Count(r => r.Status == "Rejected");
            vm.DisbursedRequests = requests.Count(r => r.Status == "Disbursed");

            ViewBag.LoanCount = await _context.LoanMasterRequest
               .CountAsync(x => x.Status == "Pending");
            var loans = await _context.LoanMasters
                .Where(l => !l.IsDeleted)
                .Include(l => l.Member)
                .Include(l => l.MemberLoanLedgers)
                .Include(l => l.BankTransactions)
                .ToListAsync();

            vm.TotalLoans = loans.Count;
            vm.ActiveLoans = loans.Count(l => l.IsActive && !l.IsClosed);
            vm.ClosedLoans = loans.Count(l => l.IsClosed);
            vm.FullyPaidLoans = loans.Count(l => l.IsFullyPaid);
            vm.OverdueLoans = loans.Count(l => l.IsActive && !l.IsClosed && l.OverdueEMIs > 0);

            vm.MonthlyTypeCount = loans.Count(l => l.LoanType == LoanType.Monthly);
            vm.FlexibleTypeCount = loans.Count(l => l.LoanType == LoanType.Flexible);

          
            vm.TotalEMIsDue = loans.Sum(l => l.TotalEMIs);
            vm.TotalEMIsPaid = loans.Sum(l => l.PaidEMIs);
            vm.TotalEMIsPending = loans.Sum(l => l.PendingEMIs);
            vm.TotalOverdueEMIs = loans.Sum(l => l.OverdueEMIs);

           
            vm.TotalLoanDisbursed = loans.Sum(l => l.LoanAmount);
            vm.TotalPayable = loans.Sum(l => l.TotalPayable);
            vm.TotalInterest = loans.Sum(l => l.TotalInterest);
            vm.TotalCollected = loans.Sum(l => l.TotalPaid);
            vm.TotalOutstanding = loans.Where(l => l.IsActive && !l.IsClosed).Sum(l => l.RemainingBalance);
            vm.MonthlyEMIExpected = loans.Where(l => l.IsActive && !l.IsClosed).Sum(l => l.MonthlyEMI);

            vm.TotalPenalty = loans
                .SelectMany(l => l.MemberLoanLedgers.Where(x => !x.IsDeleted))
                .Sum(x => x.Penalty ?? 0);

            vm.CollectionRate = vm.TotalPayable > 0
                ? Math.Round((double)(vm.TotalCollected / vm.TotalPayable) * 100, 1)
                : 0;

           
            vm.RecentRequests = requests
                .OrderByDescending(r => r.RequestedAt)
                .Take(10)
                .Select(r => new LoanRequestRow
                {
                    Id = r.Id,
                    MemberName = r.Member?.MemberFullName ?? "—",
                    MemberCode = r.Member?.MemberCode ?? "—",
                    LoanAmount = r.LoanAmount,
                    InterestRate = r.InterestRate,
                    DurationMonths = r.DurationMonths,
                    Status = r.Status,
                    RequestedAt = r.RequestedAt,
                    LeaderName = r.SocietyLeader?.LeaderName,
                    Reason = r.Reason
                })
                .ToList();

         
            vm.OverdueList = loans
                .Where(l => l.IsActive && !l.IsClosed && l.OverdueEMIs > 0)
                .OrderByDescending(l => l.OverdueEMIs)
                .Take(6)
                .Select(l => new OverdueLoanRow
                {
                    LoanId = l.Id,
                    MemberName = l.Member?.MemberFullName ?? "—",
                    MemberCode = l.Member?.MemberCode ?? "—",
                    LoanAmount = l.LoanAmount,
                    Outstanding = l.RemainingBalance,
                    Penalty = l.MemberLoanLedgers.Where(x => !x.IsDeleted).Sum(x => x.Penalty ?? 0),
                    OverdueEMIs = l.OverdueEMIs,
                    PaidEMIs = l.PaidEMIs,
                    TotalEMIs = l.TotalEMIs,
                    StartDate = l.StartDate
                })
                .ToList();

           
            vm.ActiveLoanList = loans
                .Where(l => l.IsActive && !l.IsClosed)
                .OrderByDescending(l => l.CreatedAt)
                .Take(6)
                .Select(l => new ActiveLoanRow
                {
                    LoanId = l.Id,
                    MemberName = l.Member?.MemberFullName ?? "—",
                    MemberCode = l.Member?.MemberCode ?? "—",
                    LoanAmount = l.LoanAmount,
                    MonthlyEMI = l.MonthlyEMI,
                    Outstanding = l.RemainingBalance,
                    PaidEMIs = l.PaidEMIs,
                    TotalEMIs = l.TotalEMIs,
                    InterestRate = l.InterestRate,
                    StartDate = l.StartDate,
                    LoanType = l.LoanType,
                    IsBankDone = l.IsBankTransferDone
                })
                .ToList();

        
            var sixAgo = new DateTime(DateTime.Today.AddMonths(-5).Year, DateTime.Today.AddMonths(-5).Month, 1);
            var months6 = Enumerable.Range(0, 6).Select(i => sixAgo.AddMonths(i)).ToList();

            var monthlyDisb = loans
                .GroupBy(l => new { l.CreatedAt.Year, l.CreatedAt.Month })
                .ToDictionary(g => g.Key, g => g.Sum(l => l.LoanAmount));

            vm.MonthlyDisb = months6.Select(d => new MonthStat
            {
                Month = d.ToString("MMM yy"),
                Amount = monthlyDisb.TryGetValue(new { d.Year, d.Month }, out var v) ? v : 0
            }).ToList();

            var allLedgers = loans.SelectMany(l => l.MemberLoanLedgers.Where(x => !x.IsDeleted)).ToList();

            var monthlyColl = allLedgers
                .GroupBy(x => new { x.PaymentDate.Year, x.PaymentDate.Month })
                .ToDictionary(g => g.Key, g => g.Sum(x => x.LoanCr));

            vm.MonthlyColl = months6.Select(d => new MonthStat
            {
                Month = d.ToString("MMM yy"),
                Amount = monthlyColl.TryGetValue(new { d.Year, d.Month }, out var v) ? v : 0
            }).ToList();

          
            vm.StatusBreakdown = new List<StatusStat>
    {
        new() { Label="Pending",   Count=vm.PendingRequests,   Color="#f59e0b" },
        new() { Label="Approved",  Count=vm.ApprovedRequests,  Color="#10b981" },
        new() { Label="Rejected",  Count=vm.RejectedRequests,  Color="#ef4444" },
        new() { Label="Disbursed", Count=vm.DisbursedRequests, Color="#06b6d4" },
        new() { Label="Active",    Count=vm.ActiveLoans,       Color="#6366f1" },
        new() { Label="Closed",    Count=vm.ClosedLoans,       Color="#64748b" },
        new() { Label="Overdue",   Count=vm.OverdueLoans,      Color="#f43f5e" },
    };



           
            return View(vm);
        }

    }
}
