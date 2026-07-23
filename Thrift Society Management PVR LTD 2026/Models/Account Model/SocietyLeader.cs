using Thrift_Society_Management_PVR_LTD_2026.Models.Bank_Account_Model;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Thrift_Society_Management_PVR_LTD_2026.Models.Emergency_Loan;
using Thrift_Society_Management_PVR_LTD_2026.Models.FD_Master_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Loan_Model;

namespace Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model
{
    public class SocietyLeader
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(150)]
        public string? LeaderName { get; set; }

        [Required]
        [StringLength(100)]
        public string? Designation { get; set; }  // Chairman, Secretary, Treasurer

        [Required]
        [StringLength(10)]
        [RegularExpression(@"^\d{10}$", ErrorMessage = "Mobile number must be 10 digits.")]
        public string? MobileNumber { get; set; }


        [EmailAddress]
        [StringLength(150)]
        public string? Email { get; set; }

        [StringLength(300)]
        public string? Photo { get; set; }
        [NotMapped]
        public IFormFile? Photopath {  get; set; }

        [Required]
        [Display(Name = "Aadhaar Number")]
        [StringLength(12, MinimumLength = 12, ErrorMessage = "Aadhaar number must be 12 digits.")]
        [RegularExpression(@"^\d{12}$", ErrorMessage = "Aadhaar number must contain only digits.")]
        public string? AadharNumber { get; set; }

        [StringLength(300)]
        public string? Address { get; set; }
     
        //     BANK ACCOUNT DETAILS
       
        [StringLength(200)]
        public string? BankName { get; set; }

        [StringLength(200)]
        public string? BranchName { get; set; }

        [StringLength(11)]
        [RegularExpression(@"^[A-Za-z]{4}0[A-Za-z0-9]{6}$", ErrorMessage = "Invalid IFSC Code.")]
        public string? IFSC { get; set; }
        [StringLength(20)]
        public string? AccountNumber { get; set; }

        [StringLength(100)]
        public string? AccountHolderName { get; set; }


   
        //     CHEQUE INFORMATION
     
        [StringLength(50)]
        public string? ChequeNumber { get; set; }     

        public DateTime? ChequeDate { get; set; }     

        [StringLength(200)]
        public string? ChequeIssuingBank { get; set; }  

        [StringLength(250)]
        public string? ChequeRemarks { get; set; }      
    
        //     INTERNAL META
    
        [Required]
        public DateTime JoinedOn { get; set; } = DateTime.Now;

        public bool IsActive { get; set; } = true;

        public bool IsDeleted { get; set; } = false;

       
        public ICollection<BankTransaction>? BankTransactions { get; set; } = new List<BankTransaction>();

       
        public ICollection<BankTransaction>? FromTransactions { get; set; } = new List<BankTransaction>();
        public ICollection<EmergencyLoanRequest>? EmergencyLoanRequests { get; set; } = new List<EmergencyLoanRequest>();
        public ICollection<FDRequest>? FDRequests { get; set; } = new List<FDRequest>();
        public ICollection<LoanMasterRequest>? LoanMasterRequests { get; set; } = new List<LoanMasterRequest>();

        public ICollection<FDWithdrawalRequest>? FDWithdrawalRequests { get; set; } = new List<FDWithdrawalRequest>();
    }
}