using System;

namespace GymSystem.Models.DTOs
{
    public class SubscriptionReminderDto
    {
        public int SubscriptionId { get; set; }
        public int MemberId { get; set; }
        public string MemberName { get; set; } = string.Empty;
        public string MemberEmail { get; set; } = string.Empty;
        public string PlanName { get; set; } = string.Empty;
        public DateTime EndDate { get; set; }
    }
}
