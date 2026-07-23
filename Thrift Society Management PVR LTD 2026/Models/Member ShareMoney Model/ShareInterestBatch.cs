using System;
using System.ComponentModel.DataAnnotations;

namespace Thrift_Society_Management_PVR_LTD_2026.Models.Member_ShareMoney_Model
{
    // Tracks each run of the yearly interest job
    public class ShareInterestBatch
    {
        [Key]
        public int Id { get; set; }

        public int FinancialYear { get; set; }

        public DateTime RunAt { get; set; } = DateTime.UtcNow;

        public int TotalMembersProcessed { get; set; }

        [StringLength(500)]
        public string? Notes { get; set; }

        [StringLength(100)]
        public string? RunBy { get; set; }
    }
}