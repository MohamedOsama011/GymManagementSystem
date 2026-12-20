using GymSystem.Models.Entities;

namespace GymSystem.DAL.Repositories.Interfaces
{
    public interface IMemberRepository : IGenericRepository<Member>
    {
        Task<(List<Member> Items, int TotalCount, int Page)> GetPagedWithDetailsAsync(string? search, int page, int pageSize);
        Task<Member?> GetWithDetailsAsync(int id);
        Task<IEnumerable<Member>> GetByTrainerAsync(int trainerId);
        Task<bool> ExistsByEmailAsync(string email, int? excludeMemberId = null);
    }
}
