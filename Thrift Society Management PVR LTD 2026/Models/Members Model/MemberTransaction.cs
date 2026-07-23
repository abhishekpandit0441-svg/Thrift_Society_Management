using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using System.ComponentModel.DataAnnotations;

namespace Thrift_Society_Management_PVR_LTD_2026.Models.Members_Model
{
    public class MemberTransaction
    {
        [Key]
        public int Id { get; set; }
        public int MemberId { get; set; }
        public Member? Member { get; set; }

        // Transaction Info
        [Required]
        [DataType(DataType.Date)]
        public DateTime TransactionDate { get; set; } = DateTime.Now;

        [Required]
        public decimal Amount { get; set; }

        [Required]
        public TransactionType TransactionType { get; set; } = TransactionType.Credit;

        [StringLength(200)]
        public string Description { get; set; } = "";

        [Required]
        public PaymentMode PaymentMode { get; set; } = PaymentMode.Cash;

       
        [StringLength(50)]
        public string? ReferenceNumber { get; set; }

      
        public decimal BalanceAfterTransaction { get; set; } = 0;

      
        [DataType(DataType.Date)]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [DataType(DataType.Date)]
        public DateTime? UpdatedAt { get; set; }

        public bool IsDeleted { get; set; } = false;

       
        [StringLength(100)]
        public string LedgerAccount { get; set; } = "General";  // e.g., Maintenance, Deposit, Fee, Penalty

        [StringLength(100)]
        public string? ApprovedBy { get; set; } // Admin or accountant
    }
    public enum TransactionType
    {
        Credit = 1,
        Debit = 2
    }

    public enum PaymentMode
    {
        Cash = 1,
        BankTransfer = 2,
        Cheque = 3,
        Upi = 4,
        Other = 5
    }
}
