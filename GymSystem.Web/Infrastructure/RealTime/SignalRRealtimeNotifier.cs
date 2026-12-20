using GymSystem.BLL.Services.Interfaces;
using GymSystem.Models.DTOs;
using GymSystem.Web.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace GymSystem.Web.Infrastructure.RealTime
{
    public class SignalRRealtimeNotifier : IRealtimeNotifier
    {
        private readonly IHubContext<DashboardHub> _hubContext;
        private readonly ILogger<SignalRRealtimeNotifier> _logger;

        public SignalRRealtimeNotifier(
            IHubContext<DashboardHub> hubContext,
            ILogger<SignalRRealtimeNotifier> logger)
        {
            _hubContext = hubContext;
            _logger = logger;
        }

        public async Task NotifyDashboardUpdatedAsync()
        {
            try
            {
                await _hubContext.Clients.All.SendAsync("DashboardUpdated");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to broadcast DashboardUpdated real-time event");
            }
        }

        public async Task NotifyAttendanceChangedAsync(AttendanceRealtimeEventDto payload)
        {
            try
            {
                await _hubContext.Clients.All.SendAsync("AttendanceChanged", payload);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Failed to broadcast AttendanceChanged real-time event for attendance {AttendanceId}",
                    payload.AttendanceId);
            }
        }
    }
}
