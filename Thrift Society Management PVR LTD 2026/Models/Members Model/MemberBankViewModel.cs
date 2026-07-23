using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Bank_Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Member_Model;
using System.ComponentModel.DataAnnotations;

namespace Thrift_Society_Management_PVR_LTD_2026.Models.Members_Model
{  
  public class MemberBankViewModel
       
     {
        public int Id { get; set; }
        public Account_Model.Member Member { get; set; }
        public Bank_Account_Model.BankAccount BankAccount { get; set; }
        public List<SecurityCheque> SecurityCheques { get; set; }
        public List<BankTransaction> BankTransactions { get; set; }
        public List<MemberTransaction> MemberTransactions { get; set; }
        public List<BankAccount> BankAccounts { get; set; }
        // --- Member Fields ---
        public string  MemberId { get; set; }

            [Required, StringLength(100)]
            public string MemberFullName { get; set; }

            [StringLength(100)]
            public string? FatherName { get; set; }

            [DataType(DataType.Date)]
            public DateTime? DateOfBirth { get; set; }

            public string? Gender { get; set; }
            public string? AadharNo { get; set; }
            public string? PanNo { get; set; }

            [Required, EmailAddress, StringLength(150)]
            public string? Email { get; set; }

            [Phone, StringLength(20)]
            public string? Phone { get; set; }

            [StringLength(250)]
            public string? Address { get; set; }

          
        
         
            // --- Bank Account Fields ---
           
            public string AccountName { get; set; }

            public string? AccountNumber { get; set; }
            public string? BankName { get; set; }
            public string? IFSC { get; set; }
            public string? Branch { get; set; }
            public decimal OpeningBalance { get; set; }

            // --- Optional First Transaction ---
            public bool CreateInitialTransaction { get; set; } = true;
            public decimal InitialTransactionAmount { get; set; }
            public TransactionType InitialTransactionType { get; set; } = TransactionType.Credit;
            public string? PerformedBy { get; set; }
            public string? Description { get; set; }
  }
    public class MemberDashboardVM
    {
      
        public int TotalMembers { get; set; }
        public int ActiveMembers { get; set; }
        public int InactiveMembers { get; set; }
        public int NewThisMonth { get; set; }

     
        public int FullyCompleted { get; set; }  
        public int StepOneDone { get; set; } 
        public int StepTwoDone { get; set; } 
        public int StepThreeDone { get; set; }  
        public int PendingSetup { get; set; }  

       
        public int MaleCount { get; set; }
        public int FemaleCount { get; set; }
        public int OtherGenderCount { get; set; }

    
        public decimal TotalActiveLoanAmount { get; set; }
        public decimal TotalLoanOutstanding { get; set; }
        public decimal TotalEmergencyLoanAmount { get; set; }
        public decimal TotalFDAmount { get; set; }
        public decimal TotalShareAmount { get; set; }
        public decimal TotalCompulsoryDeposit { get; set; }
        public decimal TotalOtherDeposit { get; set; }

        public int PropResidential { get; set; }
        public int PropCommercial { get; set; }
        public int PropIndustrial { get; set; }
        public int PropAgricultural { get; set; }
        public int PropOther { get; set; }

        
        public List<MemberRow> RecentMembers { get; set; } = new();

     
        public List<MemberLoanRow> ActiveLoanMembers { get; set; } = new();

        public List<IncompleteRow> IncompleteSetup { get; set; } = new();

       
        public List<MonthJoin> MonthlyJoiners { get; set; } = new();

        
        public List<StateStat> StateStats { get; set; } = new();
    }

    public class MemberRow
    {
        public int Id { get; set; }
        public string MemberCode { get; set; } = "";
        public string MemberFullName { get; set; } = "";
        public string? Mobile { get; set; }
        public string? Email { get; set; }
        public string? Gender { get; set; }
        public DateTime JoinDate { get; set; }
        public bool IsActive { get; set; }
        public bool IsMemberCreated { get; set; }
        public bool HasBankAccount { get; set; }
        public bool HasSecurityCheques { get; set; }
        public string? PhotoPath { get; set; }
        public string? State { get; set; }
    }

    public class MemberLoanRow
    {
        public int MemberId { get; set; }
        public string MemberCode { get; set; } = "";
        public string MemberFullName { get; set; } = "";
        public int TotalLoans { get; set; }
        public decimal TotalLoanAmount { get; set; }
        public decimal Outstanding { get; set; }
        public int OverdueEMIs { get; set; }
        public decimal TotalELAmount { get; set; }  
    }

    public class IncompleteRow
    {
        public int Id { get; set; }
        public string MemberCode { get; set; } = "";
        public string MemberFullName { get; set; } = "";
        public bool IsMemberCreated { get; set; }
        public bool HasBankAccount { get; set; }
        public bool HasSecurityCheques { get; set; }
        public DateTime JoinDate { get; set; }
        public string? Mobile { get; set; }
    }

    public class MonthJoin
    {
        public string Month { get; set; } = "";
        public int Count { get; set; }
    }

    public class StateStat
    {
        public string State { get; set; } = "";
        public int Count { get; set; }
    }
}


