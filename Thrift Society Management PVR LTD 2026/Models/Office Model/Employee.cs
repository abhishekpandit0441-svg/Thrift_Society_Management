using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;

namespace Thrift_Society_Management_PVR_LTD_2026.Models.Office_Model
{

    public class Employee
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int EmployeeId { get; set; }

      
        [Required, MaxLength(100)]
        [Display(Name = "Full Name")]
        public string FullName { get; set; }

        [Display(Name = "Profile Picture")]
        public string? ProfileImagePath { get; set; } 

        [NotMapped]
        [Display(Name = "Upload Photo")]
        public IFormFile? ProfileImageFile { get; set; } 

        [Required, MaxLength(100)]
        [EmailAddress]
        [Display(Name = "Email Address")]
        public string? Email { get; set; }

        [Required, MaxLength(15)]
        [Display(Name = "Contact Number")]
        public string? PhoneNumber { get; set; }

        [MaxLength(150)]
        [Display(Name = "Address")]
        public string? Address { get; set; }

        public int? StateId { get; set; }
        public State? State { get; set; }
        public int? CityId { get; set; }
        public City? City { get; set; }

        [Display(Name = "Date of Birth")]
        public DateTime? DateOfBirth { get; set; }

        [Display(Name = "Gender")]
        public GenderType Gender { get; set; }

   
        [Required]
        [Display(Name = "Department")]
        public DepartmentType Department { get; set; }

        [Required, MaxLength(100)]
        [Display(Name = "Designation")]
        public string? Designation { get; set; }

        [Required]
        [Display(Name = "Employment Type")]
        public EmploymentType EmploymentType { get; set; }

        [Required]
        [Display(Name = "Date of Joining")]
        public DateTime DateOfJoining { get; set; } = DateTime.Now;

        [Display(Name = "Date of Resignation")]
        public DateTime? DateOfResignation { get; set; }

        [Display(Name = "Is Active")]
        public bool IsActive { get; set; } = true;

      
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Base Salary")]
        public decimal BaseSalary { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Allowances")]
        public decimal? Allowances { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Deductions")]
        public decimal? Deductions { get; set; }

        [NotMapped]
        [Display(Name = "Net Salary")]
        public decimal NetSalary => BaseSalary + (Allowances ?? 0) - (Deductions ?? 0);

       
        [MaxLength(100)]
        [Display(Name = "Bank Name")]
        public string? BankName { get; set; }

        [MaxLength(50)]
        [Display(Name = "Account Number")]
        public string? AccountNumber { get; set; }

        [MaxLength(20)]
        [Display(Name = "IFSC Code")]
        public string? IFSCCode { get; set; }

     
        [MaxLength(100)]
        [Display(Name = "Created By")]
        public string? CreatedBy { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [MaxLength(100)]
        [Display(Name = "Updated By")]
        public string? UpdatedBy { get; set; }

        public DateTime? UpdatedAt { get; set; }
    }

 

    public enum GenderType
    {
        Male = 1,
        Female = 2,
        Other = 3
    }

    public enum EmploymentType
    {
        Permanent = 1,
        Contract = 2,
        Intern = 3,
        PartTime = 4,
        Consultant = 5
    }

  
}
