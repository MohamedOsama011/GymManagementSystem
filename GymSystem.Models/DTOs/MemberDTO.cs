using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GymSystem.Models.DTOs
{
    public class MemberDTO
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public DateTime DateOfBirth { get; set; }
        public string? PhotoPath { get; set; }
        public int? TrainerId { get; set; }
        public string? TrainerName { get; set; }
        public string? ActivePlanName { get; set; }
        public string SubscriptionStatus { get; set; } = "None";
    }
}
