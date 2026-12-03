using dotnetapp.Models.DTOs;
using dotnetapp.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace dotnetapp.Data
{
    public static class DbSeeder
    {
        public static async Task SeedAsync(ApplicationDbContext context, IConfiguration config)
        {
            await context.Database.MigrateAsync();

            var adminEmail = (config["AdminSeed:Email"] ?? "admin@sukoon.com").Trim().ToLowerInvariant();
            var adminPhone = (config["AdminSeed:PhoneNumber"] ?? "9999999999").Trim();
            var adminPassword = config["AdminSeed:Password"] ?? "Admin@1234";

            var adminExists = await context.Users.AnyAsync(u => u.Role == UserRoles.Admin);
            if (!adminExists)
            {
                context.Users.Add(new User
                {
                    Email = adminEmail,
                    PhoneNumber = adminPhone,
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(adminPassword),
                    Role = UserRoles.Admin,
                    IsVerified = true,
                    CreatedAtUtc = DateTime.UtcNow
                });
                await context.SaveChangesAsync();
            }
            if (!await context.MassageTypes.AnyAsync())
            {
                var swedish = new MassageType
                {
                    Name = "Swedish Relaxation Massage",
                    Description = "Gentle long-stroke therapy designed to ease tension, improve circulation, and promote deep calm.",
                    IsActive = true,
                    Rates = new List<MassageRate>
                {
                    new() { DurationMinutes = 60, Price = 1800m, IsActive = true },
                    new() { DurationMinutes = 90, Price = 2500m, IsActive = true }
                }
            };

            var deepTissue = new MassageType
            {
                Name = "Deep Tissue Recovery",
                Description = "Targeted firm pressure focusing on deeper muscle layers and chronic stiffness relief.",
                IsActive = true,
                Rates = new List<MassageRate>
                {
                    new() { DurationMinutes = 60, Price = 2200m, IsActive = true },
                    new() { DurationMinutes = 90, Price = 3000m, IsActive = true }
                }
                };

                var footReflexology = new MassageType
                {
                    Name = "Foot & Reflexology Therapy",
                    Description = "Restorative pressure-point therapy for tired feet and lower legs.",
                    IsActive = true,
                    Rates = new List<MassageRate>
                {
                    new() { DurationMinutes = 30, Price = 950m, IsActive = true },
                    new() { DurationMinutes = 60, Price = 1600m, IsActive = true }
                }
                };

                context.MassageTypes.AddRange(swedish, deepTissue, footReflexology);
                await context.SaveChangesAsync();
            }
            if (!await context.MembershipPlans.AnyAsync())
{
    context.MembershipPlans.AddRange(
        new MembershipPlan
        {
            Name = "10 Slots x 10 Min Monthly",
            Description = "10 monthly slots of 10 minutes each (100 total free minutes).",
            MonthlyPrice = 1499m,
            ValidityDays = 30,
            TotalSlots = 10,
            SlotDurationMinutes = 10,
            TotalMinutes = 100,
            IsActive = true
        },
        new MembershipPlan
        {
            Name = "10 Slots x 30 Min Monthly",
            Description = "10 monthly slots of 30 minutes each (300 total free minutes).",
            MonthlyPrice = 3499m,
            ValidityDays = 30,
            TotalSlots = 10,
            SlotDurationMinutes = 30,
            TotalMinutes = 300,
            IsActive = true
        },
        new MembershipPlan
        {
            Name = "15 Slots x 10 Min Monthly",
            Description = "15 monthly slots of 10 minutes each (150 total free minutes).",
            MonthlyPrice = 2199m,
            ValidityDays = 30,
            TotalSlots = 15,
            SlotDurationMinutes = 10,
            TotalMinutes = 150,
            IsActive = true
        }
    );
    await context.SaveChangesAsync();
}
        }
    }
}