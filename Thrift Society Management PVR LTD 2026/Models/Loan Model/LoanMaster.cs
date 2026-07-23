using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Bank_Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Members_Model;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Thrift_Society_Management_PVR_LTD_2026.Models.Loan_Model
{
    public class LoanMaster
    {
        [Key]
        public int Id { get; set; }

        public int MemberId { get; set; }

        [ForeignKey("MemberId")]
        public Member? Member { get; set; }

        [Required, Column(TypeName = "decimal(18,2)")]
        public decimal LoanAmount { get; set; } 

        [Required, Column(TypeName = "decimal(5,2)")]
        public decimal InterestRate { get; set; }
        [DataType(DataType.Date)]
        public DateTime? TranstionDate { get; set; }

       
        public int DurationMonths { get; set; } 

        [ Column(TypeName = "decimal(18,2)")]
        public decimal MonthlyEMI { get; set; } 

       
        [DataType(DataType.Date)]
        public DateTime StartDate { get; set; } 

        [ DataType(DataType.Date)]
        public DateTime? EndDate { get; set; }

        public decimal TotalInterest { get; set; }
        public decimal TotalPayable { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal PenaltyPerMonth { get; set; } = 0;


        public bool IsActive { get; set; } = true;
        public bool IsClosed { get; set; } = false;
        public bool IsDeleted { get; set; } = false;
        public LoanType? LoanType { get; set; }


        [NotMapped]
        public decimal TotalPaid => MemberLoanLedgers?.Sum(x => x.LoanCr) ?? 0;

        [NotMapped]
        public decimal RemainingBalance =>
                            Math.Round(TotalPayable - TotalPaid, 2);


        [NotMapped]
        public decimal ActualLoan => LoanAmount;
     
        
       
        //[NotMapped]
        //public int PaidEMIs => MemberLoanLedgers?.Count(x => x.LoanCr > 0) ?? 0;
        public int PaidEMIs =>
        MemberLoanLedgers?.Count(x => x.IsFullEMIPaid) ?? 0;

        [NotMapped]
        public int TotalEMIs => DurationMonths;
        [NotMapped]
        public int PendingEMIs => TotalEMIs - PaidEMIs;


        [NotMapped]
        public bool IsFullyPaid => RemainingBalance <= 1m;




        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [StringLength(50)]
        public string? CreatedBy { get; set; } = "Admin";

        [StringLength(50)]
        public string? UpdatedBy { get; set; }

        public DateTime? UpdatedAt { get; set; }


        [NotMapped]
        public bool IsBankTransferDone =>
          BankTransactions != null &&
          BankTransactions.Any(x =>
          !x.IsDeleted &&
           x.LoanId == Id &&
           x.MemberId == MemberId &&
           x.TransactionType == Bank_Account_Model.TransactionType.Debit &&
           x.IsBankTransactionDone &&
           Math.Round(x.Amount, 2) == Math.Round(LoanAmount, 2)
         );




        [NotMapped]
        public int OverdueEMIs
        {
            get
            {
                if (MemberLoanLedgers == null)
                    return 0;

                int overdue = 0;

                for (int i = 1; i <= DurationMonths; i++)
                {
                    var dueDate = StartDate.AddMonths(i - 1); 

                    bool isPaid = MemberLoanLedgers
                        .Any(x => x.EMINumber == i && x.IsFullEMIPaid && !x.IsDeleted);

                    if (!isPaid && dueDate < DateTime.Today)
                        overdue++;
                }

                return overdue;
            }
        }


        [Column(TypeName = "decimal(18,2)")]
        public decimal PayLoanAmountActualy { get; set; }


        public ICollection<BankTransaction> BankTransactions { get; set; } = new List<BankTransaction>();
        public ICollection<MemberLoanLedger> MemberLoanLedgers { get; set; } = new List<MemberLoanLedger>();
    }
    public enum LoanType
    {
        Monthly = 1,
        Flexible = 2
    }

}
