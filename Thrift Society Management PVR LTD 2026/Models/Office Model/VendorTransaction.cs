using System.ComponentModel.DataAnnotations;

namespace Thrift_Society_Management_PVR_LTD_2026.Models.Office_Model
{
    public class VendorTransaction
    {
        [Key]
        public int TransactionId { get; set; }

        public int VendorId { get; set; }
        public Vendor? Vendor { get; set; }

        [Display(Name = "Transaction Type")]
        public TransactionType TransactionType { get; set; } 

        [DataType(DataType.Currency)]
        public decimal Amount { get; set; }

        [DataType(DataType.Date)]
        public DateTime TransactionDate { get; set; } = DateTime.UtcNow;

        [StringLength(250)]
        public string? Description { get; set; }

        public string? ReferenceNo { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    }
    public enum TransactionType
    {
        Credit,
        Debit
    }
 

}
