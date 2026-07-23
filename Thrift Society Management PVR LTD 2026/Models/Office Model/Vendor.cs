using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Bank_Account_Model;
using System.ComponentModel.DataAnnotations;

namespace Thrift_Society_Management_PVR_LTD_2026.Models.Office_Model
{
    public class Vendor
    {
        [Key]
        public int VendorId { get; set; }

        public string VendorCode { get; set; } = $"VEN-{Guid.NewGuid().ToString().Substring(0, 6).ToUpper()}";

        public string? VendorName { get; set; }
        public string? ContactPerson { get; set; }

       
        public string? Phone { get; set; }

      
        public string? Email { get; set; }

      
        public string? Address { get; set; }


        public int StateId { get; set; }
        public State? State { get; set; }

        public int CityId { get; set; }
        public City? City { get; set; }



        public string? Pincode { get; set; }

   
        public string? GSTNumber { get; set; }

      
        public string? PANNumber { get; set; }

        [Display(Name = "Opening Balance")]
        public decimal OpeningBalance { get; set; } = 0;

        public decimal CurrentBalance { get; set; } = 0;

        public bool IsActive { get; set; } = true;

        public ICollection<BankAccount>? BankAccounts { get; set; } = new List<BankAccount>();
        public ICollection<VendorTransaction>? VendorTransactions { get; set; } = new List<VendorTransaction>();

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
        public bool IsDeleted { get; set; } = false;
    }
}
