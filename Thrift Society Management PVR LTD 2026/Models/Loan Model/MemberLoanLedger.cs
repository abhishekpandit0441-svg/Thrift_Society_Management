using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Loan_Model;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Thrift_Society_Management_PVR_LTD_2026.Models.Members_Model
{
    public class MemberLoanLedger
    {
        [Key]
        public int Id { get; set; }

        public int? MemberId { get; set; }

        [ForeignKey("MemberId")]
        public Member? Member { get; set; }

        public int LoanId { get; set; }

        [ForeignKey("LoanId")]
        public LoanMaster? LoanMaster { get; set; }

        [DataType(DataType.Date)]
        public DateTime PaymentDate { get; set; } = DateTime.Now;

        [StringLength(50)]
        public string? VoucherNo { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [DisplayFormat(DataFormatString = "{0:N2}", ApplyFormatInEditMode = false)]
        public decimal? LoanDr { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        [DisplayFormat(DataFormatString = "{0:N2}", ApplyFormatInEditMode = false)]
        public decimal LoanCr { get; set; } // Wapas liye gaye paise
        [Column(TypeName = "decimal(18,2)")]
        [DisplayFormat(DataFormatString = "{0:N2}", ApplyFormatInEditMode = false)]
        public decimal? Balance { get; set; } // Current baki loan balance

        public decimal? InterestRate { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        [DisplayFormat(DataFormatString = "{0:N2}", ApplyFormatInEditMode = false)]
        public decimal? Penalty { get; set; }

        public TransactionMode? TransactionMode { get; set; }

        [Required(ErrorMessage = "Amount is required")]
        [Column(TypeName = "decimal(18,2)")]
        [DisplayFormat(DataFormatString = "{0:N2}", ApplyFormatInEditMode = false)]
        public decimal PayEMIAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [DisplayFormat(DataFormatString = "{0:N2}", ApplyFormatInEditMode = false)]
        public decimal? PrincipalPart { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [DisplayFormat(DataFormatString = "{0:N2}", ApplyFormatInEditMode = false)]
        public decimal? InterestPart { get; set; }

        [StringLength(250)]
        public string? Description { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [DisplayFormat(DataFormatString = "{0:N2}", ApplyFormatInEditMode = false)]
        public decimal? PrincipalBalance { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [DisplayFormat(DataFormatString = "{0:N2}", ApplyFormatInEditMode = false)]
        public decimal TotalPaidAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal CumulativePaid { get; set; }

        [StringLength(100)]
        public string? UpiId { get; set; }

        [StringLength(100)]
        public string? UpiReferenceNumber { get; set; }

        [StringLength(100)]
        public string? BankName { get; set; }

        [StringLength(50)]
        public string? AccountNumber { get; set; }

        [StringLength(50)]
        public string? IFSC { get; set; }

        [StringLength(50)]
        public string? ChequeNumber { get; set; }

        [DataType(DataType.Date)]
        public DateTime? ChequeDate { get; set; }

        [StringLength(100)]
        public string? IssuingBank { get; set; }
         
        [StringLength(100)]
        public string? Remarks { get; set; }  

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [StringLength(50)]
        public string? CreatedBy { get; set; }

        public DateTime? UpdatedAt { get; set; }

        [StringLength(50)]
        public string? UpdatedBy { get; set; }
        public int? EMINumber { get; set; }

        public bool IsDeleted { get; set; } = false;

        [Required(ErrorMessage = "Please fill EMI Date")]
        [DataType(DataType.Date)]
        public DateTime? EMIDate { get; set; }  

        public bool IsClosed { get; set; } = false;
        public bool IsFullEMIPaid { get; set; } = false;

       

    }

    public enum TransactionMode
    {
        Cash = 1,
        UPI = 2,
        BankTransfer = 3,
        Cheque = 4
    }
}
