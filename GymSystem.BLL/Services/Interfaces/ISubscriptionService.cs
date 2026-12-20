using GymSystem.Models.DTOs;

namespace GymSystem.BLL.Services.Interfaces
{
    public interface ISubscriptionService
    {
        Task<PagedResultDto<SubscriptionDto>> GetAllAsync(int page = 1, int pageSize = 10);
        Task<SubscriptionAssignDto?> GetAssignAsync(int memberId);
        Task AssignAsync(SubscriptionAssignRequestDto dto);
        Task<IEnumerable<SubscriptionDto>> GetExpiringSoonAsync(int daysAhead = 7);
        Task<IEnumerable<SubscriptionReminderDto>> GetExpiringForRemindersAsync(int daysAhead = 3);
        Task<int> ExpireOverdueSubscriptionsAsync();
    }
}
