using GymSystem.BLL.Services.Interfaces;
using GymSystem.Web.Configuration;
using GymSystem.Web.Services;
using Hangfire;
using Microsoft.Extensions.Options;

namespace GymSystem.Web.BackgroundJobs
{
    public class SubscriptionExpiryReminderJob
    {
        private readonly ISubscriptionService _subscriptionService;
        private readonly IEmailService _emailService;
        private readonly BackgroundJobSettings _settings;
        private readonly ILogger<SubscriptionExpiryReminderJob> _logger;

        public SubscriptionExpiryReminderJob(
            ISubscriptionService subscriptionService,
            IEmailService emailService,
            IOptions<BackgroundJobSettings> settings,
            ILogger<SubscriptionExpiryReminderJob> logger)
        {
            _subscriptionService = subscriptionService;
            _emailService = emailService;
            _settings = settings.Value;
            _logger = logger;
        }

        [AutomaticRetry(Attempts = 3)]
        public async Task ExecuteAsync()
        {
            var daysAhead = Math.Max(1, _settings.ReminderDaysAhead);
            var expiring = (await _subscriptionService.GetExpiringSoonAsync(daysAhead)).ToList();

            if (expiring.Count == 0)
            {
                _logger.LogInformation("No subscriptions expiring within {DaysAhead} day(s)", daysAhead);
                return;
            }

            var sent = 0;
            var skipped = 0;
            var failed = 0;

            foreach (var subscription in expiring)
            {
                if (string.IsNullOrWhiteSpace(subscription.MemberEmail))
                {
                    skipped++;
                    _logger.LogWarning(
                        "Skipped expiry reminder for member {MemberId}: no email address",
                        subscription.MemberId);
                    continue;
                }

                var subject = $"Your {subscription.PlanName} membership expires on {subscription.EndDate:yyyy-MM-dd}";
                var body = BuildReminderEmail(subscription.MemberName, subscription.PlanName, subscription.EndDate);

                try
                {
                    var emailSent = await _emailService.SendAsync(subscription.MemberEmail, subject, body);
                    if (emailSent)
                    {
                        sent++;
                        _logger.LogInformation(
                            "Expiry reminder sent to member {MemberId} ({MemberEmail}) for {PlanName} ending {EndDate:yyyy-MM-dd}",
                            subscription.MemberId,
                            subscription.MemberEmail,
                            subscription.PlanName,
                            subscription.EndDate);
                    }
                    else
                    {
                        skipped++;
                        _logger.LogInformation(
                            "Expiry reminder skipped (email notifications disabled) for member {MemberId} ({MemberEmail}) - {PlanName} ends {EndDate:yyyy-MM-dd}",
                            subscription.MemberId,
                            subscription.MemberEmail,
                            subscription.PlanName,
                            subscription.EndDate);
                    }
                }
                catch (Exception ex)
                {
                    failed++;
                    _logger.LogError(
                        ex,
                        "Failed to send expiry reminder to member {MemberId} ({MemberEmail})",
                        subscription.MemberId,
                        subscription.MemberEmail);
                }
            }

            _logger.LogInformation(
                "Subscription expiry reminders processed: {Total}, sent {Sent}, skipped {Skipped}, failed {Failed}",
                expiring.Count,
                sent,
                skipped,
                failed);
        }

        private static string BuildReminderEmail(string memberName, string planName, DateTime endDate)
        {
            var safeName = System.Net.WebUtility.HtmlEncode(memberName);
            var safePlan = System.Net.WebUtility.HtmlEncode(planName);

            return $@"
<!DOCTYPE html>
<html>
<body style=""font-family: Arial, Helvetica, sans-serif; color: #1f2937; line-height: 1.6;"">
  <div style=""max-width: 560px; margin: 0 auto; padding: 24px; border: 1px solid #e5e7eb; border-radius: 12px;"">
    <h2 style=""margin-top: 0; color: #2563eb;"">Gym Management</h2>
    <p>Hello {safeName},</p>
    <p>Your <strong>{safePlan}</strong> membership is expiring on <strong>{endDate:dddd, MMMM d, yyyy}</strong>.</p>
    <p>Please visit the reception or contact the gym to renew your subscription and keep your access active.</p>
    <p style=""margin-bottom: 0;"">See you at the gym!</p>
  </div>
</body>
</html>";
        }
    }
}
