using GymSystem.Models.DTOs;

namespace GymSystem.BLL.Services.Interfaces
{
    public interface IRealtimeNotifier
    {
        Task NotifyDashboardUpdatedAsync();
        Task NotifyAttendanceChangedAsync(AttendanceRealtimeEventDto payload);
    }
}
