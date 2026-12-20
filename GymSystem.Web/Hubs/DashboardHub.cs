using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace GymSystem.Web.Hubs
{
    [Authorize(Roles = "Admin")]
    public class DashboardHub : Hub
    {
        // Receive-only hub: clients listen for server events and do not invoke hub methods.
    }
}
