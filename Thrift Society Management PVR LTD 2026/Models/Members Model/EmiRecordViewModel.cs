namespace Thrift_Society_Management_PVR_LTD_2026.Models.ViewModels
{
    public class EmiRecordViewModel
    {
        public int Id { get; set; }
        public int LoanId { get; set; }
        public int? MemberId { get; set; }
        public string MemberName { get; set; } = string.Empty;
        public string? MemberCode { get; set; }
        public string? PhotoPath { get; set; }
        public DateTime? EMIDate { get; set; }
        public DateTime PaymentDate { get; set; }
        public decimal PayEMIAmount { get; set; }
        public decimal? InterestPart { get; set; }
        public decimal? PrincipalPart { get; set; }
        public decimal? Penalty { get; set; }
        public decimal? LoanCr { get; set; }
        public decimal? Balance { get; set; }
        public string? Description { get; set; }
        public decimal? MonthlyEMI { get; set; }
    }
}       
 

