using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Bank_Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Emergency_Loan;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Thrift_Society_Management_PVR_LTD_2026.Models.Emergency_Loan
{
    // ── MAIN LEDGER VM ───────────────────────────────────────────────────────────
    public class EmergencyLoanLedgerVM
    {
        public int LoanId { get; set; }
        public Member? Member { get; set; }
        public string? MemberName { get; set; }
        public string? MemberCode { get; set; }

        public decimal LoanAmount { get; set; }
        public decimal MonthlyEMI { get; set; }
        public decimal TotalPayable { get; set; }
        public decimal TotalPenalty { get; set; }
        public decimal Remaining { get; set; }
        public decimal TotalPaid { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public LoanStatus Status { get; set; }
        public bool IsClosed { get; set; }

        public List<EmergencyLoanLedgerRow> Ledgers { get; set; } = new();
        public List<EmergencyLoanEMIScheduleRow> EMISchedule { get; set; } = new();
        public List<BankTransaction> BankTransactions { get; set; } = new();
        public List<BankAccount>? MemberBankAccounts { get; set; }

        // Backing field allows explicit assignment while preserving computed default
        private decimal? _totalPaidOverride;

            //  Credit = actual payment received
        //public decimal TotalPaid =>
        //    Ledgers.Where(x => x.Credit > 0).Sum(x => x.Credit);

        public int PaidEMICount =>
            EMISchedule.Count(x => x.IsPaid || x.RemainingForEMI <= 0);
    }

    // ── LEDGER ROW ───────────────────────────────────────────────────────────────
    public class EmergencyLoanLedgerRow
    {
        public int Id { get; set; }
        public DateTime Date { get; set; }
        public DateTime? DueDate { get; set; }
        public int? EmiNumber { get; set; }
        public decimal Debit { get; set; }
        public decimal Credit { get; set; }
        public decimal Penalty { get; set; }
        public decimal Balance { get; set; }
        public string? PaymentMode { get; set; }
        public string? Particulars { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    // ── EMI SCHEDULE ROW ─────────────────────────────────────────────────────────
    public class EmergencyLoanEMIScheduleRow
    {
        public int EMI_No { get; set; }
        public int EMINumber { get; set; }
        public DateTime DueDate { get; set; }

        public decimal OpeningBalance { get; set; }
        public decimal EMIAmount { get; set; }
        public decimal InterestAmount { get; set; }
        public decimal PrincipalAmount { get; set; }

        public decimal PaidAmount { get; set; }
        public decimal PenaltyAmount { get; set; }
        public decimal PenaltyPaid { get; set; }

        public decimal ClosingBalance { get; set; }

        public string? PaymentMode { get; set; }
        public DateTime? PaidDate { get; set; }
       
        
        public decimal RemainingForEMI =>
            Math.Max(0m, EMIAmount - PaidAmount);

        public bool IsPaid => RemainingForEMI <= 0;
        public bool IsPartial => PaidAmount > 0 && PaidAmount < EMIAmount;
        public bool IsOverdue => DueDate.Date < DateTime.Today && !IsPaid;

        public string Status =>
            IsPaid ? "Paid" :
            IsPartial ? "Partial" :
            DueDate.Date == DateTime.Today.Date ? "DueToday" :
            DueDate.Date < DateTime.Today ? "Overdue" :
                                                  "Pending";

        public int DaysOverdue =>
            IsOverdue ? (DateTime.Today - DueDate.Date).Days : 0;
    }

    // ── EMI SCHEDULE ROW (for EMISchedule action) ────────────────────────────────
    public class EMIScheduleRow
    {
        public int EMINumber { get; set; }
        public DateTime DueDate { get; set; }
        public decimal OpeningBalance { get; set; }
        public decimal EMIAmount { get; set; }
        public decimal InterestAmount { get; set; }
        public decimal PrincipalAmount { get; set; }
        public decimal ClosingBalance { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal PenaltyAmount { get; set; }
        public decimal PenaltyPaid { get; set; }
        public string Status { get; set; } = "Pending";
        public string? PaymentMode { get; set; }
        public DateTime? PaidDate { get; set; }

      
        public decimal Remaining => Math.Max(0, EMIAmount - PaidAmount);
        public decimal TotalDue => Remaining + PenaltyAmount;
        public bool IsFullyPaid => PaidAmount >= EMIAmount;
        public bool IsPartial => PaidAmount > 0 && PaidAmount < EMIAmount;
        public bool IsOverdue => DateTime.Today > DueDate && !IsFullyPaid;
    }

    // ── DASHBOARD VM ─────────────────────────────────────────────────────────────
    public class EmergencyLoanDashboardVM
    {
        public int TotalRequests { get; set; }
        public int PendingRequests { get; set; }
        public int ApprovedRequests { get; set; }
        public int RejectedRequests { get; set; }
        public int ActiveLoans { get; set; }
        public int ClosedLoans { get; set; }
        public int DefaultedLoans { get; set; }
        public int DisbursedLoans { get; set; }

        public decimal TotalDisbursed { get; set; }
        public decimal TotalCollected { get; set; }
        public decimal TotalOutstanding { get; set; }
        public decimal TotalPenalty { get; set; }
        public decimal TotalPayable { get; set; }

        public List<RecentRequestRow> RecentRequests { get; set; } = new();
        public List<OverdueEmiRow> OverdueEmis { get; set; } = new();
        public List<StatusCount> StatusBreakdown { get; set; } = new();
        public List<MonthlyData> MonthlyDisbursement { get; set; } = new();
        public List<MonthlyData> MonthlyCollection { get; set; } = new();
    }

    // ── RECENT REQUEST ROW ───────────────────────────────────────────────────────
    public class RecentRequestRow
    {
        public int Id { get; set; }
        public string MemberName { get; set; } = "";
        public string MemberCode { get; set; } = "";
        public decimal LoanAmount { get; set; }
        public LoanStatus Status { get; set; }
        public DateTime RequestedAt { get; set; }
        public string? LeaderName { get; set; }
        public decimal InterestRate { get; set; }
        public int TotalEMIs { get; set; }
    }

    // ── OVERDUE EMI ROW ──────────────────────────────────────────────────────────
    public class OverdueEmiRow
    {
        public int LoanId { get; set; }
        public string MemberName { get; set; } = "";
        public string MemberCode { get; set; } = "";
        public decimal Outstanding { get; set; }
        public decimal Penalty { get; set; }
        public DateTime? DueDate { get; set; }
        public int EMIsPaid { get; set; }
        public int TotalEMIs { get; set; }
    }

    // ── STATUS COUNT ─────────────────────────────────────────────────────────────
    public class StatusCount
    {
        public string Label { get; set; } = "";
        public int Count { get; set; }
        public string Color { get; set; } = "";
    }

    // ── MONTHLY DATA ─────────────────────────────────────────────────────────────
    public class MonthlyData
    {
        public string Month { get; set; } = "";
        public decimal Amount { get; set; }
    }

    // ── PENDING EMI VM ───────────────────────────────────────────────────────────
    public class PendingEMIViewModel
    {
        public int LoanId { get; set; }
        public int MemberId { get; set; }
        public string MemberName { get; set; } = string.Empty;
        public decimal EMIAmount { get; set; }
        public DateTime DueDate { get; set; }
        public int OverdueDays { get; set; }
        public decimal PenaltyAmount { get; set; }
        public decimal TotalDue { get; set; }
        public int PaidEMIs { get; set; }
        public int RemainingEMIs { get; set; }
        public int TotalEMIs { get; set; }

        public string SeverityClass =>
            OverdueDays >= 30 ? "danger" :
            OverdueDays >= 15 ? "warning" :
            OverdueDays > 0 ? "info" : "success";

        public string SeverityLabel =>
            OverdueDays >= 30 ? "Critical" :
            OverdueDays >= 15 ? "High" :
            OverdueDays > 0 ? "Overdue" : "Due Today";
    }
}