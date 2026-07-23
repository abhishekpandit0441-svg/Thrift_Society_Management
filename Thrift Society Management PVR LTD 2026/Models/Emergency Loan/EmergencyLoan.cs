
using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Bank_Account_Model;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Thrift_Society_Management_PVR_LTD_2026.Models.Emergency_Loan;

namespace Thrift_Society_Management_PVR_LTD_2026.Models.Emergency_Loan
{
    public class EmergencyLoan
    {
        [Key]
        public int Id { get; set; }

        [Required, ForeignKey(nameof(Member))]
        public int MemberId { get; set; }
        public virtual Member? Member { get; set; }

        [Required(ErrorMessage = "Loan amount is required")]
        [Column(TypeName = "decimal(18,2)")]
        [Range(1, 5000000)]
        public decimal LoanAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Range(0, 5000000)]
        public decimal? ApprovedAmount { get; set; }

        [Required(ErrorMessage = "Interest rate is required")]
        [Column(TypeName = "decimal(5,2)")]
        [Range(0, 100)]
        public decimal InterestRate { get; set; }

        [Required(ErrorMessage = "Total EMIs is required")]
        [Range(1, 600)]
        public int TotalEMIs { get; set; } = 1;

        [Column(TypeName = "decimal(18,2)")]
        public decimal MonthlyEMI { get; set; }

       
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalPayable { get; set; }

        public DateTime StartDate { get; set; } = DateTime.UtcNow.Date;
        public DateTime EndDate { get; set; }
        public DateTime? RepaymentStartDate { get; set; }

        public int? GuarantorMemberId { get; set; }
        [ForeignKey(nameof(GuarantorMemberId))]
        public virtual Member? Guarantor { get; set; }

        [StringLength(500)]
        public string? DocumentPath { get; set; }

        public LoanStatus Status { get; set; } = LoanStatus.Pending;
        public bool IsClosed { get; set; } = false;
        public bool IsActive { get; set; } = true;

        [Required(ErrorMessage = "Reason is required")]
        [StringLength(500)]
        public string Reason { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
        public string? CreatedBy { get; set; }
        public string? UpdatedBy { get; set; }
        public bool IsDeleted { get; set; } = false;

        public virtual ICollection<EmergencyLoanLedger> Ledgers { get; set; }
            = new List<EmergencyLoanLedger>();
        public virtual ICollection<BankTransaction> BankTransactions { get; set; }
            = new List<BankTransaction>();

      

        [NotMapped]
        public decimal EffectivePrincipal => ApprovedAmount ?? LoanAmount;

       
        [NotMapped]
        public Dictionary<int, decimal> PaidPerEmi
        {
            get
            {
                if (Ledgers == null || !Ledgers.Any())
                    return new Dictionary<int, decimal>();

                return Ledgers
                    .Where(x => !x.IsDeleted && x.EmiNumber.HasValue)
                    .GroupBy(x => x.EmiNumber!.Value)
                    .ToDictionary(
                        g => g.Key,
                        g => g.Sum(x => x.Credit)
                    );
            }
        }

      
        [NotMapped]
        public int FullyPaidEmiCount =>
            PaidPerEmi.Count(kvp => kvp.Value >= MonthlyEMI);

        [NotMapped]
        public decimal InterestAmount =>
             Math.Round(LoanAmount * InterestRate * (TotalEMIs / 12m) / 100m, 2);

        [NotMapped]
        public int PartiallyPaidEmiCount =>
            PaidPerEmi.Count(kvp => kvp.Value > 0 && kvp.Value < MonthlyEMI);

      
        [NotMapped]
        public int PendingEmiCount => TotalEMIs - FullyPaidEmiCount;

       
        [NotMapped]
        public decimal TotalAmountPaid =>
            Ledgers?.Where(x => !x.IsDeleted).Sum(x => x.Credit) ?? 0m;

       
        [NotMapped]
        public decimal RemainingBalance =>
            Math.Max(0, Math.Round(TotalPayable - TotalAmountPaid, 2));

     
        [NotMapped]
        public decimal TotalPenalty =>
            Ledgers?.Where(x => !x.IsDeleted).Sum(x => x.Penalty) ?? 0m;

        public decimal GetEmiDue(int emiNumber)
        {
            PaidPerEmi.TryGetValue(emiNumber, out decimal paid);
            return Math.Max(0, Math.Round(MonthlyEMI - paid, 2));
        }

      

        public void RecalculateTotals()
        {
            decimal principal = EffectivePrincipal;

            if (principal <= 0 || TotalEMIs <= 0)
            {
                MonthlyEMI = 0m;
                TotalPayable = 0m;
                EndDate = StartDate;
                return;
            }

            decimal years = TotalEMIs / 12m;
            decimal totalInterest = principal * InterestRate * years / 100m;
            TotalPayable = Math.Round(principal + totalInterest, 2);
            MonthlyEMI = Math.Round(TotalPayable / TotalEMIs, 2);
            EndDate = (RepaymentStartDate ?? StartDate).AddMonths(TotalEMIs);
        }

        public void CloseOut(string closedBy)
        {
            Status = LoanStatus.Closed;
            IsClosed = true;
            IsActive = false;
            UpdatedAt = DateTime.UtcNow;
            UpdatedBy = closedBy;
        }
    }
}