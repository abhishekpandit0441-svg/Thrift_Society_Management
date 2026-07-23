using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Thrift_Society_Management_PVR_LTD_2026.Models.Member_ShareMoney_Model
{
  
    public class ShareInterestAccrual
    {
        [Key]
        public int Id { get; set; }

        public int MemberId { get; set; }
        public int? ShareLedgerId { get; set; }

        public int FinancialYear { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal AccruedAmount { get; set; }

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}