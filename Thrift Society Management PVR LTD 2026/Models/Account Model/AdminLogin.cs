using System.ComponentModel.DataAnnotations;

namespace Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model
{
    public class AdminLogin
    {
        public string? AccountId { get; set; }
        public string? Password { get; set; }
        [Required]
        public string? CaptchaAnswer { get; set; }

    }
}
