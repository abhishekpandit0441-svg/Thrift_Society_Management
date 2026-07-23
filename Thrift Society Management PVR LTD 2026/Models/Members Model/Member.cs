using Thrift_Society_Management_PVR_LTD_2026.Models.Bank_Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Emergency_Loan;
using Thrift_Society_Management_PVR_LTD_2026.Models.FD_Master_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Loan_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Member_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Member_ShareMoney_Model;

using Thrift_Society_Management_PVR_LTD_2026.Models.Members_Model;
using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model
{
    public class Member
    {
        [Key]
        public int Id { get; set; }

        [Required, StringLength(50)]
        public string? MemberCode { get; set; }

        [Required(ErrorMessage = "Full Name is required")]
        [StringLength(100)]
        public string MemberFullName { get; set; }

        public string? PhotoPath { get; set; }

        [NotMapped, Display(Name = "Upload Photo"), DataType(DataType.Upload)]
        public IFormFile? ProfilePhoto { get; set; }

        public string? UplodeSignature { get; set; }

        [NotMapped]
        [Display(Name = "Upload Signature")]
        [DataType(DataType.Upload)]
        public IFormFile? SignaturePhoto { get; set; }

        [StringLength(100)]
        [Display(Name = "Father / Husband Name")]
        [Required(ErrorMessage = "Father / Husband Name is required")]
        public string? FatherOrHusbandName { get; set; }

        [ StringLength(200)]
        public string? Address { get; set; }

       

        [DataType(DataType.Date)]
        public DateTime? DateOfBirth { get; set; }

        [DataType(DataType.Date)]
        public DateTime JoinDate { get; set; } = DateTime.UtcNow;

        [StringLength(100)]
        public string? Education { get; set; }

        [StringLength(100)]
        public string? Occupation { get; set; }

        [StringLength(100)]
        public string? Post { get; set; }

        [StringLength(100)]
        public string? OccupationAddress { get; set; }

        [ StringLength(20)]
        public string? Phone { get; set; }

        public string? Gender { get; set; }

     

        [StringLength(150)]
        public string? Email { get; set; }

        [StringLength(15)]
        [Display(Name = "Mobile Number")]
        public string? MobileNumber { get; set; }

        public string? MonthlyIncome { get; set; }
        public string? PropertyDetails { get; set; }
        public string? CurrentValue { get; set; }

        public PropertyType? Property_Type { get; set; }

        public string? NameOfSuccessor { get; set; }
        public string? AgeOfSuccessor { get; set; }

        [Display(Name = "Relationship With The Member")]
        public string? Relationship { get; set; }

        public string? AddressOfSuccessor { get; set; }

        [Required]
        [Display(Name = "Aadhaar Number")]
        [StringLength(12, MinimumLength = 12, ErrorMessage = "Aadhaar number must be 12 digits.")]
        [RegularExpression(@"^\d{12}$", ErrorMessage = "Aadhaar number must contain only digits.")]
        public string? AadharNumber { get; set; }

       
        [Display(Name = "PAN Card Number")]
        [StringLength(10, MinimumLength = 10, ErrorMessage = "PAN number must be 10 characters.")]
        [RegularExpression(@"^[A-Z]{5}[0-9]{4}[A-Z]{1}$", ErrorMessage = "Invalid PAN number format.")]
        public string? PanCardNumber { get; set; }

        // --- File Uploads ---
        [Display(Name = "Upload Aadhaar Card")]
        public string? UploadAdhar { get; set; }

        [NotMapped, Required, DataType(DataType.Upload)]
        public IFormFile? UploadAdharFile { get; set; }

        [Display(Name = "Upload PAN Card")]
        public string? UploadPanCard { get; set; }

        [NotMapped, DataType(DataType.Upload)]
        public IFormFile? UploadPanCardFile { get; set; }

        [Display(Name = "Upload Residential Proof")]
        public string? UploadResidential { get; set; }

        [NotMapped, Required, DataType(DataType.Upload)]
        public IFormFile? UploadResidentialFile { get; set; }
        [Display(Name = "Upload Agreement File")]
        public string? UploadAgreement { get; set; }

        [NotMapped]
        [DataType(DataType.Upload)]
        public IFormFile? AgreementFile { get; set; }
        public bool IsActive { get; set; } = true;


        // --- Relations ---
        [Required]
        public string? State { get; set; } = "Delhi";

        [Required(ErrorMessage = "Pin Code is required")]
        [StringLength(6, MinimumLength = 6, ErrorMessage = "Pin Code must be exactly 6 digits.")]
        [RegularExpression(@"^\d{6}$", ErrorMessage = "Pin Code must contain only 6 digits.")]
        public string? PinCode { get; set; }



        // --- Audit Info ---
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public string? CreatedBy { get; set; }

        public DateTime? UpdatedAt { get; set; }
        public string? UpdatedBy { get; set; }
        public bool IsDeleted { get; set; } = false;

         //----- Step Processes-----
        public bool IsMemberCreated { get; set; } = false;      // step 1
        public bool HasBankAccount { get; set; } = false;      // step 2
        public bool HasSecurityCheques { get; set; } = false;  // step 3
        public DateTime? CompletedAt { get; set; }


        // --- Related Collections ---
        public ICollection<MemberTransaction> MemberTransactions { get; set; } = new List<MemberTransaction>();
        public ICollection<MemberExpense> MemberExpenses { get; set; } = new List<MemberExpense>();
        public ICollection<BankTransaction> BankTransactions { get; set; } = new List<BankTransaction>();
        public ICollection<BankAccount> BankAccounts { get; set; } = new List<BankAccount>();
        public ICollection<MemberLoanLedger> MemberLoanLedger { get; set; } = new List<MemberLoanLedger>();
        public ICollection<LoanMaster> LoanMasters { get; set; } = new List<LoanMaster>(); 
        public ICollection<SecurityCheque> SecurityCheques { get; set; } = new List<SecurityCheque>();
        public ICollection<Guarantor> Guarantors { get; set; } = new List<Guarantor>();
        public ICollection<FDMaster> FDMasters { get; set; } = new List<FDMaster>();
        public ICollection<ShareLedger> ShareLedgers { get; set; } = new List<ShareLedger>();
        public ICollection<CompulsoryDepositLedger> CompulsoryDepositLedgers { get; set; } = new List<CompulsoryDepositLedger>();
        public ICollection<OtherDepositLedger> OtherDepositLedgers { get; set; } = new List<OtherDepositLedger>();
        public ICollection<EmergencyLoan> EmergencyLoans { get; set; } = new List<EmergencyLoan>();
        public ICollection<EmergencyLoanLedger> EmergencyLoanLedgers { get; set; } = new List<EmergencyLoanLedger>();
    }
    public enum PropertyType
    {
        Residential,
        Commercial,
        Industrial,
        Agricultural,
        Other
    }
}

   

