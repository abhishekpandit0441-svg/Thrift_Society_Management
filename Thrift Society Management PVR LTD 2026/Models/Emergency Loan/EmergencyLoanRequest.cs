using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Thrift_Society_Management_PVR_LTD_2026.Models.Emergency_Loan
{
    public class EmergencyLoanRequest
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int MemberId { get; set; }

        [Required(ErrorMessage = "Loan amount is required")]
        [Column(TypeName = "decimal(18,2)")]
        [Range(1, 5000000, ErrorMessage = "Loan amount must be between ₹1 and ₹50,00,000")]
        public decimal LoanAmount { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        [Range(0, 100, ErrorMessage = "Interest rate must be between 0 and 100")]
        public decimal InterestRate { get; set; } = 12m;

        public int TotalEMIs { get; set; }

        [Required(ErrorMessage = "Reason is required")]
        [StringLength(500)]
        public string Reason { get; set; } = string.Empty;

        public int? RequestedLeaderId { get; set; }

        
        public LoanStatus Status { get; set; } = LoanStatus.Pending;

        
        [Column(TypeName = "decimal(18,2)")]
        public decimal? ApprovedAmount { get; set; }

        public DateTime? RepaymentStartDate { get; set; }

        public int? GuarantorMemberId { get; set; }

        [StringLength(500)]
        public string? DocumentPath { get; set; }
      
        public DateTime RequestedAt { get; set; } = DateTime.Now;
        public DateTime? ActionAt { get; set; }
        public string? ActionBy { get; set; }

        public virtual Member? Member { get; set; }

        [ForeignKey("RequestedLeaderId")]
        public virtual SocietyLeader? SocietyLeader { get; set; }

        [ForeignKey(nameof(GuarantorMemberId))]
        public virtual Member? Guarantor { get; set; }
    }


}
