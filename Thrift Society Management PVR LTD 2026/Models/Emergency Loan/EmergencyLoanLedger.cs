
using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Thrift_Society_Management_PVR_LTD_2026.Models.Emergency_Loan
{
    public class EmergencyLoanLedger
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int? EmergencyLoanId { get; set; }
        [ForeignKey(nameof(EmergencyLoanId))]
        public EmergencyLoan? EmergencyLoan { get; set; }

        [Required]
        public int? MemberId { get; set; }
        [ForeignKey(nameof(MemberId))]
        public Member? Member { get; set; }

       
        public int? EmiNumber { get; set; }

      
        public DateTime? DueDate { get; set; }

        public DateTime Date { get; set; } = DateTime.UtcNow;

       
        [Column(TypeName = "decimal(18,2)")]
        [Range(0, double.MaxValue)]
        public decimal Debit { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Range(0, double.MaxValue)]
        public decimal Credit { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Range(0, double.MaxValue, ErrorMessage = "Penalty must be 0 or greater")]
        public decimal Penalty { get; set; }

        [StringLength(50)]
        public string? PaymentMode { get; set; }

        [StringLength(100)]
        public string? TransactionRef { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Balance { get; set; }

        [Required(ErrorMessage = "Particulars is required")]
        [StringLength(500)]
        public string Particulars { get; set; } = string.Empty;

        public bool IsDeleted { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [StringLength(100)]
        public string? CreatedBy { get; set; }

      
        [NotMapped]
        public bool IsFullPayment =>
            EmergencyLoan != null && Credit >= EmergencyLoan.MonthlyEMI;
    }
}
