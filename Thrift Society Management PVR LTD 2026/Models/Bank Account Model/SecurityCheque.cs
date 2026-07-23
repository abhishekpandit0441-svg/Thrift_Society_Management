using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Thrift_Society_Management_PVR_LTD_2026.Models.Member_Model
{
    public class SecurityCheque
    {
        [Key]
        public int Id { get; set; }

        [ForeignKey("Member")]
        [Display(Name = "Member")]
        public int? MemberId { get; set; }
        public Member? Member { get; set; }

        [Required]
        [Display(Name = "Cheque Number")]
        [StringLength(50)]
        public string? ChequeNumber { get; set; }

        [Display(Name = "Bank Name")]
        [StringLength(100)]
        public string? BankName { get; set; }

        [Display(Name = "Branch Name")]
        [StringLength(100)]
        public string? BranchName { get; set; }

        [Display(Name = "Cheque Date")]
        [DataType(DataType.Date)]
        public DateTime ChequeDate { get; set; }

        [Display(Name = "Cheque Amount")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal ChequeAmount { get; set; }

        [Display(Name = "Status")]
        [StringLength(20)]
        public string Status { get; set; } = "Received"; // Received / Used / Returned

    
        [StringLength(255)]
        [Display(Name = "Cheque Image")]
        public string? ChequeImagePath { get; set; }

     
        [NotMapped]
        [Display(Name = "Upload Cheque Image")]
        public IFormFile? ChequeImageFile { get; set; }

        [Display(Name = "Created At")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Display(Name = "Updated At")]
        public DateTime? UpdatedAt { get; set; }
    }
}
