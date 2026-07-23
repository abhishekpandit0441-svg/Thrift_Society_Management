using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Bank_Account_Model;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;


namespace Thrift_Society_Management_PVR_LTD_2026.Models.FD_Master_Model
{
    public class FDMaster
    {
        [Key]   
        public int Id { get; set; }
        public int? FDRequestId { get; set; }
        public FDRequest? FDRequest { get; set; }

        [Required]
        public int MemberId { get; set; }
        public Member? Member { get; set; }

        [Required]
        [StringLength(30)]
        public string FDNumber { get; set; } = Guid.NewGuid().ToString().Substring(0, 8).ToUpper();


        // Principal amounts
        [Column(TypeName = "decimal(18,2)")]
        [Required]
        public decimal PrincipalAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? InitialPrincipalAmount { get; set; }   // original deposit

        // Dates and tenure
        [Required]
        public DateTime StartDate { get; set; } = DateTime.Now;

        public DateTime? MaturityDate { get; set; }

        [Required]
        public int TenureMonths { get; set; }          // FD duration in months

        // Interest configuration
        [Column(TypeName = "decimal(5,2)")]
        [Required]
        public decimal InterestRate { get; set; }      // Annual interest %

        public InterestCalculationType? InterestCalculation { get; set; }

        public InterestFrequency? InterestFrequency { get; set; } // compounding/payout frequency

        // Balances and interest amounts
        [Column(TypeName = "decimal(18,2)")]
        public decimal? AccruedInterest { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? MaturityAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? CurrentBalance { get; set; }

        public DateTime? LastInterestAppliedDate { get; set; }

        // Lifecycle / rules
        public FDStatus Status { get; set; } = FDStatus.Active;


        public bool IsAutoRenewal { get; set; } = false;
        public int? AutoRenewalTermMonths { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal? EarlyWithdrawalPenaltyPercent { get; set; }

        public string? Remarks { get; set; }
        public decimal? InterestEarned { get; set; }
        public int? ParentFDId { get; set; } //  (renewal tracking)
        public FDMaster? ParentFD { get; set; }
        public FDRenewalType RenewalType { get; set; } = FDRenewalType.None;
        public int? VerifiedBy { get; set; }                 // SocietyLeader Id
        public SocietyLeader? VerifiedByLeader { get; set; }
        // Navigation
        public ICollection<FDLedger>? Ledgers { get; set; }
        
        // Audit
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? UpdatedAt { get; set; }

        public ICollection<BankTransaction> BankTransactions { get; set; } = new List<BankTransaction>();
    }
    public enum FDRenewalType
    {
        None = 0,
        PrincipalOnly = 1,
        PrincipalWithInterest = 2
    }
    public enum FDStatus
    {
        Active = 1,
        Matured = 2,
        Closed = 3
    }

    public enum InterestCalculationType
    {
        Simple = 1,
        Compound = 2
    }

    public enum InterestFrequency
    {
        [Display(Name = "मासिक / Monthly")]
        Monthly = 1,

        [Display(Name = "त्रैमासिक / Quarterly")]
        Quarterly = 3,

        [Display(Name = "छमाही / Half Yearly")]
        HalfYearly = 6,

        [Display(Name = "वार्षिक / Yearly")]
        Yearly = 12
    }

}
