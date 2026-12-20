using GymSystem.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GymSystem.DAL.Data
{
    public static class DbSeeder
    {
        public static async Task SeedAsync(
            AppDbContext context,
            UserManager<IdentityUser> userManager,
            RoleManager<IdentityRole> roleManager,
            string? adminEmail = null,
            string? adminPassword = null,
            bool seedDemoData = false,
            ILogger? logger = null)
        {
            await SeedRolesAsync(roleManager);
            await SeedAdminAsync(userManager, adminEmail, adminPassword, logger);
            await SeedLookupsAsync(context);

            if (seedDemoData)
            {
                await SeedDemoDataAsync(context, logger);
            }
        }

        private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
        {
            string[] roles = { "Admin", "Trainer" };

            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }
        }

        private static async Task SeedAdminAsync(
            UserManager<IdentityUser> userManager,
            string? adminEmail,
            string? adminPassword,
            ILogger? logger)
        {
            if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
            {
                logger?.LogWarning("SeedAdmin:Email / SeedAdmin:Password are not configured. Skipping admin user seeding.");
                return;
            }

            if (await userManager.FindByEmailAsync(adminEmail) != null)
            {
                return;
            }

            var admin = new IdentityUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(admin, adminPassword);
            if (!result.Succeeded)
            {
                logger?.LogError("Failed to seed admin user: {Errors}",
                    string.Join("; ", result.Errors.Select(e => e.Description)));
                return;
            }

            await userManager.AddToRoleAsync(admin, "Admin");
            logger?.LogInformation("Seeded admin user {Email}.", adminEmail);
        }

        private static async Task SeedLookupsAsync(AppDbContext context)
        {
            var hasChanges = false;

            if (!await context.MembershipPlans.AnyAsync())
            {
                context.MembershipPlans.AddRange(
                    new MembershipPlan { Name = "Day Pass", Price = 50, DurationInDays = 1 },
                    new MembershipPlan { Name = "Standard", Price = 300, DurationInDays = 30 },
                    new MembershipPlan { Name = "Premium", Price = 800, DurationInDays = 90 },
                    new MembershipPlan { Name = "Annual", Price = 2500, DurationInDays = 365 }
                );
                hasChanges = true;
            }

            if (!await context.ClassCategories.AnyAsync())
            {
                context.ClassCategories.AddRange(
                    new ClassCategory { Name = "Cardio" },
                    new ClassCategory { Name = "HIIT" },
                    new ClassCategory { Name = "Yoga" },
                    new ClassCategory { Name = "Cycling" },
                    new ClassCategory { Name = "Boxing" },
                    new ClassCategory { Name = "Powerlifting" }
                );
                hasChanges = true;
            }

            if (!await context.Specialties.AnyAsync())
            {
                context.Specialties.AddRange(
                    new Specialty { Name = "Yoga" },
                    new Specialty { Name = "Boxing" },
                    new Specialty { Name = "Powerlifting" },
                    new Specialty { Name = "Cardio" },
                    new Specialty { Name = "Nutrition" }
                );
                hasChanges = true;
            }

            if (hasChanges)
            {
                await context.SaveChangesAsync();
            }
        }

        private static async Task SeedDemoDataAsync(AppDbContext context, ILogger? logger)
        {
            if (await context.Trainers.AnyAsync() || await context.Members.AnyAsync())
            {
                return;
            }

            var today = DateTime.Today;

            var specialties = await context.Specialties.ToDictionaryAsync(s => s.Name);
            var categories = await context.ClassCategories.ToDictionaryAsync(c => c.Name);
            var plans = await context.MembershipPlans.ToDictionaryAsync(p => p.Name);

            // --- Trainers ---
            var trainers = new List<Trainer>
            {
                new()
                {
                    FullName = "Ahmed Hassan",
                    JobTitle = "Strength & Conditioning Coach",
                    PhotoPath = "~/images/trainers/9e28f2a8-2e7e-4417-bfaf-02443b2ff625.png"
                },
                new()
                {
                    FullName = "Sara Mohamed",
                    JobTitle = "Yoga & Mobility Coach",
                    PhotoPath = "~/images/trainers/1cd9173a-98f6-4552-8425-9e6347d5ba12.png"
                },
                new()
                {
                    FullName = "Omar Khaled",
                    JobTitle = "Boxing Coach"
                },
                new()
                {
                    FullName = "Nour Adel",
                    JobTitle = "Group Fitness Instructor",
                    PhotoPath = "~/images/trainers/d5a0b311-933b-4309-9d1e-993622f6e6e2.png"
                }
            };
            context.Trainers.AddRange(trainers);
            await context.SaveChangesAsync();

            context.TrainerSpecialties.AddRange(
                new TrainerSpecialty { TrainerId = trainers[0].Id, SpecialtyId = specialties["Powerlifting"].Id },
                new TrainerSpecialty { TrainerId = trainers[0].Id, SpecialtyId = specialties["Nutrition"].Id },
                new TrainerSpecialty { TrainerId = trainers[1].Id, SpecialtyId = specialties["Yoga"].Id },
                new TrainerSpecialty { TrainerId = trainers[1].Id, SpecialtyId = specialties["Cardio"].Id },
                new TrainerSpecialty { TrainerId = trainers[2].Id, SpecialtyId = specialties["Boxing"].Id },
                new TrainerSpecialty { TrainerId = trainers[2].Id, SpecialtyId = specialties["Cardio"].Id },
                new TrainerSpecialty { TrainerId = trainers[3].Id, SpecialtyId = specialties["Yoga"].Id },
                new TrainerSpecialty { TrainerId = trainers[3].Id, SpecialtyId = specialties["Nutrition"].Id }
            );
            await context.SaveChangesAsync();

            // --- Members ---
            var members = new List<Member>
            {
                new()
                {
                    FullName = "Mohamed Ali", Email = "mohamed.ali@example.com", Phone = "01012345601",
                    DateOfBirth = new DateTime(1992, 4, 12), TrainerId = trainers[0].Id
                },
                new()
                {
                    FullName = "Mariam Adel", Email = "mariam.adel@example.com", Phone = "01012345602",
                    DateOfBirth = new DateTime(1995, 9, 3), TrainerId = trainers[1].Id,
                    PhotoPath = "~/images/members/8751067a-d23b-4b70-8106-41133442c8bf.png"
                },
                new()
                {
                    FullName = "Karim Nabil", Email = "karim.nabil@example.com", Phone = "01012345603",
                    DateOfBirth = new DateTime(1990, 1, 20), TrainerId = trainers[2].Id,
                    PhotoPath = "~/images/members/d1492f72-61f2-48e6-b5ef-7eb8a6dda174.png"
                },
                new()
                {
                    FullName = "Salma Hany", Email = "salma.hany@example.com", Phone = "01012345604",
                    DateOfBirth = new DateTime(1998, 6, 15), TrainerId = trainers[1].Id
                },
                new()
                {
                    FullName = "Youssef Tarek", Email = "youssef.tarek@example.com", Phone = "01012345605",
                    DateOfBirth = new DateTime(1996, 11, 8), TrainerId = trainers[0].Id,
                    PhotoPath = "~/images/members/fb14eed856c1474ba0fb2fe459bd2c31.jpg"
                },
                new()
                {
                    FullName = "Dina Sherif", Email = "dina.sherif@example.com", Phone = "01012345606",
                    DateOfBirth = new DateTime(1994, 2, 27), TrainerId = trainers[3].Id
                },
                new()
                {
                    FullName = "Mostafa Gamal", Email = "mostafa.gamal@example.com", Phone = "01012345607",
                    DateOfBirth = new DateTime(1989, 7, 30), TrainerId = trainers[2].Id
                },
                new()
                {
                    FullName = "Farida Samir", Email = "farida.samir@example.com", Phone = "01012345608",
                    DateOfBirth = new DateTime(2000, 3, 19), TrainerId = trainers[3].Id
                },
                new()
                {
                    FullName = "Tamer Wael", Email = "tamer.wael@example.com", Phone = "01012345609",
                    DateOfBirth = new DateTime(1993, 12, 5), TrainerId = trainers[0].Id
                },
                new()
                {
                    FullName = "Rana Ashraf", Email = "rana.ashraf@example.com", Phone = "01012345610",
                    DateOfBirth = new DateTime(1997, 8, 22), TrainerId = trainers[1].Id
                },
                new()
                {
                    FullName = "Hazem Fathy", Email = "hazem.fathy@example.com", Phone = "01012345611",
                    DateOfBirth = new DateTime(1991, 5, 14), TrainerId = trainers[2].Id
                },
                new()
                {
                    FullName = "Nada Ezzat", Email = "nada.ezzat@example.com", Phone = "01012345612",
                    DateOfBirth = new DateTime(1999, 10, 1), TrainerId = trainers[3].Id
                }
            };
            context.Members.AddRange(members);
            await context.SaveChangesAsync();

            // --- Subscriptions (relative to today so the demo always looks alive) ---
            Subscription MakeSubscription(Member member, string planName, int startedDaysAgo, string status = "Active")
            {
                var plan = plans[planName];
                var start = today.AddDays(-startedDaysAgo);
                return new Subscription
                {
                    MemberId = member.Id,
                    PlanId = plan.Id,
                    StartDate = start,
                    EndDate = start.AddDays(plan.DurationInDays),
                    Status = status
                };
            }

            var subscriptions = new List<Subscription>
            {
                MakeSubscription(members[0], "Standard", 220, "Expired"),   // history
                MakeSubscription(members[0], "Annual", 30),                  // active
                MakeSubscription(members[1], "Standard", 100, "Expired"),    // history
                MakeSubscription(members[1], "Premium", 60),                 // active
                MakeSubscription(members[2], "Premium", 87),                 // expiring in 3 days
                MakeSubscription(members[3], "Standard", 27),                // expiring in 3 days
                MakeSubscription(members[4], "Standard", 10),                // active
                MakeSubscription(members[5], "Standard", 25),                // expiring in 5 days
                MakeSubscription(members[6], "Premium", 20),                 // active
                MakeSubscription(members[7], "Annual", 100),                 // active
                MakeSubscription(members[8], "Standard", 45, "Expired"),     // expired
                MakeSubscription(members[9], "Premium", 120, "Expired"),     // expired
                MakeSubscription(members[10], "Day Pass", 0),                // active (ends tomorrow)
                MakeSubscription(members[11], "Standard", 5)                 // active
            };
            context.Subscriptions.AddRange(subscriptions);
            await context.SaveChangesAsync();

            // --- Gym classes (past, today, and upcoming) ---
            var gymClasses = new List<GymClass>
            {
                new()
                {
                    Name = "Morning Powerlifting", TrainerId = trainers[0].Id,
                    CategoryId = categories["Powerlifting"].Id,
                    StartTime = today.AddHours(7), EndTime = today.AddHours(8), Capacity = 12
                },
                new()
                {
                    Name = "Sunrise Yoga Flow", TrainerId = trainers[1].Id,
                    CategoryId = categories["Yoga"].Id,
                    StartTime = today.AddHours(8).AddMinutes(30), EndTime = today.AddHours(9).AddMinutes(30),
                    Capacity = 15
                },
                new()
                {
                    Name = "HIIT Blast", TrainerId = trainers[3].Id,
                    CategoryId = categories["HIIT"].Id,
                    StartTime = today.AddHours(18), EndTime = today.AddHours(19), Capacity = 16
                },
                new()
                {
                    Name = "Boxing Fundamentals", TrainerId = trainers[2].Id,
                    CategoryId = categories["Boxing"].Id,
                    StartTime = today.AddHours(19).AddMinutes(30), EndTime = today.AddHours(20).AddMinutes(30),
                    Capacity = 14
                },
                new()
                {
                    Name = "Evening Spin", TrainerId = trainers[1].Id,
                    CategoryId = categories["Cycling"].Id,
                    StartTime = today.AddDays(1).AddHours(18), EndTime = today.AddDays(1).AddHours(19),
                    Capacity = 18
                },
                new()
                {
                    Name = "Core & Cardio", TrainerId = trainers[3].Id,
                    CategoryId = categories["Cardio"].Id,
                    StartTime = today.AddDays(1).AddHours(7), EndTime = today.AddDays(1).AddHours(8),
                    Capacity = 20
                },
                new()
                {
                    Name = "Strength Foundations", TrainerId = trainers[0].Id,
                    CategoryId = categories["Powerlifting"].Id,
                    StartTime = today.AddDays(-2).AddHours(17), EndTime = today.AddDays(-2).AddHours(18),
                    Capacity = 12
                },
                new()
                {
                    Name = "Weekend Boxing", TrainerId = trainers[2].Id,
                    CategoryId = categories["Boxing"].Id,
                    StartTime = today.AddDays(-4).AddHours(10), EndTime = today.AddDays(-4).AddHours(11),
                    Capacity = 14
                },
                new()
                {
                    Name = "Power Yoga", TrainerId = trainers[1].Id,
                    CategoryId = categories["Yoga"].Id,
                    StartTime = today.AddDays(-1).AddHours(9), EndTime = today.AddDays(-1).AddHours(10),
                    Capacity = 15
                }
            };
            context.GymClasses.AddRange(gymClasses);
            await context.SaveChangesAsync();

            var enrollmentsByClass = new[]
            {
                new[] { 0, 4, 6 },
                new[] { 1, 3, 5, 7 },
                new[] { 2, 5, 7, 11 },
                new[] { 0, 6, 10 },
                new[] { 1, 4, 7 },
                new[] { 3, 5, 8 },
                new[] { 0, 2, 4, 6 },
                new[] { 6, 10 },
                new[] { 1, 3, 7 }
            };

            for (var i = 0; i < gymClasses.Count; i++)
            {
                foreach (var memberIndex in enrollmentsByClass[i])
                {
                    context.ClassEnrollments.Add(new ClassEnrollment
                    {
                        ClassId = gymClasses[i].Id,
                        MemberId = members[memberIndex].Id,
                        EnrolledAt = gymClasses[i].StartTime.AddDays(-2)
                    });
                }
            }
            await context.SaveChangesAsync();

            // --- Attendance: today + last 12 days ---
            var attendance = new List<AttendanceRecord>
            {
                new() { MemberId = members[0].Id, CheckInTime = today.AddHours(6).AddMinutes(30), CheckOutTime = today.AddHours(7).AddMinutes(45) },
                new() { MemberId = members[4].Id, CheckInTime = today.AddHours(7).AddMinutes(15), CheckOutTime = today.AddHours(8).AddMinutes(40) },
                new() { MemberId = members[1].Id, CheckInTime = today.AddHours(8).AddMinutes(45), CheckOutTime = today.AddHours(10) },
                new() { MemberId = members[2].Id, CheckInTime = today.AddHours(9).AddMinutes(10) },
                new() { MemberId = members[3].Id, CheckInTime = today.AddHours(10).AddMinutes(5) },
                new() { MemberId = members[5].Id, CheckInTime = today.AddHours(11) }
            };

            var activeMemberIndexes = new[] { 0, 1, 2, 3, 4, 5, 6, 7, 10, 11 };
            var usedSlots = new HashSet<(int MemberIndex, int DayOffset)>();

            for (var dayOffset = 1; dayOffset <= 12; dayOffset++)
            {
                var day = today.AddDays(-dayOffset);
                var visits = 3 + (dayOffset % 3);

                for (var i = 0; i < visits; i++)
                {
                    var memberIndex = activeMemberIndexes[(dayOffset * 3 + i * 4) % activeMemberIndexes.Length];
                    if (!usedSlots.Add((memberIndex, dayOffset)))
                    {
                        continue;
                    }

                    var checkIn = day
                        .AddHours(7 + ((dayOffset + i * 3) % 12))
                        .AddMinutes((i * 17 + dayOffset * 5) % 60);
                    var durationMinutes = 45 + ((dayOffset * 7 + i * 13) % 60);

                    attendance.Add(new AttendanceRecord
                    {
                        MemberId = members[memberIndex].Id,
                        CheckInTime = checkIn,
                        CheckOutTime = checkIn.AddMinutes(durationMinutes)
                    });
                }
            }

            context.AttendanceRecords.AddRange(attendance);
            await context.SaveChangesAsync();

            logger?.LogInformation(
                "Seeded demo data: {Trainers} trainers, {Members} members, {Classes} classes, {Attendance} attendance records.",
                trainers.Count, members.Count, gymClasses.Count, attendance.Count);
        }
    }
}
