using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using System.ComponentModel.DataAnnotations;
using System.Net.Sockets;

namespace Thrift_Society_Management_PVR_LTD_2026.Models.Member_ShareMoney_Model
{
    public class MemberLedgerVM
    {

        public int Id { get; set; }      

       
        //[Display(Name = "Date")]
        //public DateTime Date { get; set; }

        [Display(Name = "Ledger Type")]
        public string LedgerType { get; set; } = string.Empty;

        [Display(Name = "Particulars")]
        public string? Particulars { get; set; }

        // Amounts
        [Display(Name = "Debit")]
        [DataType(DataType.Currency)]
        public decimal Debit { get; set; }

        [Display(Name = "Credit")]
        [DataType(DataType.Currency)]
        public decimal Credit { get; set; }

        //[Display(Name = "Balance")]
        //[DataType(DataType.Currency)]
        //public decimal Balance { get; set; }

        // Optional – useful for navigation / future
        public int MemberId { get; set; }
        public Member? Member { get; set; }
        public int SourceId { get; set; } // ShareLedgerId / CDLedgerId / OtherLedgerId

        public string SourceTable { get; set; } = string.Empty;

        public decimal InterestRate { get; set; }
        public decimal InterestAmount { get; set; }
        public int? FinancialYear { get; set; }

        // UI helpers
        public bool IsDebit => Debit > 0;
        public bool IsCredit => Credit > 0;

        public string AmountCssClass =>
            Debit > 0 ? "text-red-600" :
            Credit > 0 ? "text-green-600" :
            "text-gray-500";

        // Formatting helpers
        public string DateText => Date.ToString("dd-MM-yyyy");
        public string DebitText => Debit > 0 ? Debit.ToString("0.00") : "-";
        public string CreditText => Credit > 0 ? Credit.ToString("0.00") : "-";
        public string BalanceText => Balance.ToString("0.00");
        public ShareStatus Status { get; set; }
        public ShareLedger Ledger { get; set; }
      
        public SocietyLeader Society { get; set; }

       
        public DateTime Date { get; set; }
        public decimal Deposit { get; set; }
        public decimal Withdraw { get; set; }
        public decimal Balance { get; set; }
       
        public string MemberFullName { get; set; } = "";
        public string MemberCode { get; set; } = "";
        public string? AadhaarNumber { get; set; }
        public string? PanCardNumber { get; set; }

        // Audit
        public string CreatedBy { get; set; } = "";
        public DateTime CreatedAt { get; set; }
    }



    /// <summary>
    /// New dashboard view model to aggregate all share and deposit related stats for the dashboard page. 
    /// This will help in reducing the number of queries and simplify the data retrieval for the dashboard.
    /// </summary>
    public class ShareDepositDashboardVM
    {
        // ── Share Ledger Counts ──────────────────────────────
        public int TotalShareEntries { get; set; }
        public int ActiveShareMembers { get; set; }
        public int MaturedShareEntries { get; set; }
        public int ClosedShareEntries { get; set; }
        public int UniqueShareMembers { get; set; }

        // ── Share Financial ──────────────────────────────────
        public decimal TotalShareCredit { get; set; }
        public decimal TotalShareDebit { get; set; }
        public decimal TotalShareBalance { get; set; }
        public decimal TotalAccruedInterest { get; set; }
        public decimal TotalInterestPosted { get; set; }
        public decimal AvgShareInterestRate { get; set; }

        // ── Compulsory Deposit ───────────────────────────────
        public int TotalCDEntries { get; set; }
        public int UniqueCDMembers { get; set; }
        public decimal TotalCDDeposit { get; set; }
        public decimal TotalCDWithdraw { get; set; }
        public decimal TotalCDBalance { get; set; }

        // ── Other Deposit ────────────────────────────────────
        public int TotalODEntries { get; set; }
        public int UniqueODMembers { get; set; }
        public decimal TotalODDeposit { get; set; }
        public decimal TotalODWithdraw { get; set; }
        public decimal TotalODBalance { get; set; }

        // ── Interest Batch Info ──────────────────────────────
        public int TotalBatchRuns { get; set; }
        public int TotalInterestPostings { get; set; }
        public DateTime? LastBatchRunAt { get; set; }
        public string? LastBatchRunBy { get; set; }
        public int? LastBatchFY { get; set; }
        public int? LastBatchMembersCount { get; set; }

        // ── Current FY Interest ──────────────────────────────
        public decimal CurrentFYInterestPosted { get; set; }
        public int CurrentFY { get; set; }

        // ── Recent Share Ledger (latest 10) ──────────────────
        public List<ShareLedgerRow> RecentShareLedger { get; set; } = new();

        // ── Top Share Balance Members (top 6) ────────────────
        public List<MemberShareRow> TopShareBalances { get; set; } = new();

        // ── Recent CD Entries (latest 8) ─────────────────────
        public List<CDLedgerRow> RecentCDEntries { get; set; } = new();

        // ── Recent Other Deposit (latest 8) ──────────────────
        public List<ODLedgerRow> RecentODEntries { get; set; } = new();

        // ── Interest Batch History (last 5) ──────────────────
        public List<BatchRow> BatchHistory { get; set; } = new();

        // ── Monthly Credits (last 6 months) ──────────────────
        public List<MonthShareStat> MonthlyShareCredits { get; set; } = new();
        public List<MonthShareStat> MonthlyCDCredits { get; set; } = new();

        // ── Status Breakdown ─────────────────────────────────
        public List<ShareStatusStat> StatusBreakdown { get; set; } = new();

        // ── FY Interest Breakdown ─────────────────────────────
        public List<FYInterestStat> FYInterestBreakdown { get; set; } = new();
    }

    public class ShareLedgerRow
    {
        public int Id { get; set; }
        public string MemberName { get; set; } = "";
        public string MemberCode { get; set; } = "";
        public DateTime Date { get; set; }
        public decimal Credit { get; set; }
        public decimal Debit { get; set; }
        public decimal Balance { get; set; }
        public string? Particulars { get; set; }
        public ShareStatus Status { get; set; }
        public decimal AccruedInterest { get; set; }
        public decimal InterestRate { get; set; }
    }

    public class MemberShareRow
    {
        public int MemberId { get; set; }
        public string MemberName { get; set; } = "";
        public string MemberCode { get; set; } = "";
        public decimal TotalCredit { get; set; }
        public decimal TotalDebit { get; set; }
        public decimal Balance { get; set; }
        public decimal AccruedInterest { get; set; }
        public int EntryCount { get; set; }
        public ShareStatus Status { get; set; }
    }

    public class CDLedgerRow
    {
        public int Id { get; set; }
        public string MemberName { get; set; } = "";
        public string MemberCode { get; set; } = "";
        public DateTime Date { get; set; }
        public decimal Deposit { get; set; }
        public decimal Withdraw { get; set; }
        public decimal Balance { get; set; }
        public string? Particulars { get; set; }
        public string? Source { get; set; }
        public int? FinancialYear { get; set; }
    }

    public class ODLedgerRow
    {
        public int Id { get; set; }
        public string MemberName { get; set; } = "";
        public string MemberCode { get; set; } = "";
        public DateTime Date { get; set; }
        public decimal Deposit { get; set; }
        public decimal Withdraw { get; set; }
        public decimal Balance { get; set; }
        public string? Particulars { get; set; }
    }

    public class BatchRow
    {
        public int Id { get; set; }
        public int FinancialYear { get; set; }
        public DateTime RunAt { get; set; }
        public int TotalMembersProcessed { get; set; }
        public string? RunBy { get; set; }
        public string? Notes { get; set; }
    }

    public class MonthShareStat
    {
        public string Month { get; set; } = "";
        public decimal Amount { get; set; }
    }

    public class ShareStatusStat
    {
        public string Label { get; set; } = "";
        public int Count { get; set; }
        public string Color { get; set; } = "";
    }

    public class FYInterestStat
    {
        public int FinancialYear { get; set; }
        public decimal TotalInterest { get; set; }
        public int MembersCount { get; set; }
    }
}
