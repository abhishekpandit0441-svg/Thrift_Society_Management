using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Thrift_Society_Management_PVR_LTD_2026.Data;
using Thrift_Society_Management_PVR_LTD_2026.Models.FD_Master_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Loan_Model;

namespace Thrift_Society_Management_PVR_LTD_2026.Filters
{
    public class NotificationFilter : IAsyncActionFilter
    {
        private readonly ApplicationDbContext _context;

        public NotificationFilter(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var result = await next();

          
            if (context.Controller is Controller controller)
            {
                var today = DateTime.Today;

                // System Notifications
                var notifications = await _context.SystemNotifications
                    .Where(x => !x.IsRead)
                    .OrderByDescending(x => x.CreatedAt)
                    .Take(10)
                    .ToListAsync();

                // Active Loans
                var allActiveLoans = await _context.LoanMasters
                    .Include(x => x.Member)
                    .Include(x => x.MemberLoanLedgers)
                    .Where(x => !x.IsDeleted && !x.IsClosed && x.IsActive)
                    .ToListAsync();

                // Aaj EMI Due
                var todayEMIDue = allActiveLoans
                    .Where(loan =>
                    {
                        int paidFullEMIs = loan.MemberLoanLedgers
                            .Where(x => x.IsFullEMIPaid && !x.IsDeleted)
                            .Select(x => x.EMINumber)
                            .Distinct()
                            .Count();

                        int currentEMINumber = paidFullEMIs + 1;
                        if (currentEMINumber > loan.DurationMonths) return false;

                        DateTime expectedEMIDate = loan.StartDate.AddMonths(currentEMINumber - 1);
                        return expectedEMIDate.Date == today;
                    })
                    .Select(loan =>
                    {
                        int paidFullEMIs = loan.MemberLoanLedgers
                            .Where(x => x.IsFullEMIPaid && !x.IsDeleted)
                            .Select(x => x.EMINumber)
                            .Distinct()
                            .Count();

                        int currentEMINumber = paidFullEMIs + 1;
                        decimal alreadyPaid = loan.MemberLoanLedgers
                            .Where(x => x.EMINumber == currentEMINumber && !x.IsDeleted)
                            .Sum(x => x.LoanCr);

                        return new
                        {
                            loan.Id,
                            loan.Member!.MemberFullName,
                            loan.Member.MemberCode,
                            loan.MonthlyEMI,
                            AlreadyPaid = alreadyPaid,
                            RemainingEMI = Math.Max(0, loan.MonthlyEMI - alreadyPaid),
                            CurrentEMINumber = currentEMINumber,
                            IsPartiallyPaid = alreadyPaid > 0 && alreadyPaid < loan.MonthlyEMI
                        };
                    })
                    .ToList();

                // Overdue EMI
                var overdueEMIDue = allActiveLoans
                    .Where(loan =>
                    {
                        int paidFullEMIs = loan.MemberLoanLedgers
                            .Where(x => x.IsFullEMIPaid && !x.IsDeleted)
                            .Select(x => x.EMINumber)
                            .Distinct()
                            .Count();

                        int currentEMINumber = paidFullEMIs + 1;
                        if (currentEMINumber > loan.DurationMonths) return false;

                        DateTime expectedEMIDate = loan.StartDate.AddMonths(currentEMINumber - 1);
                        return expectedEMIDate.Date < today;
                    })
                    .Select(loan =>
                    {
                        int paidFullEMIs = loan.MemberLoanLedgers
                            .Where(x => x.IsFullEMIPaid && !x.IsDeleted)
                            .Select(x => x.EMINumber)
                            .Distinct()
                            .Count();

                        int currentEMINumber = paidFullEMIs + 1;
                        DateTime expectedEMIDate = loan.StartDate.AddMonths(currentEMINumber - 1);

                        return new
                        {
                            loan.Id,
                            loan.Member!.MemberFullName,
                            loan.Member.MemberCode,
                            loan.MonthlyEMI,
                            CurrentEMINumber = currentEMINumber,
                            DaysLate = (today - expectedEMIDate).Days,
                            ExpectedDate = expectedEMIDate
                        };
                    })
                    .OrderByDescending(x => x.DaysLate)
                    .ToList();

                controller.ViewBag.Notifications = notifications;
                controller.ViewBag.TodayEMIDue = todayEMIDue;
                controller.ViewBag.OverdueEMIDue = overdueEMIDue;






                // FD Pending Requests
                var pendingFDRequests = await _context.FDRequest
                    .Include(x => x.Member)
                    .Include(x => x.CreatedByLeader)
                    .Where(x => x.Status == FDRequestStatus.Pending)
                    .OrderByDescending(x => x.CreatedAt)
                    .Take(10)
                    .Select(x => new
                    {
                        x.Id,
                        MemberName = x.Member!.MemberFullName,
                        MemberCode = x.Member.MemberCode,
                        x.Amount,
                        x.TenureMonths,
                        x.InterestRate,
                        x.PaymentMode,
                        x.CreatedAt,
                        LeaderName = x.CreatedByLeader != null ? x.CreatedByLeader.LeaderName : "—"
                    })
                    .ToListAsync();

                // FD Payment Received (Verification Pending)
                var fdPaymentReceived = await _context.FDRequest
                    .Include(x => x.Member)
                    .Where(x => x.Status == FDRequestStatus.PaymentReceived)
                    .OrderByDescending(x => x.CreatedAt)
                    .Take(10)
                    .Select(x => new
                    {
                        x.Id,
                        MemberName = x.Member!.MemberFullName,
                        MemberCode = x.Member.MemberCode,
                        x.Amount,
                        x.TenureMonths,
                        x.InterestRate,
                        x.CreatedAt
                    })
                    .ToListAsync();

                // FD Maturing Soon (next 30 days)
                var fdMaturingSoon = await _context.FDMasters
                    .Include(x => x.Member)
                    .Where(x =>
                        x.Status == FDStatus.Active &&
                        x.MaturityDate.HasValue &&
                        x.MaturityDate.Value.Date >= today &&
                        x.MaturityDate.Value.Date <= today.AddDays(30))
                    .OrderBy(x => x.MaturityDate)
                    .Take(10)
                    .Select(x => new
                    {
                        x.Id,
                        x.FDNumber,
                        MemberName = x.Member!.MemberFullName,
                        MemberCode = x.Member.MemberCode,
                        x.PrincipalAmount,
                        x.MaturityAmount,
                        x.MaturityDate,
                        x.InterestRate,
                        x.IsAutoRenewal,
                        DaysLeft = (x.MaturityDate!.Value.Date - today).Days
                    })
                    .ToListAsync();

                // FD Already Matured but Status still Active
                var fdOverdueMaturity = await _context.FDMasters
                    .Include(x => x.Member)
                    .Where(x =>
                        x.Status == FDStatus.Active &&
                        x.MaturityDate.HasValue &&
                        x.MaturityDate.Value.Date < today)
                    .OrderBy(x => x.MaturityDate)
                    .Take(10)
                    .Select(x => new
                    {
                        x.Id,
                        x.FDNumber,
                        MemberName = x.Member!.MemberFullName,
                        MemberCode = x.Member.MemberCode,
                        x.PrincipalAmount,
                        x.MaturityAmount,
                        x.MaturityDate,
                        x.IsAutoRenewal,
                        OverdueDays = (today - x.MaturityDate!.Value.Date).Days
                    })
                    .ToListAsync();

                // FD Pending Withdrawal Requests
                var fdPendingWithdrawals = await _context.FDWithdrawalRequests
                    .Include(x => x.Member)
                    .Include(x => x.FDMaster)
                    .Where(x =>
                        !x.IsDeleted &&
                        (x.Status == FDWithdrawalStatus.Pending ||
                         x.Status == FDWithdrawalStatus.Approved))
                    .OrderByDescending(x => x.RequestedAt)
                    .Take(10)
                    .Select(x => new
                    {
                        x.Id,
                        MemberName = x.Member!.MemberFullName,
                        MemberCode = x.Member.MemberCode,
                        FDNumber = x.FDMaster!.FDNumber,
                        x.RequestAmount,
                        x.NetPayout,
                        x.PenaltyAmount,
                        x.Status,
                        x.RequestedAt
                    })
                    .ToListAsync();

                // ViewBag mein set karo
                controller.ViewBag.FDPendingRequests = pendingFDRequests;
                controller.ViewBag.FDPaymentReceived = fdPaymentReceived;
                controller.ViewBag.FDMaturingSoon = fdMaturingSoon;
                controller.ViewBag.FDOverdueMaturity = fdOverdueMaturity;
                controller.ViewBag.FDPendingWithdrawals = fdPendingWithdrawals;

                // Counts for bell icon badge
                controller.ViewBag.FDAlertCount =
                    pendingFDRequests.Count +
                    fdPaymentReceived.Count +
                    fdMaturingSoon.Count +
                    fdOverdueMaturity.Count +
                    fdPendingWithdrawals.Count;



            }




        }
    }
}