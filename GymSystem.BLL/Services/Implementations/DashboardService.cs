using GymSystem.BLL.Services.Interfaces;
using GymSystem.DAL.UnitOfWork.Interfaces;
using GymSystem.Models.DTOs;
using GymSystem.Models.Entities;

namespace GymSystem.BLL.Services.Implementations
{
    public class DashboardService : IDashboardService
    {
        private readonly IUnitOfWork _uow;

        public DashboardService(IUnitOfWork uow) => _uow = uow;

        public async Task<DashboardDto> GetDashboardDataAsync()
        {
            var today = DateTime.Today;

            var totalMembers = await _uow.Repository<Member>().CountAsync();
            var activeSubscriptions = await _uow.Repository<Subscription>()
                .CountAsync(s => s.Status == "Active" && s.EndDate >= today);
            var totalClasses = await _uow.Repository<GymClass>().CountAsync();

            var todayRecords = (await _uow.Attendance.GetTodayAsync()).ToList();
            var expiring = await _uow.Subscriptions.GetExpiringSoonAsync(7);

            return new DashboardDto
            {
                TotalMembers = totalMembers,
                ActiveSubscriptions = activeSubscriptions,
                TodayAttendance = todayRecords.Count,
                TotalClasses = totalClasses,

                ExpiringSubscriptions = expiring.Select(s => new ExpiringSubscriptionDto
                {
                    MemberId = s.MemberId,
                    MemberName = s.Member?.FullName ?? "Unknown",
                    PlanName = s.Plan?.Name ?? "Unknown Plan",
                    EndDate = s.EndDate
                }).OrderBy(s => s.EndDate)
                  .ToList(),

                TodayCheckIns = todayRecords.Select(a => new TodayAttendanceDto
                {
                    AttendanceId = a.Id,
                    MemberName = a.Member?.FullName ?? "Unknown",
                    CheckInTime = a.CheckInTime,
                    CheckOutTime = a.CheckOutTime
                }).OrderByDescending(a => a.CheckInTime)
                  .ToList()
            };
        }
    }
}
