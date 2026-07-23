namespace Thrift_Society_Management_PVR_LTD_2026.Models.Loan_Model
{


    public class EmiScheduleViewModel
    {
        public int EmiNo { get; set; }
        public DateTime DueDate { get; set; }

        public decimal OpeningBalance { get; set; }
        public decimal EmiAmount { get; set; }
        public decimal Interest { get; set; }
        public decimal Principal { get; set; }
        public decimal Penalty { get; set; }

        public decimal PaidAmount { get; set; }
        public decimal PaidPenalty { get; set; }
        public decimal Remaining => Math.Max(0, EmiAmount - PaidAmount);
        public decimal TotalDue => Remaining + Math.Max(0, Penalty - PaidPenalty);
        public decimal ClosingBalance { get; set; }

        public string Status
        {
            get
            {
                if (PaidAmount >= EmiAmount)
                    return "Paid";

                if (PaidAmount > 0 && PaidAmount < EmiAmount)
                    return DueDate.Date < DateTime.Today ? "Partially Overdue" : "Partial";

                if (DueDate.Date < DateTime.Today)
                    return "Overdue";

                return "Pending";
            }
        }
    }
        public class LoanMasterDashboardVM
        {
            
            public int TotalRequests { get; set; }
            public int PendingRequests { get; set; }
            public int ApprovedRequests { get; set; }
            public int RejectedRequests { get; set; }
            public int DisbursedRequests { get; set; }

            
            public int TotalLoans { get; set; }
            public int ActiveLoans { get; set; }
            public int ClosedLoans { get; set; }
            public int FullyPaidLoans { get; set; }
            public int OverdueLoans { get; set; }   // loans with OverdueEMIs > 0

            
            public int TotalEMIsDue { get; set; }
            public int TotalEMIsPaid { get; set; }
            public int TotalEMIsPending { get; set; }
            public int TotalOverdueEMIs { get; set; }

            
            public decimal TotalLoanDisbursed { get; set; }
            public decimal TotalPayable { get; set; }
            public decimal TotalCollected { get; set; }
            public decimal TotalOutstanding { get; set; }
            public decimal TotalPenalty { get; set; }
            public decimal TotalInterest { get; set; }
            public decimal MonthlyEMIExpected { get; set; }  // sum of active MonthlyEMI

            
            public double CollectionRate { get; set; }  // % of total collected vs payable

            
            public List<LoanRequestRow> RecentRequests { get; set; } = new();

            
            public List<OverdueLoanRow> OverdueList { get; set; } = new();

            
            public List<ActiveLoanRow> ActiveLoanList { get; set; } = new();

            
            public List<MonthStat> MonthlyDisb { get; set; } = new();
            public List<MonthStat> MonthlyColl { get; set; } = new();

            
            public List<StatusStat> StatusBreakdown { get; set; } = new();

            
            public int MonthlyTypeCount { get; set; }
            public int FlexibleTypeCount { get; set; }
        }

        public class LoanRequestRow
        {
            public int Id { get; set; }
            public string MemberName { get; set; } = "";
            public string MemberCode { get; set; } = "";
            public decimal LoanAmount { get; set; }
            public decimal InterestRate { get; set; }
            public int DurationMonths { get; set; }
            public string Status { get; set; } = "";
            public DateTime RequestedAt { get; set; }
            public string? LeaderName { get; set; }
            public string? Reason { get; set; }
        }

        public class OverdueLoanRow
        {
            public int LoanId { get; set; }
            public string MemberName { get; set; } = "";
            public string MemberCode { get; set; } = "";
            public decimal LoanAmount { get; set; }
            public decimal Outstanding { get; set; }
            public decimal Penalty { get; set; }
            public int OverdueEMIs { get; set; }
            public int PaidEMIs { get; set; }
            public int TotalEMIs { get; set; }
            public DateTime StartDate { get; set; }
        }

        public class ActiveLoanRow
        {
            public int LoanId { get; set; }
            public string MemberName { get; set; } = "";
            public string MemberCode { get; set; } = "";
            public decimal LoanAmount { get; set; }
            public decimal MonthlyEMI { get; set; }
            public decimal Outstanding { get; set; }
            public int PaidEMIs { get; set; }
            public int TotalEMIs { get; set; }
            public decimal InterestRate { get; set; }
            public DateTime StartDate { get; set; }
            public LoanType? LoanType { get; set; }
            public bool IsBankDone { get; set; }
        }

        public class MonthStat
        {
            public string Month { get; set; } = "";
            public decimal Amount { get; set; }
        }

        public class StatusStat
        {
            public string Label { get; set; } = "";
            public int Count { get; set; }
            public string Color { get; set; } = "";
        }

    

}
