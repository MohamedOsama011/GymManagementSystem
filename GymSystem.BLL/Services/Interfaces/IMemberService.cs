using GymSystem.Models.DTOs;

namespace GymSystem.BLL.Services.Interfaces
{
    public interface IMemberService
    {
        Task<PagedResultDto<MemberDTO>> GetAllAsync(string? search, int page = 1, int pageSize = 8);
        Task<MemberDTO?> GetByIdAsync(int id);
        Task<bool> EmailExistsAsync(string email, int? excludeMemberId = null);
        Task CreateAsync(MemberCreateDTO dto);
        Task UpdateAsync(MemberUpdateDTO dto);
        Task DeleteAsync(int id);
        Task<bool> ExistsAsync(int id);
    }
}
