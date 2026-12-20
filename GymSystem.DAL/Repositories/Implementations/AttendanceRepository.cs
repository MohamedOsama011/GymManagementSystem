using GymSystem.DAL.Data;
using GymSystem.DAL.Repositories.Interfaces;
using GymSystem.Models.DTOs;
using GymSystem.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace GymSystem.DAL.Repositories.Implementations
{
    public class AttendanceRepository : GenericRepository<AttendanceRecord>, IAttendanceRepository
    {
        public AttendanceRepository(AppDbContext context) : base(context) { }

        public async Task<IEnumerable<AttendanceRecord>> GetByMemberAsync(int memberId)
            => await _dbSet
                .AsNoTracking()
                .Include(a => a.Member)
                .Where(a => a.MemberId == memberId)
                .OrderByDescending(a => a.CheckInTime)
                .ToListAsync();

        public async Task<IEnumerable<AttendanceRecord>> GetTodayAsync()
        {
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);

            return await _dbSet
                .AsNoTracking()
                .Include(a => a.Member)
                .Where(a => a.CheckInTime >= today && a.CheckInTime < tomorrow)
                .OrderByDescending(a => a.CheckInTime)
                .ToListAsync();
        }

        public async Task<AttendanceRecord?> GetOpenCheckInAsync(int memberId)
            => await _dbSet
                .AsNoTracking()
                .Where(a => a.MemberId == memberId && a.CheckOutTime == null)
                .OrderByDescending(a => a.CheckInTime)
                .FirstOrDefaultAsync();

        public async Task<IEnumerable<AttendanceRecord>> GetFilteredAsync(DateTime? fromDate, DateTime? toDate, int? memberId)
        {
            var query = _dbSet
                .AsNoTracking()
                .Include(a => a.Member)
                .AsQueryable();

            if (memberId.HasValue)
            {
                query = query.Where(a => a.MemberId == memberId.Value);
            }

            if (fromDate.HasValue)
            {
                var from = fromDate.Value.Date;
                query = query.Where(a => a.CheckInTime >= from);
            }

            if (toDate.HasValue)
            {
                var toExclusive = toDate.Value.Date.AddDays(1);
                query = query.Where(a => a.CheckInTime < toExclusive);
            }

            return await query
                .OrderByDescending(a => a.CheckInTime)
                .ToListAsync();
        }

        public async Task<AttendanceStatsDto> GetStatsAsync(int? memberId = null)
        {
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);

            var query = _dbSet.AsNoTracking().AsQueryable();
            query = memberId.HasValue
                ? query.Where(a => a.MemberId == memberId.Value)
                : query.Where(a => a.CheckInTime >= today && a.CheckInTime < tomorrow);

            var totalCheckIns = await query.CountAsync();
            var activeMembers = await query.CountAsync(a => a.CheckOutTime == null);

            var completed = await query
                .Where(a => a.CheckOutTime != null)
                .Select(a => new { a.CheckInTime, CheckOutTime = a.CheckOutTime!.Value })
                .ToListAsync();

            var completedDurations = completed.Count > 0
                ? completed.Average(a => (a.CheckOutTime - a.CheckInTime).TotalMinutes)
                : 0;

            var checkInTimes = await query
                .Select(a => a.CheckInTime)
                .ToListAsync();

            DateTime? busiestDay = checkInTimes.Count > 0
                ? checkInTimes.GroupBy(t => t.Date).OrderByDescending(g => g.Count()).First().Key
                : null;

            var peakHour = checkInTimes.Count > 0
                ? checkInTimes.GroupBy(t => t.Hour).OrderByDescending(g => g.Count()).First().Key
                : 0;

            return new AttendanceStatsDto
            {
                TotalCheckIns = totalCheckIns,
                ActiveMembers = activeMembers,
                AverageDurationMinutes = completedDurations,
                BusiestDay = busiestDay,
                PeakHour = peakHour
            };
        }
    }
}
