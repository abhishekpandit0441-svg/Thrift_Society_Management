using Thrift_Society_Management_PVR_LTD_2026.Models.Office_Model;

namespace Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model
{
    public class City
    {
        public int CityId { get; set; }
        public string? CityName { get; set; }

        public int StateId { get; set; }
        public State? State { get; set; }

        public ICollection<Employee> Employees { get; set; } = new List<Employee>();
        public ICollection<Vendor> Vendors { get; set; } = new List<Vendor>();
    }
}
