using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Thrift_Society_Management_PVR_LTD_2026.Models.Member_ShareMoney_Model
{
    public class ShareInterestPosting
    {
        [Key]
        public int Id { get; set; }

        public int MemberId { get; set; }

      
        public int? ShareLedgerId { get; set; }

        // financial year (ending year) e.g. 2025 => FY 2024-25
        public int FinancialYear { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal InterestRate { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal InterestAmount { get; set; }

        // where posted (e.g., "CompulsoryDeposit")
        [StringLength(100)]
        public string? PostedTo { get; set; }

        public DateTime PostedAt { get; set; } = DateTime.UtcNow;
        [StringLength(100)]
        public string? CreatedBy { get; set; }
    }
}