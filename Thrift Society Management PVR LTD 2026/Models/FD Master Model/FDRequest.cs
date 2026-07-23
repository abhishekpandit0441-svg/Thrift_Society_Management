using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.FD_Master_Model;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Thrift_Society_Management_PVR_LTD_2026.Models.FD_Master_Model
{
    public class FDRequest
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [ForeignKey(nameof(Member))]
        public int MemberId { get; set; }
        public Member? Member { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [Required]
        public int TenureMonths { get; set; }

        [Required]
        [Column(TypeName = "decimal(5,2)")]
        public decimal InterestRate { get; set; }

        public InterestCalculationType InterestCalculation { get; set; } = InterestCalculationType.Simple;
        public InterestFrequency InterestFrequency { get; set; } = InterestFrequency.Monthly;

        // Payment Info
        public PaymentMode PaymentMode { get; set; } = PaymentMode.Cash;
        public string? PaymentReference { get; set; } // UPI ref / cheque no / bank tx id

        // Request Status
        public FDRequestStatus Status { get; set; } = FDRequestStatus.Pending;

        public string? Remarks { get; set; }

        // Audit
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? VerifiedAt { get; set; }
        // FDRequest model
        public int? CreatedByLeaderId { get; set; }

        [ForeignKey(nameof(CreatedByLeaderId))]
        public SocietyLeader? CreatedByLeader { get; set; }


        public ICollection<FDMaster>? CreatedFDs { get; set; }
    }

    public enum FDRequestStatus
    {
        Pending = 1,
        PaymentReceived = 2,
        Verified = 3,
        Rejected = 4
    }

    public enum PaymentMode
    {
        Cash = 1,
        UPI = 2,
        BankTransfer = 3,
        Cheque = 4
    }
}
