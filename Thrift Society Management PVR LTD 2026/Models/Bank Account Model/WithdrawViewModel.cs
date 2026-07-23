using System;
using Microsoft.AspNetCore.Mvc.Rendering;
using Thrift_Society_Management_PVR_LTD_2026.Models.Bank_Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;

namespace Thrift_Society_Management_PVR_LTD_2026.Models.FD_Master_Model
{
    public class WithdrawViewModel
    {
       
        public FDMaster FDMaster { get; set; } = new FDMaster();

       
        public decimal Amount { get; set; }

        public TransactionMode? TransactionMode { get; set; }

        // UPI
        public string? UpiId { get; set; }
        public string? UpiReferenceNumber { get; set; }

        // Bank transfer / cheque fields
        public string? BankName { get; set; }
        public string? AccountNumber { get; set; }
        public string? IFSC { get; set; }

        public string? ChequeNumber { get; set; }
        public DateTime? ChequeDate { get; set; }
        public string? IssuingBank { get; set; }

        public int? ToBankAccountId { get; set; }
        public int? FromBankAccountId { get; set; }

        // select list populated by controller
        public SelectList? BankAccounts { get; set; }
        public BankTransaction? BankTransaction { get; set; } = new BankTransaction();

        public SocietyLeader? SocietyLeader { get; set; } = new SocietyLeader();
    }
}