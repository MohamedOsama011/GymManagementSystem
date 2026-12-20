using System;

namespace GymSystem.Models.DTOs
{
    public class AttendanceRealtimeEventDto
    {
        public int AttendanceId { get; set; }
        public int MemberId { get; set; }
        public string MemberName { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
        public bool IsCheckOut { get; set; }
        public double? DurationMinutes { get; set; }
    }
}
