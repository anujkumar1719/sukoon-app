using dotnetapp.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace dotnetapp.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users => Set<User>();
        public DbSet<MassageType> MassageTypes => Set<MassageType>();
        public DbSet<MassageRate> MassageRates => Set<MassageRate>();
        public DbSet<MembershipPlan> MembershipPlans => Set<MembershipPlan>();
        public DbSet<UserMembership> UserMemberships => Set<UserMembership>();
        public DbSet<Booking> Bookings => Set<Booking>();
        public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();
        public DbSet<MembershipPlanMassageType> MembershipPlanMassageTypes => Set<MembershipPlanMassageType>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>(entity =>
            {
                entity.HasKey(u => u.UserId);
                entity.HasIndex(u => u.Email).IsUnique();
                entity.HasIndex(u => u.PhoneNumber).IsUnique();
            });

            modelBuilder.Entity<MassageType>(entity =>
            {
                entity.HasKey(m => m.MassageTypeId);
                entity.HasIndex(m => m.Name).IsUnique();
            });

            modelBuilder.Entity<MassageRate>(entity =>
            {
                entity.HasKey(r => r.MassageRateId);
                entity.HasIndex(r => new { r.MassageTypeId, r.DurationMinutes }).IsUnique();

                entity.HasOne(r => r.MassageType)
                      .WithMany(m => m.Rates)
                      .HasForeignKey(r => r.MassageTypeId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<MembershipPlan>(entity =>
            {
                entity.HasKey(p => p.MembershipPlanId);
                entity.HasIndex(p => p.Name).IsUnique();
            });

            modelBuilder.Entity<UserMembership>(entity =>
            {
                entity.HasKey(um => um.UserMembershipId);
                entity.HasIndex(um => new { um.UserId, um.IsActive, um.ExpiresAtUtc });

                entity.HasOne(um => um.User)
                      .WithMany()
                      .HasForeignKey(um => um.UserId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(um => um.MembershipPlan)
                      .WithMany()
                      .HasForeignKey(um => um.MembershipPlanId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<MembershipPlanMassageType>(entity =>
            {
                entity.HasKey(x => x.MembershipPlanMassageTypeId);
                entity.HasIndex(x => new { x.MembershipPlanId, x.MassageTypeId }).IsUnique();

                entity.HasOne(x => x.MembershipPlan)
                      .WithMany(p => p.AllowedMassageTypes)
                      .HasForeignKey(x => x.MembershipPlanId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(x => x.MassageType)
                      .WithMany()
                      .HasForeignKey(x => x.MassageTypeId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Booking>(entity =>
            {
                entity.HasKey(b => b.BookingId);
                entity.HasIndex(b => new { b.AppointmentStartUtc, b.Status });

                entity.HasOne(b => b.User)
                      .WithMany()
                      .HasForeignKey(b => b.UserId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(b => b.MassageType)
                      .WithMany()
                      .HasForeignKey(b => b.MassageTypeId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(b => b.MassageRate)
                      .WithMany()
                      .HasForeignKey(b => b.MassageRateId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(b => b.UserMembership)
                      .WithMany()
                      .HasForeignKey(b => b.UserMembershipId)
                      .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<PaymentTransaction>(entity =>
            {
                entity.HasKey(pt => pt.PaymentId);
                entity.HasIndex(pt => pt.OrderReference).IsUnique();
                entity.HasIndex(pt => new { pt.UserId, pt.Purpose, pt.Status });

                entity.HasOne(pt => pt.User)
                      .WithMany()
                      .HasForeignKey(pt => pt.UserId)
                      .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}