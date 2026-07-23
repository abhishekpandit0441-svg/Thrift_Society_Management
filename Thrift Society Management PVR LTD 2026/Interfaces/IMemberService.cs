namespace Thrift_Society_Management_PVR_LTD_2026.Interfaces
{
    public interface IMemberService
    {
        Task<object?> GetMemberDetailsAsync(int memberId);
    }

}
