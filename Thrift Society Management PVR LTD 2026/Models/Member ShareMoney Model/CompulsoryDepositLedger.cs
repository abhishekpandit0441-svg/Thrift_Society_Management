using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;

namespace Thrift_Society_Management_PVR_LTD_2026.Models.Member_ShareMoney_Model
{


    public class CompulsoryDepositLedger
    {
        [Key]
        public int Id { get; set; }

        [Required, ForeignKey(nameof(Member))]
        public int? MemberId { get; set; }

        public virtual Member? Member { get; set; } = null!;

        public DateTime Date { get; set; } = DateTime.Now;

        [Column(TypeName = "decimal(18,2)")]
        public decimal Deposit { get; set; } 

        [Column(TypeName = "decimal(18,2)")]
        public decimal Withdraw { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Balance { get; set; }

        [StringLength(500)]
        public string? Particulars { get; set; }


       
        [StringLength(50)]
        public string? Source { get; set; }

       
        public int? SourceReferenceId { get; set; }

      
        public int? FinancialYear { get; set; }

       
        public bool IsDeleted { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        [StringLength(100)]
        public string? CreatedBy { get; set; }
    }
}
