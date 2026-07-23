using Thrift_Society_Management_PVR_LTD_2026.Models.Loan_Model;

namespace Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model
{
    public class LoanEMIPayment
    {
        public int Id { get; set; }

        public int MemberId { get; set; }
        public int LoanId { get; set; }

        public decimal EMIAmount { get; set; }
        public DateTime PaymentDate { get; set; }

        public string? PaymentMethod { get; set; }
        public string? TransactionNumber { get; set; }

        public decimal OldBalance { get; set; }
        public decimal NewBalance { get; set; }

        public bool IsDeleted { get; set; } = false;

        public Member? Member { get; set; }
        public LoanMaster? LoanMaster { get; set; }
    }

}
