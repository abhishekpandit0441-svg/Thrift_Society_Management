using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Thrift_Society_Management_PVR_LTD_2026.Models.Members_Model
{
   
    public class MemberExpense
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)] 
        public int ExpenseId { get; set; }



      
        public string? Description { get; set; }

       
        public decimal Amount { get; set; }

       
        public DateTime ExpenseDate { get; set; }

      
        public string? Notes { get; set; }

     
        public Member? Member { get; set; }
   
        public bool IsReimbursable { get; set; } = false;

    }

}
