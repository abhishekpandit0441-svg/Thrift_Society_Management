using System;
using System.Collections.Generic;
using System.Linq;
using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Bank_Account_Model;

namespace Thrift_Society_Management_PVR_LTD_2026.Models.Emergency_Loan
{
    public class EmergencyLoanDetailsVM
    {
        // ── Core Loan Object ─────────────────────────────────────────────
        public EmergencyLoan Loan { get; set; } = new();

        // ── Collections (populated by controller) ────────────────────────
        public List<EmergencyLoanLedger> Ledgers { get; set; } = new();
        public List<EmergencyLoanEMIScheduleRow> Schedule { get; set; } = new();
        public List<BankTransaction> BankTransactions { get; set; } = new();

        // ── Delegated: Member Info ────────────────────────────────────────
        public Member? Member => Loan.Member;
        public Member? Guarantor => Loan.Guarantor;
        public string? MemberName => Loan.Member?.MemberFullName;
        public string? MemberCode => Loan.Member?.MemberCode;

        // ── Delegated: Loan Basic Info ────────────────────────────────────
        public int Id => Loan.Id;
        public decimal LoanAmount => Loan.LoanAmount;
        public decimal? ApprovedAmount => Loan.ApprovedAmount;
        public decimal EffectivePrincipal => Loan.EffectivePrincipal;
        public decimal InterestRate => Loan.InterestRate;
        public decimal InterestAmount => Loan.InterestAmount;
        public decimal MonthlyEMI => Loan.MonthlyEMI;
        public decimal TotalPayable => Loan.TotalPayable;
        public int TotalEMIs => Loan.TotalEMIs;
        public string Reason => Loan.Reason;
        public string? DocumentPath => Loan.DocumentPath;

        // ── Delegated: Dates ──────────────────────────────────────────────
        public DateTime StartDate => Loan.StartDate;
        public DateTime EndDate => Loan.EndDate;
        public DateTime? RepaymentStartDate => Loan.RepaymentStartDate;
        public DateTime CreatedAt => Loan.CreatedAt;
        public DateTime? UpdatedAt => Loan.UpdatedAt;

        // ── Delegated: Status & Flags ─────────────────────────────────────
        public LoanStatus Status => Loan.Status;
        public bool IsClosed => Loan.IsClosed;
        public bool IsActive => Loan.IsActive;

        // ── Delegated: Audit ──────────────────────────────────────────────
        public string? CreatedBy => Loan.CreatedBy;
        public string? UpdatedBy => Loan.UpdatedBy;

        // ── Delegated: Computed Financials ────────────────────────────────
        public decimal TotalAmountPaid => Loan.TotalAmountPaid;
        public decimal RemainingBalance => Loan.RemainingBalance;
        public decimal TotalPenalty => Loan.TotalPenalty;

        // ── Delegated: EMI Counts ─────────────────────────────────────────
        public int FullyPaidEmiCount => Loan.FullyPaidEmiCount;
        public int PartiallyPaidEmiCount => Loan.PartiallyPaidEmiCount;
        public int PendingEmiCount => Loan.PendingEmiCount;

        // ── Delegated: EMI Lookup ─────────────────────────────────────────
        public Dictionary<int, decimal> PaidPerEmi => Loan.PaidPerEmi;
        public decimal GetEmiDue(int emiNumber) => Loan.GetEmiDue(emiNumber);

        // ── Computed: Progress ────────────────────────────────────────────
        public double PaidPercentage =>
            TotalEMIs > 0
                ? Math.Round((double)FullyPaidEmiCount / TotalEMIs * 100, 1)
                : 0;
    }
}