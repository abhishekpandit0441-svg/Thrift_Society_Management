
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;

namespace Thrift_Society_Management_PVR_LTD_2026.Models.Members_Model
{
    public class Guarantor
    {
        [Key]
        public int Id { get; set; }

       
        public int MemberId { get; set; }

        [ForeignKey("MemberId")]
        public Member? Member { get; set; }

       
        public int? GuarantorMemberId { get; set; }

        [ForeignKey("GuarantorMemberId")]
        public Member? GuarantorMember { get; set; }

       
        public string? GuarantorName { get; set; }
        public string? RelationWithMember { get; set; }

        [StringLength(15)]
        public string? MobileNumber { get; set; }

        public string? Address { get; set; }

        [Display(Name = "Aadhaar Number")]
        [StringLength(12, MinimumLength = 12, ErrorMessage = "Aadhaar number must be 12 digits.")]
        [RegularExpression(@"^\d{12}$", ErrorMessage = "Aadhaar number must contain only digits.")]
        public string? AadharNumber { get; set; }

        public string? PhotoPath { get; set; }
        public string? AadharFilePath { get; set; }

        [NotMapped]
        public IFormFile? PhotoFile { get; set; }

        [NotMapped]
        public IFormFile? AadharFile { get; set; }

        //  Already a registered member of society
        public bool IsMemberOfSociety { get; set; } = false;
    }
}


