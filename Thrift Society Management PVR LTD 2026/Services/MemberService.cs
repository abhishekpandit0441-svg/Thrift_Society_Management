using Thrift_Society_Management_PVR_LTD_2026.Data;
using Thrift_Society_Management_PVR_LTD_2026.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Thrift_Society_Management_PVR_LTD_2026.Services
{
    public class MemberService : IMemberService
    {
        private readonly ApplicationDbContext _context;

        public MemberService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<object?> GetMemberDetailsAsync(int memberId)
        {
            return await _context.Members
                .Where(m => m.Id == memberId)
                .Select(m => new
                {
                    m.Id,
                    m.MemberCode,
                    m.MemberFullName,
                    m.MobileNumber,
                    m.AadharNumber,
                    m.PanCardNumber,
                    m.FatherOrHusbandName
                })
                .FirstOrDefaultAsync();
        }


    }


}
