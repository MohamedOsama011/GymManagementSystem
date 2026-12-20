namespace GymSystem.Models.DTOs
{
    public class AttendanceStatsDto
    {
        public int TotalCheckIns { get; set; }
        public int ActiveMembers { get; set; }
        public double AverageDurationMinutes { get; set; }
        public DateTime? BusiestDay { get; set; }
        public int PeakHour { get; set; }
    }
}
