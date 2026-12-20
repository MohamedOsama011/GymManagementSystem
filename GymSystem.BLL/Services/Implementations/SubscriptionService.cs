using GymSystem.BLL.Services.Interfaces;
using GymSystem.DAL.UnitOfWork.Interfaces;
using GymSystem.Models.DTOs;
using GymSystem.Models.Entities;
using Microsoft.Extensions.Logging;

namespace GymSystem.BLL.Services.Implementations
{
    public class SubscriptionService : ISubscriptionService
    {
        private readonly IUnitOfWork _uow;
        private readonly IRealtimeNotifier _realtimeNotifier;
        private readonly ILogger<SubscriptionService> _logger;

        public SubscriptionService(
            IUnitOfWork uow,
            IRealtimeNotifier realtimeNotifier,
            ILogger<SubscriptionService> logger)
        {
            _uow = uow;
            _realtimeNotifier = realtimeNotifier;
            _logger = logger;
        }

        public async Task<PagedResultDto<SubscriptionDto>> GetAllAsync(int page = 1, int pageSize = 10)
        {
            pageSize = Math.Clamp(pageSize, 1, 50);

            var (subscriptions, totalCount, safePage) =
                await _uow.Subscriptions.GetPagedWithDetailsAsync(page, pageSize);

            return new PagedResultDto<SubscriptionDto>
            {
                Items = subscriptions.Select(MapToDto).ToList(),
                Page = safePage,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public async Task<SubscriptionAssignDto?> GetAssignAsync(int memberId)
        {
            var member = await _uow.Members.GetWithDetailsAsync(memberId);
            if (member == null)
            {
                return null;
            }

            var activeSubscription = member.Subscriptions
                .Where(IsActive)
                .OrderByDescending(s => s.StartDate)
                .FirstOrDefault();

            var plans = await _uow.MembershipPlans.GetAllAsync();

            return new SubscriptionAssignDto
            {
                MemberId = member.Id,
                MemberName = member.FullName,
                CurrentSubscription = activeSubscription == null
                    ? null
                    : MapToDto(activeSubscription),
                AvailablePlans = plans
                    .OrderBy(p => p.Name)
                    .Select(MapPlanToDto)
                    .ToList()
            };
        }

        public async Task AssignAsync(SubscriptionAssignRequestDto dto)
        {
            var member = await _uow.Members.GetByIdAsync(dto.MemberId);
            if (member == null)
            {
                _logger.LogWarning(
                    "Subscription assignment failed: member {MemberId} not found",
                    dto.MemberId);
                throw new ArgumentException("Member not found.", nameof(dto.MemberId));
            }

            var plan = await _uow.MembershipPlans.GetByIdAsync(dto.PlanId);
            if (plan == null)
            {
                _logger.LogWarning(
                    "Subscription assignment failed: plan {PlanId} not found for member {MemberId}",
                    dto.PlanId,
                    dto.MemberId);
                throw new ArgumentException("Plan not found.", nameof(dto.PlanId));
            }

            var activeSubscription = await _uow.Subscriptions.GetActiveSubscriptionAsync(dto.MemberId);
            if (activeSubscription != null)
            {
                activeSubscription.Status = "Expired";
                _uow.Subscriptions.Update(activeSubscription);
            }

            var startDate = dto.StartDate?.Date ?? DateTime.Today;
            var subscription = new Subscription
            {
                MemberId = dto.MemberId,
                PlanId = dto.PlanId,
                StartDate = startDate,
                EndDate = startDate.AddDays(plan.DurationInDays),
                Status = "Active"
            };

            await _uow.Subscriptions.AddAsync(subscription);
            await _uow.SaveChangesAsync();

            if (activeSubscription != null)
            {
                _logger.LogInformation(
                    "Previous active subscription {PreviousSubscriptionId} expired for member {MemberId}",
                    activeSubscription.Id,
                    dto.MemberId);
            }

            _logger.LogInformation(
                "Subscription {SubscriptionId} assigned to member {MemberId} on plan {PlanId} until {EndDate:yyyy-MM-dd}",
                subscription.Id,
                dto.MemberId,
                dto.PlanId,
                subscription.EndDate);

            await _realtimeNotifier.NotifyDashboardUpdatedAsync();
        }

        public async Task<IEnumerable<SubscriptionDto>> GetExpiringSoonAsync(int daysAhead = 7)
        {
            var subscriptions = await _uow.Subscriptions.GetExpiringSoonAsync(daysAhead);
            return subscriptions.Select(MapToDto);
        }

        public async Task<IEnumerable<SubscriptionReminderDto>> GetExpiringForRemindersAsync(int daysAhead = 3)
        {
            var subscriptions = await _uow.Subscriptions.GetExpiringSoonAsync(daysAhead);

            return subscriptions.Select(subscription => new SubscriptionReminderDto
            {
                SubscriptionId = subscription.Id,
                MemberId = subscription.MemberId,
                MemberName = subscription.Member?.FullName ?? string.Empty,
                MemberEmail = subscription.Member?.Email ?? string.Empty,
                PlanName = subscription.Plan?.Name ?? string.Empty,
                EndDate = subscription.EndDate
            });
        }

        public async Task<int> ExpireOverdueSubscriptionsAsync()
        {
            var expiredCount = await _uow.Subscriptions.MarkOverdueAsExpiredAsync(DateTime.Today);
            _logger.LogInformation("Expired {ExpiredCount} overdue subscription(s)", expiredCount);

            if (expiredCount > 0)
            {
                await _realtimeNotifier.NotifyDashboardUpdatedAsync();
            }

            return expiredCount;
        }

        private static bool IsActive(Subscription subscription)
            => subscription.Status == "Active" && subscription.EndDate.Date >= DateTime.Today;

        private static SubscriptionDto MapToDto(Subscription subscription)
            => new SubscriptionDto
            {
                Id = subscription.Id,
                MemberId = subscription.MemberId,
                MemberName = subscription.Member?.FullName ?? string.Empty,
                PlanId = subscription.PlanId,
                PlanName = subscription.Plan?.Name ?? string.Empty,
                PlanPrice = subscription.Plan?.Price ?? 0m,
                StartDate = subscription.StartDate,
                EndDate = subscription.EndDate,
                // A subscription that passed its end date is effectively expired,
                // even if the stored status has not been updated yet.
                Status = IsActive(subscription) ? "Active" : "Expired"
            };

        private static MembershipPlanDto MapPlanToDto(MembershipPlan plan)
            => new MembershipPlanDto
            {
                Id = plan.Id,
                Name = plan.Name,
                Price = plan.Price,
                DurationInDays = plan.DurationInDays
            };
    }
}
