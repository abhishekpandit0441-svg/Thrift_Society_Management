using Thrift_Society_Management_PVR_LTD_2026.Models.Bank_Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.FD_Master_Model;

namespace Thrift_Society_Management_PVR_LTD_2026.Models.FD_Master_Model
{
    public class FDWithdrawVM
    {
        public BankTransaction BankTransaction { get; set; } = new BankTransaction();
        public FDMaster FDMaster { get; set; } = new FDMaster();
    }
    public class FDDashboardVM
    {
        // ── Request Counts ───────────────────────────────────
        public int TotalRequests { get; set; }
        public int PendingRequests { get; set; }
        public int PaymentReceivedReqs { get; set; }
        public int VerifiedRequests { get; set; }
        public int RejectedRequests { get; set; }

        // ── FD Counts ────────────────────────────────────────
        public int TotalFDs { get; set; }
        public int ActiveFDs { get; set; }
        public int MaturedFDs { get; set; }
        public int ClosedFDs { get; set; }
        public int AutoRenewalFDs { get; set; }
        public int MaturingThisMonth { get; set; }

        // ── Withdrawal Counts ────────────────────────────────
        public int TotalWithdrawals { get; set; }
        public int PendingWithdrawals { get; set; }
        public int ApprovedWithdrawals { get; set; }
        public int PaidWithdrawals { get; set; }
        public int RejectedWithdrawals { get; set; }

        // ── Financial Summary ────────────────────────────────
        public decimal TotalPrincipal { get; set; }
        public decimal TotalActivePrincipal { get; set; }
        public decimal TotalMaturityAmount { get; set; }
        public decimal TotalAccruedInterest { get; set; }
        public decimal TotalWithdrawn { get; set; }   // sum of NetPayout on Paid withdrawals
        public decimal TotalPenaltyCharged { get; set; }
        public decimal AvgInterestRate { get; set; }
        public decimal AvgTenureMonths { get; set; }

        // ── Interest Type Split ──────────────────────────────
        public int SimpleInterestCount { get; set; }
        public int CompoundInterestCount { get; set; }

        // ── Payment Mode breakdown ───────────────────────────
        public int CashCount { get; set; }
        public int UpiCount { get; set; }
        public int BankTransferCount { get; set; }
        public int ChequeCount { get; set; }

        // ── Recent Requests (latest 8) ───────────────────────
        public List<FDRequestRow> RecentRequests { get; set; } = new();

        // ── Maturing Soon (next 3 months) ────────────────────
        public List<FDMaturingRow> MaturingSoon { get; set; } = new();

        // ── Active FDs (latest 6) ────────────────────────────
        public List<FDActiveRow> ActiveFDList { get; set; } = new();

        // ── Pending Withdrawals ──────────────────────────────
        public List<FDWithdrawalRow> PendingWithdrawalList { get; set; } = new();

        // ── Monthly FD Created (last 6 mo) ───────────────────
        public List<MonthFDStat> MonthlyFDCreated { get; set; } = new();

        // ── Status breakdown ─────────────────────────────────
        public List<FDStatusStat> StatusBreakdown { get; set; } = new();
    }

    public class FDRequestRow
    {
        public int Id { get; set; }
        public string MemberName { get; set; } = "";
        public string MemberCode { get; set; } = "";
        public decimal Amount { get; set; }
        public int TenureMonths { get; set; }
        public decimal InterestRate { get; set; }
        public FDRequestStatus Status { get; set; }
        public PaymentMode PaymentMode { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? LeaderName { get; set; }
    }

    public class FDMaturingRow
    {
        public int FDId { get; set; }
        public string FDNumber { get; set; } = "";
        public string MemberName { get; set; } = "";
        public string MemberCode { get; set; } = "";
        public decimal PrincipalAmount { get; set; }
        public decimal? MaturityAmount { get; set; }
        public DateTime MaturityDate { get; set; }
        public int DaysLeft { get; set; }
        public decimal InterestRate { get; set; }
        public bool IsAutoRenewal { get; set; }
    }

    public class FDActiveRow
    {
        public int FDId { get; set; }
        public string FDNumber { get; set; } = "";
        public string MemberName { get; set; } = "";
        public string MemberCode { get; set; } = "";
        public decimal PrincipalAmount { get; set; }
        public decimal? MaturityAmount { get; set; }
        public decimal? AccruedInterest { get; set; }
        public decimal InterestRate { get; set; }
        public int TenureMonths { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime? MaturityDate { get; set; }
        public bool IsAutoRenewal { get; set; }
        public string? CalcType { get; set; }
    }

    public class FDWithdrawalRow
    {
        public int Id { get; set; }
        public string MemberName { get; set; } = "";
        public string MemberCode { get; set; } = "";
        public string FDNumber { get; set; } = "";
        public decimal RequestAmount { get; set; }
        public decimal NetPayout { get; set; }
        public decimal PenaltyAmount { get; set; }
        public FDWithdrawalStatus Status { get; set; }
        public DateTime RequestedAt { get; set; }
        public string? ActionBy { get; set; }
    }

    public class MonthFDStat
    {
        public string Month { get; set; } = "";
        public int Count { get; set; }
        public decimal Amount { get; set; }
    }

    public class FDStatusStat
    {
        public string Label { get; set; } = "";
        public int Count { get; set; }
        public string Color { get; set; } = "";
    }

}
