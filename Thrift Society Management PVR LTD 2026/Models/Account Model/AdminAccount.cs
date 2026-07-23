using System.ComponentModel.DataAnnotations;

namespace Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model
{
    public class AdminAccount
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(50)]
        public string AccountId { get; set; }

        [Required, MaxLength(256)]
        public string Password { get; set; }   

        [Required, MaxLength(100)]
        public string Name { get; set; }

        [Required, MaxLength(20)]
        public string Role { get; set; } = "Admin";  

        public bool IsActive { get; set; } = true;   

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
