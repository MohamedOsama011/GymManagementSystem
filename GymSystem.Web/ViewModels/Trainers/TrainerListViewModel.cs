namespace GymSystem.Web.ViewModels.Trainers
{
    public class TrainerListViewModel
    {
        // Weekly workload is shown relative to a full-time 40 hour week.
        private const int WeeklyHoursTarget = 40;

        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string JobTitle { get; set; } = string.Empty;
        public string? PhotoPath { get; set; }
        public int MemberCount { get; set; }
        public int ClassCount { get; set; }
        public double WeeklyHours { get; set; }
        public bool IsActive { get; set; }
        public IEnumerable<string> Specialties { get; set; } = new List<string>();

        public string PrimarySpecialty => Specialties.FirstOrDefault() ?? "General";
        public string RoleBadgeText => string.IsNullOrWhiteSpace(JobTitle)
            ? "COACH"
            : JobTitle.ToUpperInvariant();
        public int WeeklyLoadPercent => (int)Math.Min(100, Math.Round(WeeklyHours / WeeklyHoursTarget * 100));
        public string WeeklyHoursDisplay => $"{WeeklyHours:0.#} / {WeeklyHoursTarget} hrs";
        public string LoadBarColor => WeeklyLoadPercent >= 90
            ? "#e74c3c"
            : WeeklyLoadPercent >= 70
                ? "#e67e22"
                : "var(--primary)";
    }
}
