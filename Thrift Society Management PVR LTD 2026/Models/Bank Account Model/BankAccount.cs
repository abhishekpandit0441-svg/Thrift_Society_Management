using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Thrift_Society_Management_PVR_LTD_2026.Models.Bank_Account_Model
{
    public class BankAccount
    {
        [Key]
        public int BankAccountId { get; set; }

        [Required, StringLength(150)]
        public string AccountName { get; set; } = "Society Main Account";
        [NotMapped]
        public IFormFile? BankPassbookFile { get; set; } 

        [StringLength(255)]
        public string? BankPassbookImage { get; set; }   

        [StringLength(50)]
        [Required]
        public string? AccountNumber { get; set; }

        [StringLength(100)]
        [Required]
        public string? BankName { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? OpeningBalance { get; set; } = 0;

        [Column(TypeName = "decimal(18,2)")]
        public decimal CurrentBalance { get; set; } = 0;

        [Column(TypeName = "decimal(18,2)")]
        public decimal PayLoanAmount { get; set; } = 0;

        [StringLength(50)]
        public string? IFSC { get; set; }

        [StringLength(100)]
        public string? Branch { get; set; }

        public bool IsActive { get; set; } = true;

        [ForeignKey("Member")]
        public int MemberId { get; set; }

        public Member? Member { get; set; }

        public string? Remarks { get; set; }
        public bool IsSocietyAccount { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? UpdatedAt { get; set; } = DateTime.Now;
      
        public int? UpdateCount { get; set; } = 0;

      
        [Column(TypeName = "nvarchar(max)")]
        public string? OpeningBalanceHistoryJson { get; set; }
        public ICollection<BankTransaction> Transactions { get; set; } = new List<BankTransaction>();

        public ICollection<BankTransaction>? FromTransactions { get; set; }
        public ICollection<BankTransaction>? ToTransactions { get; set; }
      
    }
}
