using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Thrift_Society_Management_PVR_LTD_2026.Models.FD_Master_Model
{
    public class FDLedger
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int FDMasterId { get; set; }

     
        public FDMaster? FDMaster { get; set; }

        // Ledger entry timestamp (use UTC consistently)
        [Required]
        public DateTime EntryDate { get; set; } = DateTime.UtcNow;

        // Amounts
        [Column(TypeName = "decimal(18,2)")]
        [Required]
        public decimal CreditAmount { get; set; } = 0m;

        [Column(TypeName = "decimal(18,2)")]
        public decimal? DebitAmount { get; set; } 


        // Balance properties persisted
        [Column(TypeName = "decimal(18,2)")]
        public decimal BalanceBefore { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal BalanceAfter { get; set; }

        // Convenience non-mapped property (returns current stored BalanceAfter)
        [NotMapped]
        public decimal Balance
        {
            get => BalanceAfter;
            set => BalanceAfter = value;
        }

        [StringLength(100)]
        public string? TransactionReference { get; set; }

        [StringLength(50)]
        public string? CheckNumber { get; set; }

        // Type of ledger entry
        public TransactionType TransactionType { get; set; } = TransactionType.Credit;

        // Reversal support
        public bool IsReversal { get; set; } = false;
        public int? RelatedLedgerId { get; set; } // points to original entry when reversal

        // Posting / reconciliation flags
        public bool IsPosted { get; set; } = true;
        public DateTime? PostedDate { get; set; }
        public int? PostedByUserId { get; set; }

        public bool IsReconciled { get; set; } = false;
        public DateTime? ReconciledDate { get; set; }

        [StringLength(500)]
        public string? Remarks { get; set; }
        public bool IsRenewal { get; set; } = false;
        // Audit
        public int? CreatedByUserId { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public int? UpdatedByUserId { get; set; }
        public DateTime? UpdatedAt { get; set; }

        // Concurrency token
        [Timestamp]
        public byte[]? RowVersion { get; set; }
      
        
        [NotMapped]
        public string DisplayType =>
              TransactionType switch
              {
                 TransactionType.Credit => "Credit",
                 TransactionType.Debit => "Debit",
                 TransactionType.Adjustment => "Adjustment",
                 TransactionType.Transfer => "Transfer",
        _       => "Unknown"
              };

    }

    public enum TransactionType
    {
        Credit = 1,
        Debit = 2,
        Adjustment = 3,
        Transfer = 4
    }
}