using GymSystem.Models.DTOs;
using GymSystem.Models.Entities;

namespace GymSystem.DAL.Repositories.Interfaces
{
    public interface IAttendanceRepository : IGenericRepository<AttendanceRecord>
    {
        Task<IEnumerable<AttendanceRecord>> GetByMemberAsync(int memberId);
        Task<IEnumerable<AttendanceRecord>> GetTodayAsync();
        Task<AttendanceRecord?> GetOpenCheckInAsync(int memberId);
        Task<IEnumerable<AttendanceRecord>> GetFilteredAsync(DateTime? fromDate, DateTime? toDate, int? memberId);
        Task<AttendanceStatsDto> GetStatsAsync(int? memberId = null);
    }
}
