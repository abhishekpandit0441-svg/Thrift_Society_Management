using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Thrift_Society_Management_PVR_LTD_2026.Models.Loan_Model
{
    public class LoanMasterRequest
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int MemberId { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal LoanAmount { get; set; }

        [Required]
        [Column(TypeName = "decimal(5,2)")]
        public decimal InterestRate { get; set; }

        [Required]
        public int DurationMonths { get; set; }

        [StringLength(500)]
        public string? Reason { get; set; }

        [Required(ErrorMessage = "Please select a leader")]
        public int RequestedLeaderId { get; set; }

        [StringLength(20)]
        public string Status { get; set; } = "Pending"; // Pending / Approved / Rejected / Disbursed

        public DateTime RequestedAt { get; set; } = DateTime.Now;
        public DateTime? ActionAt { get; set; }
        public string? ActionBy { get; set; }

        [ForeignKey("MemberId")]
        public virtual Member? Member { get; set; }

        [ForeignKey("RequestedLeaderId")]
        public virtual SocietyLeader? SocietyLeader { get; set; }
    }

}
