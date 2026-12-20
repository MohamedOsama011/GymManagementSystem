using GymSystem.DAL.Data;
using GymSystem.DAL.Repositories.Interfaces;
using GymSystem.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace GymSystem.DAL.Repositories.Implementations
{
    internal class MemberRepository : GenericRepository<Member>, IMemberRepository
    {
        public MemberRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<(List<Member> Items, int TotalCount, int Page)> GetPagedWithDetailsAsync(
            string? search, int page, int pageSize)
        {
            var query = _dbSet
                .AsNoTracking()
                .Include(m => m.Trainer)
                .Include(m => m.Subscriptions)
                    .ThenInclude(s => s.Plan)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                if (int.TryParse(term, out var id))
                {
                    query = query.Where(m =>
                        m.Id == id ||
                        m.FullName.Contains(term) ||
                        m.Email.Contains(term) ||
                        (m.Phone != null && m.Phone.Contains(term)));
                }
                else
                {
                    query = query.Where(m =>
                        m.FullName.Contains(term) ||
                        m.Email.Contains(term) ||
                        (m.Phone != null && m.Phone.Contains(term)));
                }
            }

            var totalCount = await query.CountAsync();
            var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);
            var safePage = Math.Clamp(page, 1, Math.Max(1, totalPages));

            var items = await query
                .OrderBy(m => m.FullName)
                .Skip((safePage - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, totalCount, safePage);
        }

        public async Task<Member?> GetWithDetailsAsync(int id)
            => await _dbSet
                .AsNoTracking()
                .Include(m => m.Trainer)
                .Include(m => m.Subscriptions)
                    .ThenInclude(s => s.Plan)
                .Include(m => m.ClassEnrollments)
                    .ThenInclude(ce => ce.GymClass)
                .Include(m => m.AttendanceRecords)
                .FirstOrDefaultAsync(m => m.Id == id);

        public async Task<IEnumerable<Member>> GetByTrainerAsync(int trainerId)
            => await _dbSet
                .AsNoTracking()
                .Where(m => m.TrainerId == trainerId)
                .Include(m => m.Subscriptions)
                    .ThenInclude(s => s.Plan)
                .ToListAsync();

        public async Task<bool> ExistsByEmailAsync(string email, int? excludeMemberId = null)
        {
            var normalizedEmail = email.Trim().ToLower();
            return await _dbSet.AnyAsync(m =>
                m.Email.ToLower() == normalizedEmail &&
                (!excludeMemberId.HasValue || m.Id != excludeMemberId.Value));
        }
    }
}
