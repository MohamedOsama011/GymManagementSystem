namespace GymSystem.Web.Configuration
{
    public class BackgroundJobSettings
    {
        public string ExpireOverdueCron { get; set; } = "5 0 * * *";
        public string ReminderCron { get; set; } = "0 8 * * *";
        public int ReminderDaysAhead { get; set; } = 3;
    }
}
