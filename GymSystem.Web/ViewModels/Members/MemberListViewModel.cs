namespace GymSystem.Web.ViewModels.Members
{
    public class MemberListViewModel
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string? PhotoPath { get; set; }
        public string? TrainerName { get; set; }
        public string? ActivePlanName { get; set; }
        public string SubscriptionStatus { get; set; } = "None";
    }
}
