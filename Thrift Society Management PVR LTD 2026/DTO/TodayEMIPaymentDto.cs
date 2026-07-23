namespace Thrift_Society_Management_PVR_LTD_2026.DTO
{
    public class TodayEMIPaymentDto
    {
        public int Id { get; set; }
        public string? MemberName { get; set; }
        public string? MemberCode { get; set; }
        public int LoanId { get; set; }
        public decimal EMIAmount { get; set; }
        public decimal Penalty { get; set; }
        public DateTime? PaidOn { get; set; }
        public DateTime? PaymentDate { get; set; }
    }
}
