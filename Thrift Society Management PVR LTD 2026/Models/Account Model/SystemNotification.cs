namespace Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model
{
    public class SystemNotification
    {
        public int Id { get; set; }
        public string? Title { get; set; }
        public string? Message { get; set; }
        public string? Module { get; set; }
        public NotificationType Type { get; set; }
        public int? ReferenceId { get; set; }
        public bool IsRead { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string? CreatedBy { get; set; }

    }
    public enum NotificationType
    {
        Info,
        Success,
        Warning,
        Error,

        // Custom Types
        Loan,
        LoanEMI,
        Share,
        FD,
        Deposit,
        Withdrawal
    }
}
