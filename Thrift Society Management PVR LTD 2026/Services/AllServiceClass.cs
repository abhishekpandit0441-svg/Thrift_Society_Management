using Thrift_Society_Management_PVR_LTD_2026.Data;
using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace Thrift_Society_Management_PVR_LTD_2026.Services
{
    public class AllServiceClass
    {
        private readonly ApplicationDbContext _context;

        public AllServiceClass(ApplicationDbContext context)
        {
            _context = context;
        }

        public List<object> GetCitiesByState(int stateId)
        {
            var cities = _context.Cities
                .Where(c => c.StateId == stateId)
                .Select(c => new { c.CityId, c.CityName })
                .ToList<object>();

            return cities;
        }
    }
}
