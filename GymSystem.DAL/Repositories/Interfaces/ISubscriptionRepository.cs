using GymSystem.Models.Entities;

namespace GymSystem.DAL.Repositories.Interfaces
{
    public interface ISubscriptionRepository : IGenericRepository<Subscription>
    {
        Task<(List<Subscription> Items, int TotalCount, int Page)> GetPagedWithDetailsAsync(int page, int pageSize);
        Task<IEnumerable<Subscription>> GetAllWithDetailsAsync();
        Task<Subscription?> GetActiveSubscriptionAsync(int memberId);
        Task<IEnumerable<Subscription>> GetExpiringSoonAsync(int daysAhead);
        Task<IEnumerable<Subscription>> GetByMemberAsync(int memberId);
        Task<int> MarkOverdueAsExpiredAsync(DateTime today);
    }
}
