using Thrift_Society_Management_PVR_LTD_2026.Models.Office_Model;
using Microsoft.Identity.Client;

namespace Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model
{
    public class State
    {
        public int StateId { get; set; }
        public string? StateName { get; set; }

        public ICollection<City> Cities { get; set; } = new List<City>();
        public ICollection<Employee> Employees { get; set; } = new List<Employee>();
        public  ICollection<Vendor> Vendor { get; set; } = new List<Vendor>();
    }

}
