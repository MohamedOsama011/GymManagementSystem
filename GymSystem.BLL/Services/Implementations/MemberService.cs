using GymSystem.BLL.Services.Interfaces;
using GymSystem.DAL.UnitOfWork.Interfaces;
using GymSystem.Models.DTOs;
using GymSystem.Models.Entities;
using Microsoft.Extensions.Logging;

namespace GymSystem.BLL.Services.Implementations
{
    public class MemberService : IMemberService
    {
        private readonly IUnitOfWork _uow;
        private readonly IRealtimeNotifier _realtimeNotifier;
        private readonly ILogger<MemberService> _logger;

        public MemberService(
            IUnitOfWork uow,
            IRealtimeNotifier realtimeNotifier,
            ILogger<MemberService> logger)
        {
            _uow = uow;
            _realtimeNotifier = realtimeNotifier;
            _logger = logger;
        }

        public async Task<PagedResultDto<MemberDTO>> GetAllAsync(string? search, int page = 1, int pageSize = 8)
        {
            pageSize = Math.Clamp(pageSize, 1, 50);

            var (members, totalCount, safePage) =
                await _uow.Members.GetPagedWithDetailsAsync(search, page, pageSize);

            return new PagedResultDto<MemberDTO>
            {
                Items = members.Select(MapToDto).ToList(),
                Page = safePage,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public async Task<MemberDTO?> GetByIdAsync(int id)
        {
            var member = await _uow.Members.GetWithDetailsAsync(id);
            return member == null ? null : MapToDto(member);
        }

        public Task<bool> EmailExistsAsync(string email, int? excludeMemberId = null)
            => _uow.Members.ExistsByEmailAsync(email, excludeMemberId);

        public async Task CreateAsync(MemberCreateDTO dto)
        {
            var member = new Member
            {
                FullName = dto.FullName,
                Email = dto.Email.Trim(),
                Phone = dto.Phone?.Trim() ?? string.Empty,
                DateOfBirth = dto.DateOfBirth,
                PhotoPath = dto.PhotoPath,
                TrainerId = dto.TrainerId
            };

            await _uow.Members.AddAsync(member);
            await _uow.SaveChangesAsync();

            _logger.LogInformation("Member {MemberId} created", member.Id);

            await _realtimeNotifier.NotifyDashboardUpdatedAsync();
        }

        public async Task UpdateAsync(MemberUpdateDTO dto)
        {
            var member = await _uow.Members.GetByIdAsync(dto.Id);
            if (member == null)
            {
                _logger.LogWarning("Member {MemberId} not found for update", dto.Id);
                return;
            }

            member.FullName = dto.FullName.Trim();
            member.Email = dto.Email.Trim();
            member.Phone = dto.Phone?.Trim() ?? string.Empty;
            member.DateOfBirth = dto.DateOfBirth;
            member.PhotoPath = dto.PhotoPath;
            member.TrainerId = dto.TrainerId;

            _uow.Members.Update(member);
            await _uow.SaveChangesAsync();

            _logger.LogInformation("Member {MemberId} updated", member.Id);

            await _realtimeNotifier.NotifyDashboardUpdatedAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var member = await _uow.Members.GetByIdAsync(id);
            if (member != null)
            {
                _uow.Members.Delete(member);
                await _uow.SaveChangesAsync();

                _logger.LogInformation("Member {MemberId} deleted", id);

                await _realtimeNotifier.NotifyDashboardUpdatedAsync();
            }
            else
            {
                _logger.LogWarning("Member {MemberId} not found for deletion", id);
            }
        }

        public Task<bool> ExistsAsync(int id)
            => _uow.Members.ExistsAsync(m => m.Id == id);

        private static MemberDTO MapToDto(Member member) => new()
        {
            Id = member.Id,
            FullName = member.FullName,
            Email = member.Email,
            Phone = member.Phone,
            DateOfBirth = member.DateOfBirth,
            PhotoPath = member.PhotoPath,
            TrainerId = member.TrainerId,
            TrainerName = member.Trainer?.FullName ?? "No Trainer",
            ActivePlanName = member.Subscriptions
                .Where(IsActive)
                .OrderByDescending(s => s.StartDate)
                .Select(s => s.Plan.Name)
                .FirstOrDefault(),
            SubscriptionStatus = member.Subscriptions.Any(IsActive) ? "Active" : "Inactive"
        };

        private static bool IsActive(Subscription subscription)
            => subscription.Status == "Active" && subscription.EndDate.Date >= DateTime.Today;
    }
}
