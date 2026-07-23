using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Bank_Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.FD_Master_Model;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Thrift_Society_Management_PVR_LTD_2026.Models.FD_Master_Model
{
    public class FDWithdrawalRequest
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int FDMasterId { get; set; }

        [ForeignKey(nameof(FDMasterId))]
        public FDMaster? FDMaster { get; set; }

        [Required]
        public int MemberId { get; set; }

        [ForeignKey(nameof(MemberId))]
        public Member? Member { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal RequestAmount { get; set; }   // Requested withdrawal amount

        [Column(TypeName = "decimal(18,2)")]
        public decimal ApprovedAmount { get; set; }   // Approved / Paid amount

        [Column(TypeName = "decimal(18,2)")]
        public decimal InterestPaid { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal PrincipalPaid { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal PenaltyAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal NetPayout { get; set; }


        [Column(TypeName = "decimal(5,2)")]
        public decimal? PenaltyPercent { get; set; }

        [StringLength(500)]
        public string? Reason { get; set; }
        public int? RequestedLeaderId { get; set; }

        [ForeignKey(nameof(RequestedLeaderId))]
        public SocietyLeader? RequestedLeader { get; set; }    
        public FDWithdrawalStatus Status { get; set; } = FDWithdrawalStatus.Pending;
        public DateTime RequestedAt { get; set; } = DateTime.Now;

        public DateTime? ApprovedAt { get; set; }

        public DateTime? PaidAt { get; set; }

        public string? ActionBy { get; set; }
        public TransactionMode TransactionMode { get; set; } = TransactionMode.BankTransfer;

        public int? ToBankAccountId { get; set; }

        [ForeignKey(nameof(ToBankAccountId))]
        public BankAccount? ToBankAccount { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime? UpdatedAt { get; set; }

        public bool IsDeleted { get; set; } = false;
    }
    public enum FDWithdrawalStatus
    {
        Pending,
        Approved,
        Rejected,
        Paid,
        Cancelled
    }
}


