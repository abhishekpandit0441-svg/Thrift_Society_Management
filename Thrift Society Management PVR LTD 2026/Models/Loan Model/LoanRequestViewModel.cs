namespace Thrift_Society_Management_PVR_LTD_2026.Models.Loan_Model
{
    
       public class LoanRequestViewModel
       {
            public int Id { get; set; }
            public string? Status { get; set; }
            public decimal LoanAmount { get; set; }
            public decimal InterestRate { get; set; }
            public int DurationMonths { get; set; }
            public string? Reason { get; set; }
            public DateTime RequestedAt { get; set; }
            public DateTime? ActionAt { get; set; }
            public string? ActionBy { get; set; }

            // Member
            public int MemberId { get; set; }
            public string? MemberFullName { get; set; }
            public string? MemberCode { get; set; }
            public string? AadharNumber { get; set; }
            public string? MobileNumber { get; set; }
            public string? Email { get; set; }
            public string? Gender { get; set; }
            public string? Address { get; set; }
            public string? PhotoPath { get; set; }
            public DateTime? JoinDate { get; set; }
            public bool MemberIsActive { get; set; }

            // Leader
            public int LeaderId { get; set; }
            public string? LeaderName { get; set; }

            // Computed
            public decimal TotalBankBalance { get; set; }
            public int HasActiveLoan { get; set; }        // 1 = Yes, 0 = No
            public int HasOtherPendingRequest { get; set; }
            public string? StatusBadge { get; set; }      // warning/success/danger/info
       }
}

