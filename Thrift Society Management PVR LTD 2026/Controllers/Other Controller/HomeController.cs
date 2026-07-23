using Thrift_Society_Management_PVR_LTD_2026.Data;
using Thrift_Society_Management_PVR_LTD_2026.Models;
using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.FD_Master_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Member_ShareMoney_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Members_Model;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

using PaymentMode = Thrift_Society_Management_PVR_LTD_2026.Models.FD_Master_Model.PaymentMode;

namespace Thrift_Society_Management_PVR_LTD_2026.Controllers
{
    [Authorize(AuthenticationSchemes = "MyCookieAuth")]
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ApplicationDbContext _context;
        public HomeController(ILogger<HomeController> logger,ApplicationDbContext context)
        {
            _logger = logger;
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> BankDetailsDashboard()
        {
            var vm = new MemberDashboardVM();

           
            var members = await _context.Members
                .Where(m => !m.IsDeleted)
                .Include(m => m.LoanMasters.Where(l => !l.IsDeleted))
                    .ThenInclude(l => l.MemberLoanLedgers)
                .Include(m => m.EmergencyLoans.Where(e => !e.IsDeleted))
                .Include(m => m.FDMasters)
                .Include(m => m.ShareLedgers)
                .Include(m => m.CompulsoryDepositLedgers)
                .Include(m => m.OtherDepositLedgers)
                .ToListAsync();

           
            var today = DateTime.Today;
            var monthStart = new DateTime(today.Year, today.Month, 1);

            vm.TotalMembers = members.Count;
            vm.ActiveMembers = members.Count(m => m.IsActive);
            vm.InactiveMembers = members.Count(m => !m.IsActive);
            vm.NewThisMonth = members.Count(m => m.JoinDate >= monthStart);

          
            vm.StepOneDone = members.Count(m => m.IsMemberCreated);
            vm.StepTwoDone = members.Count(m => m.HasBankAccount);
            vm.StepThreeDone = members.Count(m => m.HasSecurityCheques);
            vm.FullyCompleted = members.Count(m => m.IsMemberCreated && m.HasBankAccount && m.HasSecurityCheques);
            vm.PendingSetup = members.Count(m => !(m.IsMemberCreated && m.HasBankAccount && m.HasSecurityCheques));

          
            vm.MaleCount = members.Count(m => (m.Gender ?? "").ToLower() == "male");
            vm.FemaleCount = members.Count(m => (m.Gender ?? "").ToLower() == "female");
            vm.OtherGenderCount = members.Count(m => !string.IsNullOrEmpty(m.Gender)
                                    && m.Gender.ToLower() != "male" && m.Gender.ToLower() != "female");

           
            vm.TotalActiveLoanAmount = members.SelectMany(m => m.LoanMasters.Where(l => l.IsActive && !l.IsClosed)).Sum(l => l.LoanAmount);
            vm.TotalLoanOutstanding = members.SelectMany(m => m.LoanMasters.Where(l => l.IsActive && !l.IsClosed)).Sum(l => l.RemainingBalance);
            vm.TotalEmergencyLoanAmount = members.SelectMany(m => m.EmergencyLoans.Where(e => e.IsActive && !e.IsClosed)).Sum(e => e.LoanAmount);

            vm.TotalFDAmount = members.SelectMany(m => m.FDMasters).Sum(f => f.PrincipalAmount);
            vm.TotalShareAmount = members.SelectMany(m => m.ShareLedgers).Sum(s => s.Credit);
            vm.TotalCompulsoryDeposit = members.SelectMany(m => m.CompulsoryDepositLedgers).Sum(c => c.Deposit);
            vm.TotalOtherDeposit = members.SelectMany(m => m.OtherDepositLedgers).Sum(o => o.Deposit);

           
            vm.PropResidential = members.Count(m => m.Property_Type == PropertyType.Residential);
            vm.PropCommercial = members.Count(m => m.Property_Type == PropertyType.Commercial);
            vm.PropIndustrial = members.Count(m => m.Property_Type == PropertyType.Industrial);
            vm.PropAgricultural = members.Count(m => m.Property_Type == PropertyType.Agricultural);
            vm.PropOther = members.Count(m => m.Property_Type == PropertyType.Other || m.Property_Type == null);

           
            vm.RecentMembers = members
                .OrderByDescending(m => m.JoinDate)
                .Take(10)
                .Select(m => new MemberRow
                {
                    Id = m.Id,
                    MemberCode = m.MemberCode ?? "—",
                    MemberFullName = m.MemberFullName,
                    Mobile = m.MobileNumber,
                    Email = m.Email,
                    Gender = m.Gender,
                    JoinDate = m.JoinDate,
                    IsActive = m.IsActive,
                    IsMemberCreated = m.IsMemberCreated,
                    HasBankAccount = m.HasBankAccount,
                    HasSecurityCheques = m.HasSecurityCheques,
                    PhotoPath = m.PhotoPath,
                    State = m.State
                })
                .ToList();

            vm.ActiveLoanMembers = members
                .Where(m => m.LoanMasters.Any(l => l.IsActive && !l.IsClosed))
                .Select(m => new MemberLoanRow
                {
                    MemberId = m.Id,
                    MemberCode = m.MemberCode ?? "—",
                    MemberFullName = m.MemberFullName,
                    TotalLoans = m.LoanMasters.Count(l => l.IsActive && !l.IsClosed),
                    TotalLoanAmount = m.LoanMasters.Where(l => l.IsActive && !l.IsClosed).Sum(l => l.LoanAmount),
                    Outstanding = m.LoanMasters.Where(l => l.IsActive && !l.IsClosed).Sum(l => l.RemainingBalance),
                    OverdueEMIs = m.LoanMasters.Where(l => l.IsActive && !l.IsClosed).Sum(l => l.OverdueEMIs),
                    TotalELAmount = m.EmergencyLoans.Where(e => e.IsActive && !e.IsClosed).Sum(e => e.LoanAmount)
                })
                .OrderByDescending(x => x.Outstanding)
                .Take(6)
                .ToList();

           
            vm.IncompleteSetup = members
                .Where(m => !(m.IsMemberCreated && m.HasBankAccount && m.HasSecurityCheques))
                .OrderBy(m => m.JoinDate)
                .Take(6)
                .Select(m => new IncompleteRow
                {
                    Id = m.Id,
                    MemberCode = m.MemberCode ?? "—",
                    MemberFullName = m.MemberFullName,
                    IsMemberCreated = m.IsMemberCreated,
                    HasBankAccount = m.HasBankAccount,
                    HasSecurityCheques = m.HasSecurityCheques,
                    JoinDate = m.JoinDate,
                    Mobile = m.MobileNumber
                })
                .ToList();

          
            var sixAgo = new DateTime(today.AddMonths(-5).Year, today.AddMonths(-5).Month, 1);
            var months6 = Enumerable.Range(0, 6).Select(i => sixAgo.AddMonths(i)).ToList();

            var joinersByMonth = members
                .GroupBy(m => new { m.JoinDate.Year, m.JoinDate.Month })
                .ToDictionary(g => g.Key, g => g.Count());

            vm.MonthlyJoiners = months6.Select(d => new MonthJoin
            {
                Month = d.ToString("MMM yy"),
                Count = joinersByMonth.TryGetValue(new { d.Year, d.Month }, out var c) ? c : 0
            }).ToList();

         
            vm.StateStats = members
                .Where(m => !string.IsNullOrWhiteSpace(m.State))
                .GroupBy(m => m.State!)
                .Select(g => new StateStat { State = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .Take(5)
                .ToList();

            return View(vm);
        }


        [HttpGet]
        public async Task<IActionResult> FDDetailsDashboard()
        {
            var vm = new FDDashboardVM();

           
            var requests = await _context.FDRequest
                .Include(r => r.Member)
                .Include(r => r.CreatedByLeader)
                .ToListAsync();

            vm.TotalRequests = requests.Count;
            vm.PendingRequests = requests.Count(r => r.Status == FDRequestStatus.Pending);
            vm.PaymentReceivedReqs = requests.Count(r => r.Status == FDRequestStatus.PaymentReceived);
            vm.VerifiedRequests = requests.Count(r => r.Status == FDRequestStatus.Verified);
            vm.RejectedRequests = requests.Count(r => r.Status == FDRequestStatus.Rejected);

           
            vm.CashCount = requests.Count(r => r.PaymentMode == PaymentMode.Cash);
            vm.UpiCount = requests.Count(r => r.PaymentMode == PaymentMode.UPI);
            vm.BankTransferCount = requests.Count(r => r.PaymentMode == PaymentMode.BankTransfer);
            vm.ChequeCount = requests.Count(r => r.PaymentMode == PaymentMode.Cheque);

           
            var fds = await _context.FDMasters
                .Include(f => f.Member)
                .Include(f => f.Ledgers)
                .ToListAsync();

            var today = DateTime.Today;
            var monthEnd = new DateTime(today.Year, today.Month, DateTime.DaysInMonth(today.Year, today.Month));
            var threeMonths = today.AddMonths(3);

            vm.TotalFDs = fds.Count;
            vm.ActiveFDs = fds.Count(f => f.Status == FDStatus.Active);
            vm.MaturedFDs = fds.Count(f => f.Status == FDStatus.Matured);
            vm.ClosedFDs = fds.Count(f => f.Status == FDStatus.Closed);
            vm.AutoRenewalFDs = fds.Count(f => f.IsAutoRenewal);
            vm.MaturingThisMonth = fds.Count(f => f.Status == FDStatus.Active
                                        && f.MaturityDate.HasValue
                                        && f.MaturityDate.Value >= today
                                        && f.MaturityDate.Value <= monthEnd);

            vm.SimpleInterestCount = fds.Count(f => f.InterestCalculation == InterestCalculationType.Simple);
            vm.CompoundInterestCount = fds.Count(f => f.InterestCalculation == InterestCalculationType.Compound);

         
            vm.TotalPrincipal = fds.Sum(f => f.PrincipalAmount);
            vm.TotalActivePrincipal = fds.Where(f => f.Status == FDStatus.Active).Sum(f => f.PrincipalAmount);
            vm.TotalMaturityAmount = fds.Where(f => f.MaturityAmount.HasValue).Sum(f => f.MaturityAmount ?? 0);
            vm.TotalAccruedInterest = fds.Where(f => f.AccruedInterest.HasValue).Sum(f => f.AccruedInterest ?? 0);

            vm.AvgInterestRate = fds.Any()
               ? Math.Round(fds.Average(f => f.InterestRate), 2)
                        : 0;

            vm.AvgTenureMonths = fds.Any()
                ? Math.Round(fds.Average(f => (decimal)f.TenureMonths), 1)
                : 0;


            var withdrawals = await _context.FDWithdrawalRequests
                .Where(w => !w.IsDeleted)
                .Include(w => w.Member)
                .Include(w => w.FDMaster)
                .ToListAsync();

            vm.TotalWithdrawals = withdrawals.Count;
            vm.PendingWithdrawals = withdrawals.Count(w => w.Status == FDWithdrawalStatus.Pending);
            vm.ApprovedWithdrawals = withdrawals.Count(w => w.Status == FDWithdrawalStatus.Approved);
            vm.PaidWithdrawals = withdrawals.Count(w => w.Status == FDWithdrawalStatus.Paid);
            vm.RejectedWithdrawals = withdrawals.Count(w => w.Status == FDWithdrawalStatus.Rejected);
            vm.TotalWithdrawn = withdrawals.Where(w => w.Status == FDWithdrawalStatus.Paid).Sum(w => w.NetPayout);
            vm.TotalPenaltyCharged = withdrawals.Sum(w => w.PenaltyAmount);
            ViewBag.FDWithdrawalCount = await _context.FDWithdrawalRequests
                .CountAsync(x => x.Status == FDWithdrawalStatus.Pending);

            vm.RecentRequests = requests
                .OrderByDescending(r => r.CreatedAt)
                .Take(8)
                .Select(r => new FDRequestRow
                {
                    Id = r.Id,
                    MemberName = r.Member?.MemberFullName ?? "—",
                    MemberCode = r.Member?.MemberCode ?? "—",
                    Amount = r.Amount,
                    TenureMonths = r.TenureMonths,
                    InterestRate = r.InterestRate,
                    Status = r.Status,
                    PaymentMode = r.PaymentMode,
                    CreatedAt = r.CreatedAt,
                    LeaderName = r.CreatedByLeader?.LeaderName
                })
                .ToList();

          
            vm.MaturingSoon = fds
                .Where(f => f.Status == FDStatus.Active
                         && f.MaturityDate.HasValue
                         && f.MaturityDate.Value >= today
                         && f.MaturityDate.Value <= threeMonths)
                .OrderBy(f => f.MaturityDate)
                .Take(8)
                .Select(f => new FDMaturingRow
                {
                    FDId = f.Id,
                    FDNumber = f.FDNumber,
                    MemberName = f.Member?.MemberFullName ?? "—",
                    MemberCode = f.Member?.MemberCode ?? "—",
                    PrincipalAmount = f.PrincipalAmount,
                    MaturityAmount = f.MaturityAmount,
                    MaturityDate = f.MaturityDate!.Value,
                    DaysLeft = (f.MaturityDate.Value - today).Days,
                    InterestRate = f.InterestRate,
                    IsAutoRenewal = f.IsAutoRenewal
                })
                .ToList();

            
            vm.ActiveFDList = fds
                .Where(f => f.Status == FDStatus.Active)
                .OrderByDescending(f => f.CreatedAt)
                .Take(6)
                .Select(f => new FDActiveRow
                {
                    FDId = f.Id,
                    FDNumber = f.FDNumber,
                    MemberName = f.Member?.MemberFullName ?? "—",
                    MemberCode = f.Member?.MemberCode ?? "—",
                    PrincipalAmount = f.PrincipalAmount,
                    MaturityAmount = f.MaturityAmount,
                    AccruedInterest = f.AccruedInterest,
                    InterestRate = f.InterestRate,
                    TenureMonths = f.TenureMonths,
                    StartDate = f.StartDate,
                    MaturityDate = f.MaturityDate,
                    IsAutoRenewal = f.IsAutoRenewal,
                    CalcType = f.InterestCalculation?.ToString()
                })
                .ToList();

           
            vm.PendingWithdrawalList = withdrawals
                .Where(w => w.Status == FDWithdrawalStatus.Pending || w.Status == FDWithdrawalStatus.Approved)
                .OrderByDescending(w => w.RequestedAt)
                .Take(6)
                .Select(w => new FDWithdrawalRow
                {
                    Id = w.Id,
                    MemberName = w.Member?.MemberFullName ?? "—",
                    MemberCode = w.Member?.MemberCode ?? "—",
                    FDNumber = w.FDMaster?.FDNumber ?? "—",
                    RequestAmount = w.RequestAmount,
                    NetPayout = w.NetPayout,
                    PenaltyAmount = w.PenaltyAmount,
                    Status = w.Status,
                    RequestedAt = w.RequestedAt,
                    ActionBy = w.ActionBy
                })
                .ToList();

         
            var sixAgo = new DateTime(today.AddMonths(-5).Year, today.AddMonths(-5).Month, 1);
            var months6 = Enumerable.Range(0, 6).Select(i => sixAgo.AddMonths(i)).ToList();

            var monthlyFD = fds
                .GroupBy(f => new { f.CreatedAt.Year, f.CreatedAt.Month })
                .ToDictionary(g => g.Key, g => new { Count = g.Count(), Amount = g.Sum(f => f.PrincipalAmount) });

            vm.MonthlyFDCreated = months6.Select(d => new MonthFDStat
            {
                Month = d.ToString("MMM yy"),
                Count = monthlyFD.TryGetValue(new { d.Year, d.Month }, out var v) ? v.Count : 0,
                Amount = monthlyFD.TryGetValue(new { d.Year, d.Month }, out var v2) ? v2.Amount : 0
            }).ToList();

           
            vm.StatusBreakdown = new List<FDStatusStat>
    {
        new() { Label="Pending Req",     Count=vm.PendingRequests,       Color="#f59e0b" },
        new() { Label="Verified",        Count=vm.VerifiedRequests,      Color="#10b981" },
        new() { Label="Rejected Req",    Count=vm.RejectedRequests,      Color="#ef4444" },
        new() { Label="Active FDs",      Count=vm.ActiveFDs,             Color="#6366f1" },
        new() { Label="Matured",         Count=vm.MaturedFDs,            Color="#06b6d4" },
        new() { Label="Closed",          Count=vm.ClosedFDs,             Color="#64748b" },
        new() { Label="Pending W/D",     Count=vm.PendingWithdrawals,    Color="#f43f5e" },
    };

            return View(vm);
        }




        [HttpGet]
        public async Task<IActionResult> ShareDepositeDashboard()
        {
            var vm = new ShareDepositDashboardVM();

            var today = DateTime.Today;
            vm.CurrentFY = today.Month >= 4 ? today.Year + 1 : today.Year; 

          
            var shareLedgers = await _context.ShareLedgers
                .Where(s => !s.IsDeleted)
                .Include(s => s.Member)
                .ToListAsync();

            vm.TotalShareEntries = shareLedgers.Count;
            vm.ActiveShareMembers = shareLedgers.Count(s => s.Status == ShareStatus.Active);
            vm.MaturedShareEntries = shareLedgers.Count(s => s.Status == ShareStatus.Matured);
            vm.ClosedShareEntries = shareLedgers.Count(s => s.Status == ShareStatus.Closed);
            vm.UniqueShareMembers = shareLedgers.Select(s => s.MemberId).Distinct().Count();

            vm.TotalShareCredit = shareLedgers.Sum(s => s.Credit);
            vm.TotalShareDebit = shareLedgers.Sum(s => s.Debit);
            vm.TotalShareBalance = shareLedgers.Sum(s => s.Balance);
            vm.TotalAccruedInterest = shareLedgers.Sum(s => s.AccruedInterest);
            vm.AvgShareInterestRate = shareLedgers.Any()
     ? (decimal)Math.Round(shareLedgers.Average(s => (double)s.InterestRateApplied), 2)
     : 0;

          
            var cdLedgers = await _context.CompulsoryDepositLedgers
                .Where(c => !c.IsDeleted)
                .Include(c => c.Member)
                .ToListAsync();

            vm.TotalCDEntries = cdLedgers.Count;
            vm.UniqueCDMembers = cdLedgers.Where(c => c.MemberId.HasValue).Select(c => c.MemberId!.Value).Distinct().Count();
            vm.TotalCDDeposit = cdLedgers.Sum(c => c.Deposit);
            vm.TotalCDWithdraw = cdLedgers.Sum(c => c.Withdraw);
            vm.TotalCDBalance = cdLedgers.Sum(c => c.Balance);

         
            var odLedgers = await _context.OtherDepositLedgers
                .Where(o => !o.IsDeleted)
                .Include(o => o.Member)
                .ToListAsync();

            vm.TotalODEntries = odLedgers.Count;
            vm.UniqueODMembers = odLedgers.Where(o => o.MemberId.HasValue).Select(o => o.MemberId!.Value).Distinct().Count();
            vm.TotalODDeposit = odLedgers.Sum(o => o.Deposit);
            vm.TotalODWithdraw = odLedgers.Sum(o => o.Withdraw);
            vm.TotalODBalance = odLedgers.Sum(o => o.Balance);

           
            var postings = await _context.ShareInterestPostings.ToListAsync();
            vm.TotalInterestPostings = postings.Count;
            vm.TotalInterestPosted = postings.Sum(p => p.InterestAmount);
            vm.CurrentFYInterestPosted = postings
                .Where(p => p.FinancialYear == vm.CurrentFY)
                .Sum(p => p.InterestAmount);

          
            var batches = await _context.ShareInterestBatches
                .OrderByDescending(b => b.RunAt)
                .Take(5)
                .ToListAsync();

            vm.TotalBatchRuns = await _context.ShareInterestBatches.CountAsync();
            var lastBatch = batches.FirstOrDefault();
            if (lastBatch != null)
            {
                vm.LastBatchRunAt = lastBatch.RunAt;
                vm.LastBatchRunBy = lastBatch.RunBy;
                vm.LastBatchFY = lastBatch.FinancialYear;
                vm.LastBatchMembersCount = lastBatch.TotalMembersProcessed;
            }

            vm.BatchHistory = batches.Select(b => new BatchRow
            {
                Id = b.Id,
                FinancialYear = b.FinancialYear,
                RunAt = b.RunAt,
                TotalMembersProcessed = b.TotalMembersProcessed,
                RunBy = b.RunBy,
                Notes = b.Notes
            }).ToList();

          
            vm.RecentShareLedger = shareLedgers
                .OrderByDescending(s => s.Date)
                .Take(10)
                .Select(s => new ShareLedgerRow
                {
                    Id = s.Id,
                    MemberName = s.Member?.MemberFullName ?? "—",
                    MemberCode = s.Member?.MemberCode ?? "—",
                    Date = s.Date,
                    Credit = s.Credit,
                    Debit = s.Debit,
                    Balance = s.Balance,
                    Particulars = s.Particulars,
                    Status = s.Status,
                    AccruedInterest = s.AccruedInterest,
                    InterestRate = s.InterestRateApplied
                })
                .ToList();

          
            vm.TopShareBalances = shareLedgers
                .GroupBy(s => s.MemberId)
                .Select(g => new MemberShareRow
                {
                    MemberId = g.Key,
                    MemberName = g.First().Member?.MemberFullName ?? "—",
                    MemberCode = g.First().Member?.MemberCode ?? "—",
                    TotalCredit = g.Sum(x => x.Credit),
                    TotalDebit = g.Sum(x => x.Debit),
                    Balance = g.Max(x => x.Balance),
                    AccruedInterest = g.Sum(x => x.AccruedInterest),
                    EntryCount = g.Count(),
                    Status = g.OrderByDescending(x => x.Date).First().Status
                })
                .OrderByDescending(x => x.Balance)
                .Take(6)
                .ToList();

           
            vm.RecentCDEntries = cdLedgers
                .OrderByDescending(c => c.Date)
                .Take(8)
                .Select(c => new CDLedgerRow
                {
                    Id = c.Id,
                    MemberName = c.Member?.MemberFullName ?? "—",
                    MemberCode = c.Member?.MemberCode ?? "—",
                    Date = c.Date,
                    Deposit = c.Deposit,
                    Withdraw = c.Withdraw,
                    Balance = c.Balance,
                    Particulars = c.Particulars,
                    Source = c.Source,
                    FinancialYear = c.FinancialYear
                })
                .ToList();

          
            vm.RecentODEntries = odLedgers
                .OrderByDescending(o => o.Date)
                .Take(8)
                .Select(o => new ODLedgerRow
                {
                    Id = o.Id,
                    MemberName = o.Member?.MemberFullName ?? "—",
                    MemberCode = o.Member?.MemberCode ?? "—",
                    Date = o.Date,
                    Deposit = o.Deposit,
                    Withdraw = o.Withdraw,
                    Balance = o.Balance,
                    Particulars = o.Particulars
                })
                .ToList();

          
            var sixAgo = new DateTime(today.AddMonths(-5).Year, today.AddMonths(-5).Month, 1);
            var months6 = Enumerable.Range(0, 6).Select(i => sixAgo.AddMonths(i)).ToList();

            var shareByMonth = shareLedgers
                .GroupBy(s => new { s.Date.Year, s.Date.Month })
                .ToDictionary(g => g.Key, g => g.Sum(x => x.Credit));

            vm.MonthlyShareCredits = months6.Select(d => new MonthShareStat
            {
                Month = d.ToString("MMM yy"),
                Amount = shareByMonth.TryGetValue(new { d.Year, d.Month }, out var v) ? v : 0
            }).ToList();

            var cdByMonth = cdLedgers
                .GroupBy(c => new { c.Date.Year, c.Date.Month })
                .ToDictionary(g => g.Key, g => g.Sum(x => x.Deposit));

            vm.MonthlyCDCredits = months6.Select(d => new MonthShareStat
            {
                Month = d.ToString("MMM yy"),
                Amount = cdByMonth.TryGetValue(new { d.Year, d.Month }, out var v) ? v : 0
            }).ToList();

           
            vm.StatusBreakdown = new List<ShareStatusStat>
    {
        new() { Label="Active Shares",    Count=vm.ActiveShareMembers,  Color="#10b981" },
        new() { Label="Matured Shares",   Count=vm.MaturedShareEntries, Color="#06b6d4" },
        new() { Label="Closed Shares",    Count=vm.ClosedShareEntries,  Color="#64748b" },
        new() { Label="CD Members",       Count=vm.UniqueCDMembers,     Color="#6366f1" },
        new() { Label="OD Members",       Count=vm.UniqueODMembers,     Color="#f59e0b" },
    };

           
            vm.FYInterestBreakdown = postings
                .GroupBy(p => p.FinancialYear)
                .Select(g => new FYInterestStat
                {
                    FinancialYear = g.Key,
                    TotalInterest = g.Sum(x => x.InterestAmount),
                    MembersCount = g.Select(x => x.MemberId).Distinct().Count()
                })
                .OrderByDescending(x => x.FinancialYear)
                .Take(5)
                .ToList();

            return View(vm);
        }








        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
