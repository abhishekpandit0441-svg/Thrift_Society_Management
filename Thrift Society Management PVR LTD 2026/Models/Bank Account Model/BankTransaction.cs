using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Emergency_Loan;
using Thrift_Society_Management_PVR_LTD_2026.Models.FD_Master_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Loan_Model;
using Microsoft.IdentityModel.Tokens;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Thrift_Society_Management_PVR_LTD_2026.Models.Bank_Account_Model
{
    public class BankTransaction
    {
        [Key]
        public int BankTransactionId { get; set; }

       
        [ForeignKey("FromBankAccount")]
        public int? FromBankAccountId { get; set; }
        public SocietyLeader? FromBankAccount { get; set; }

      
        [ForeignKey("ToBankAccount")]
        public int? ToBankAccountId { get; set; }
        public BankAccount? ToBankAccount { get; set; }

     
        [ForeignKey("Member")]
        public int? MemberId { get; set; }
        public Member? Member { get; set; }

       
        [ForeignKey("LoanMaster")]
        public int? LoanId { get; set; }
        public LoanMaster? LoanMaster { get; set; }

        [ForeignKey("EmergencyLoan")]
        public int? EmergencyLoanId { get; set; }

        [ForeignKey(nameof(EmergencyLoanId))]
        public EmergencyLoan? EmergencyLoan { get; set; }


        [ForeignKey("FDMaster")]
        public int? FDId { get; set; }
        public FDMaster? FDMaster { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? FDAmount { get; set; }

        public TransactionType TransactionType { get; set; } = TransactionType.Credit;

        public TransactionMode TransactionMode { get; set; }  

        [Column(TypeName = "decimal(18,2)")]
        [Range(1, double.MaxValue, ErrorMessage = "Amount must be greater than 0.")]
        public decimal Amount { get; set; }

        [StringLength(250)]
        public string? Description { get; set; }

        public DateTime TransactionDate { get; set; } = DateTime.UtcNow;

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

        public string? ChequePhoto { get; set; }
        [NotMapped]
        public IFormFile? ChequePhotoFile { get; set; }

        [StringLength(100)]
        public string? IssuingBank { get; set; }

 
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        public bool IsDeleted { get; set; } = false;

        [NotMapped]
        public bool IsBankTransactionDone
        {
            get
            {
                if (Amount <= 0)
                    return false;

                if (TransactionMode == TransactionMode.None)
                    return false;

                return TransactionMode switch
                {
                    TransactionMode.Cash => true,

                    TransactionMode.UPI =>
                        !string.IsNullOrWhiteSpace(UpiId)
                        && !string.IsNullOrWhiteSpace(UpiReferenceNumber),

                    TransactionMode.BankTransfer =>
                        !string.IsNullOrWhiteSpace(BankName)
                        && !string.IsNullOrWhiteSpace(AccountNumber)
                        && !string.IsNullOrWhiteSpace(IFSC),

                    TransactionMode.Cheque =>
                        !string.IsNullOrWhiteSpace(ChequeNumber)
                        && ChequeDate.HasValue
                        && !string.IsNullOrWhiteSpace(IssuingBank),

                    _ => false
                };
            }
        }




    }


    public enum TransactionType
    {
        Credit = 1,  
        Debit = 2   
    }

    public enum TransactionMode
    {
        None = 0,       
        Cash = 1,
        UPI = 2,
        BankTransfer = 3,
        Cheque = 4
    }

}
