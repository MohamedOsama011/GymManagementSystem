using GymSystem.BLL.Services.Interfaces;
using Hangfire;

namespace GymSystem.Web.BackgroundJobs
{
    public class ExpireOverdueSubscriptionsJob
    {
        private readonly ISubscriptionService _subscriptionService;

        public ExpireOverdueSubscriptionsJob(ISubscriptionService subscriptionService)
        {
            _subscriptionService = subscriptionService;
        }

        [AutomaticRetry(Attempts = 3)]
        public async Task ExecuteAsync()
        {
            await _subscriptionService.ExpireOverdueSubscriptionsAsync();
        }
    }
}
