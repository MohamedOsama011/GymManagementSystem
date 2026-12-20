using GymSystem.DAL.Data;
using GymSystem.DAL.Repositories.Interfaces;
using GymSystem.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace GymSystem.DAL.Repositories.Implementations
{
    public class SubscriptionRepository : GenericRepository<Subscription>, ISubscriptionRepository
    {
        public SubscriptionRepository(AppDbContext context) : base(context) { }

        public async Task<IEnumerable<Subscription>> GetAllWithDetailsAsync()
            => await _dbSet
                .AsNoTracking()
                .Include(s => s.Member)
                .Include(s => s.Plan)
                .OrderByDescending(s => s.StartDate)
                .ToListAsync();

        public async Task<(List<Subscription> Items, int TotalCount, int Page)> GetPagedWithDetailsAsync(int page, int pageSize)
        {
            var query = _dbSet
                .AsNoTracking()
                .Include(s => s.Member)
                .Include(s => s.Plan)
                .AsQueryable();

            var totalCount = await query.CountAsync();
            var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);
            var safePage = Math.Clamp(page, 1, Math.Max(1, totalPages));

            var items = await query
                .OrderByDescending(s => s.StartDate)
                .Skip((safePage - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, totalCount, safePage);
        }

        public async Task<Subscription?> GetActiveSubscriptionAsync(int memberId)
            => await _dbSet
                .Include(s => s.Plan)
                .Where(s => s.MemberId == memberId && s.Status == "Active")
                .OrderByDescending(s => s.StartDate)
                .FirstOrDefaultAsync();

        public async Task<IEnumerable<Subscription>> GetExpiringSoonAsync(int daysAhead)
        {
            var today = DateTime.Today;
            var cutoff = today.AddDays(daysAhead);

            return await _dbSet
                .AsNoTracking()
                .Include(s => s.Member)
                .Include(s => s.Plan)
                .Where(s => s.Status == "Active" && s.EndDate >= today && s.EndDate <= cutoff)
                .OrderBy(s => s.EndDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<Subscription>> GetByMemberAsync(int memberId)
            => await _dbSet
                .AsNoTracking()
                .Include(s => s.Plan)
                .Where(s => s.MemberId == memberId)
                .OrderByDescending(s => s.StartDate)
                .ToListAsync();

        public Task<int> MarkOverdueAsExpiredAsync(DateTime today)
            => _dbSet
                .Where(s => s.Status == "Active" && s.EndDate.Date < today)
                .ExecuteUpdateAsync(setters => setters.SetProperty(s => s.Status, "Expired"));
    }
}
