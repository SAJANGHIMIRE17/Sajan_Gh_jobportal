using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Sajan_Gh_jobportal.Models.Entities;

namespace Sajan_Gh_jobportal.Data
{
    public class AppDbContext : IdentityDbContext<ApplicationUser>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Location> Locations => Set<Location>();
        public DbSet<Company> Companies => Set<Company>();
        public DbSet<SeekerProfile> SeekerProfiles => Set<SeekerProfile>();
        public DbSet<Skill> Skills => Set<Skill>();
        public DbSet<SeekerSkill> SeekerSkills => Set<SeekerSkill>();
        public DbSet<Job> Jobs => Set<Job>();
        public DbSet<JobSkill> JobSkills => Set<JobSkill>();
        public DbSet<JobApplication> JobApplications => Set<JobApplication>();
        public DbSet<MembershipPlan> MembershipPlans => Set<MembershipPlan>();
        public DbSet<Membership> Memberships => Set<Membership>();
        public DbSet<Payment> Payments => Set<Payment>();

        protected override void OnModelCreating(ModelBuilder b)
        {
            base.OnModelCreating(b);

            // Money columns
            b.Entity<Job>().Property(j => j.SalaryMin).HasPrecision(12, 2);
            b.Entity<Job>().Property(j => j.SalaryMax).HasPrecision(12, 2);
            b.Entity<SeekerProfile>().Property(s => s.ExpectedSalary).HasPrecision(12, 2);
            b.Entity<MembershipPlan>().Property(p => p.PriceNpr).HasPrecision(12, 2);
            b.Entity<Payment>().Property(p => p.AmountNpr).HasPrecision(12, 2);

            // Limits and indexes
            b.Entity<Job>().Property(j => j.Title).HasMaxLength(200);
            b.Entity<Job>().HasIndex(j => j.Status);
            b.Entity<Job>().HasIndex(j => j.PostedAt);
            b.Entity<Skill>().HasIndex(s => s.Name).IsUnique();
            b.Entity<SeekerProfile>().HasIndex(s => s.UserId).IsUnique();
            b.Entity<Payment>().HasIndex(p => p.Pidx).IsUnique();

            // One application per seeker per job
            b.Entity<JobApplication>()
                .HasIndex(a => new { a.JobId, a.SeekerUserId })
                .IsUnique();

            // Relationships
            b.Entity<Company>().HasOne(c => c.Owner).WithMany()
                .HasForeignKey(c => c.OwnerUserId).OnDelete(DeleteBehavior.Restrict);
            b.Entity<Company>().HasOne(c => c.Location).WithMany()
                .HasForeignKey(c => c.LocationId).OnDelete(DeleteBehavior.Restrict);

            b.Entity<Job>().HasOne(j => j.Company).WithMany()
                .HasForeignKey(j => j.CompanyId).OnDelete(DeleteBehavior.Cascade);
            b.Entity<Job>().HasOne(j => j.Location).WithMany()
                .HasForeignKey(j => j.LocationId).OnDelete(DeleteBehavior.Restrict);

            b.Entity<JobApplication>().HasOne(a => a.Job).WithMany()
                .HasForeignKey(a => a.JobId).OnDelete(DeleteBehavior.Cascade);
            b.Entity<JobApplication>().HasOne(a => a.Seeker).WithMany()
                .HasForeignKey(a => a.SeekerUserId).OnDelete(DeleteBehavior.Restrict);

            b.Entity<SeekerProfile>().HasOne(s => s.User).WithMany()
                .HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
            b.Entity<SeekerProfile>().HasOne(s => s.PreferredLocation).WithMany()
                .HasForeignKey(s => s.PreferredLocationId).OnDelete(DeleteBehavior.SetNull);

            b.Entity<Membership>().HasOne(m => m.Company).WithMany()
                .HasForeignKey(m => m.CompanyId).OnDelete(DeleteBehavior.Cascade);
            b.Entity<Membership>().HasOne(m => m.Plan).WithMany()
                .HasForeignKey(m => m.MembershipPlanId).OnDelete(DeleteBehavior.Restrict);
            b.Entity<Membership>().HasOne(m => m.Payment).WithMany()
                .HasForeignKey(m => m.PaymentId).OnDelete(DeleteBehavior.SetNull);

            b.Entity<Payment>().HasOne(p => p.Company).WithMany()
                .HasForeignKey(p => p.CompanyId).OnDelete(DeleteBehavior.Cascade);
            b.Entity<Payment>().HasOne(p => p.Plan).WithMany()
                .HasForeignKey(p => p.MembershipPlanId).OnDelete(DeleteBehavior.Restrict);

            SeedStartingData(b);
        }

        private static void SeedStartingData(ModelBuilder b)
        {
            var seedDate = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            // Roles (fixed ConcurrencyStamp so the model stays the same on every build)
            b.Entity<IdentityRole>().HasData(
                new IdentityRole { Id = "role-admin", Name = "Admin", NormalizedName = "ADMIN", ConcurrencyStamp = "stamp-role-admin" },
                new IdentityRole { Id = "role-provider", Name = "JobProvider", NormalizedName = "JOBPROVIDER", ConcurrencyStamp = "stamp-role-provider" },
                new IdentityRole { Id = "role-seeker", Name = "JobSeeker", NormalizedName = "JOBSEEKER", ConcurrencyStamp = "stamp-role-seeker" });

            // Membership plans
            b.Entity<MembershipPlan>().HasData(
                new MembershipPlan { Id = 1, Name = "Free", PriceNpr = 0, DurationDays = 0, MaxActiveJobs = 5, IncludesFeatured = false, CreatedAt = seedDate },
                new MembershipPlan { Id = 2, Name = "Basic", PriceNpr = 1500, DurationDays = 30, MaxActiveJobs = 15, IncludesFeatured = false, CreatedAt = seedDate },
                new MembershipPlan { Id = 3, Name = "Premium", PriceNpr = 4000, DurationDays = 30, MaxActiveJobs = null, IncludesFeatured = true, CreatedAt = seedDate });

            // Locations (city, latitude, longitude, aliases)
            b.Entity<Location>().HasData(
                new Location { Id = 1, City = "Kathmandu", Latitude = 27.7172, Longitude = 85.3240, Aliases = "ktm,kathmandu valley", CreatedAt = seedDate },
                new Location { Id = 2, City = "Lalitpur", Latitude = 27.6588, Longitude = 85.3247, Aliases = "patan", CreatedAt = seedDate },
                new Location { Id = 3, City = "Bhaktapur", Latitude = 27.6710, Longitude = 85.4298, Aliases = "", CreatedAt = seedDate },
                new Location { Id = 4, City = "Kirtipur", Latitude = 27.6786, Longitude = 85.2778, Aliases = "", CreatedAt = seedDate },
                new Location { Id = 5, City = "Budhanilkantha", Latitude = 27.7775, Longitude = 85.3620, Aliases = "", CreatedAt = seedDate },
                new Location { Id = 6, City = "Dhulikhel", Latitude = 27.6190, Longitude = 85.5389, Aliases = "", CreatedAt = seedDate },
                new Location { Id = 7, City = "Pokhara", Latitude = 28.2096, Longitude = 83.9856, Aliases = "", CreatedAt = seedDate },
                new Location { Id = 8, City = "Biratnagar", Latitude = 26.4525, Longitude = 87.2718, Aliases = "", CreatedAt = seedDate },
                new Location { Id = 9, City = "Butwal", Latitude = 27.7006, Longitude = 83.4483, Aliases = "", CreatedAt = seedDate },
                new Location { Id = 10, City = "Bharatpur", Latitude = 27.6833, Longitude = 84.4333, Aliases = "chitwan", CreatedAt = seedDate },
                new Location { Id = 11, City = "Birgunj", Latitude = 27.0104, Longitude = 84.8821, Aliases = "", CreatedAt = seedDate },
                new Location { Id = 12, City = "Hetauda", Latitude = 27.4286, Longitude = 85.0322, Aliases = "", CreatedAt = seedDate },
                new Location { Id = 13, City = "Dharan", Latitude = 26.8065, Longitude = 87.2846, Aliases = "", CreatedAt = seedDate },
                new Location { Id = 14, City = "Janakpur", Latitude = 26.7288, Longitude = 85.9266, Aliases = "", CreatedAt = seedDate },
                new Location { Id = 15, City = "Nepalgunj", Latitude = 28.0500, Longitude = 81.6167, Aliases = "", CreatedAt = seedDate },
                new Location { Id = 16, City = "Itahari", Latitude = 26.6646, Longitude = 87.2718, Aliases = "", CreatedAt = seedDate });
        }
    }
}