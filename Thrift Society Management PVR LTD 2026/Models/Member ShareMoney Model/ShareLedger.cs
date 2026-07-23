using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;

namespace Thrift_Society_Management_PVR_LTD_2026.Models.Member_ShareMoney_Model
{
   public class ShareLedger
    {
        [Key]
        public int Id { get; set; }

        [Required, ForeignKey(nameof(Member))]
        public int MemberId { get; set; }

        public virtual Member? Member { get; set; } = null!;

        public DateTime Date { get; set; } = DateTime.Now;

        [Column(TypeName = "decimal(18,2)")]
        public decimal Debit { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Credit { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Balance { get; set; }

        [StringLength(500)]
        public string? Particulars { get; set; }
        public ShareStatus Status { get; set; } = ShareStatus.Active;


        [Column(TypeName = "decimal(5,2)")]
        public decimal InterestRateApplied { get; set; } 


        [Column(TypeName = "decimal(18,2)")]
        public decimal LastComputedInterestAmount { get; set; } 

     
        [Column(TypeName = "decimal(18,2)")]
        public decimal AccruedInterest { get; set; } 

        // Financial year (ending year) when interest was last applied, e.g. 2026 => FY 2025-26
        public int? LastInterestAppliedFinancialYear { get; set; }    
        public DateTime? LastInterestAppliedDate { get; set; }

        public bool IsDeleted { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        [StringLength(100)]
        public string? CreatedBy { get; set; }

        [NotMapped]
        public bool IsInterestWithdrawn => LastComputedInterestAmount <= 0;

    }
    public enum ShareStatus
    {
        Active = 0,
        Matured = 1,
        Closed = 2
    }


}

