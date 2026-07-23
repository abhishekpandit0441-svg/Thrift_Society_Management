using System.ComponentModel.DataAnnotations;

namespace Thrift_Society_Management_PVR_LTD_2026.Models.Members_Model
{
    public class BondVM
    {
      
        public int MemberId { get; set; }
        public string MemberCode { get; set; }
        public string MemberFullName { get; set; }
        public string FatherOrHusbandName { get; set; }
        public string Address { get; set; }
        public string MobileNumber { get; set; }
        public string AadharNumber { get; set; }


        [Range(1000, 1000000)]
        public decimal LoanAmount { get; set; }

        public string LoanAmountWords { get; set; }
        public int Installments { get; set; }
        public decimal InterestRate { get; set; }

      
        public List<BondGuarantorVM> Guarantors { get; set; } = new();

     
        public DateTime BondDate { get; set; } = DateTime.Now;
    }

    public class BondGuarantorVM
    {
        public string Name { get; set; }
        public string Relation { get; set; }
        public string MobileNumber { get; set; }
        public string Address { get; set; }
        public string AadharNumber { get; set; }
    }

}
