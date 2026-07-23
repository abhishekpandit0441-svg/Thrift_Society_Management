using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;


   namespace Thrift_Society_Management_PVR_LTD_2026.Models.Office_Model
   { 
        public class OfficeExpense
        {
            [Key]
            [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
            public int ExpenseId { get; set; }

            // --- Basic Info ---
           
            [MaxLength(150)]
            public string? ExpenseTitle { get; set; }   

            [MaxLength(250)]
            public string? Description { get; set; }

            [Required]
            [Column(TypeName = "decimal(18,2)")]
            public decimal Amount { get; set; }

            [Required]
            public DateTime ExpenseDate { get; set; } = DateTime.Now;

            [MaxLength(100)]
            public string? Category { get; set; }

          
            public DepartmentType Department { get; set; }

            public PaymentMethodType PaymentMethod { get; set; }


            public DateTime? PaymentDate { get; set; }

            // --- Tax & Accounting ---
            [Column(TypeName = "decimal(18,2)")]
            public decimal? TaxAmount { get; set; }

            [NotMapped]
            public decimal TotalAmount => Amount + (TaxAmount ?? 0);
            public string? Notes { get; set; }         
                                                      
            //[MaxLength(50)]
                                                       
            //public string ExpenseCode { get; set; }    

            //// --- Approval Workflow ---
            //[MaxLength(50)]
            //public string Status { get; set; } = "Pending";  

            //[MaxLength(100)]
            //public string ApprovedBy { get; set; }

            //public DateTime? ApprovedDate { get; set; }

            //// --- Audit Fields ---
            //[MaxLength(100)]
            //public string CreatedBy { get; set; }

            //public DateTime CreatedAt { get; set; } = DateTime.Now;

            //[MaxLength(100)]
            //public string? UpdatedBy { get; set; }

            //public DateTime? UpdatedAt { get; set; }

            //// --- Extra Fields ---
            //public bool IsReimbursable { get; set; } = false;

            //[MaxLength(100)]
            //public string ProjectCode { get; set; }    // Optional project tag



        }
      
        public enum PaymentMethodType
        {
            Cash = 1,
            Cheque = 2,
            BankTransfer = 3,
            CreditCard = 4,
            DebitCard = 5,
            UPI = 6,            // Google Pay, PhonePe, etc.
            NetBanking = 7,
            Wallet = 8,         // Paytm, Amazon Pay, etc.
            Other = 9
        }


   }


