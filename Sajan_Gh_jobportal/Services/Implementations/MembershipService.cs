using Microsoft.EntityFrameworkCore;
using Sajan_Gh_jobportal.Data;
using Sajan_Gh_jobportal.Models.Entities;
using Sajan_Gh_jobportal.Models.Enums;
using Sajan_Gh_jobportal.Models.ViewModels;
using Sajan_Gh_jobportal.Services.Interfaces;

namespace Sajan_Gh_jobportal.Services.Implementations
{
    public class MembershipService : IMembershipService
    {
        public const int FreeJobLimit = 5;

        private readonly AppDbContext _db;

        public MembershipService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<List<MembershipPlan>> GetPlansAsync()
        {
            return await _db.MembershipPlans.AsNoTracking().OrderBy(p => p.PriceNpr).ToListAsync();
        }

        // The best membership that is active today, or null
        public async Task<Membership?> GetActiveMembershipAsync(int companyId)
        {
            var now = DateTime.UtcNow;
            var list = await _db.Memberships.AsNoTracking()
                .Include(m => m.Plan)
                .Where(m => m.CompanyId == companyId && !m.IsCancelled && m.StartsAt <= now && m.EndsAt >= now)
                .ToListAsync();

            return list
                .Where(m => m.IsActiveAt(now))
                .OrderByDescending(m => m.Plan!.PriceNpr)
                .FirstOrDefault();
        }

        public async Task<MembershipStatusViewModel> GetStatusAsync(int companyId)
        {
            var now = DateTime.UtcNow;
            var active = await GetActiveMembershipAsync(companyId);

            return new MembershipStatusViewModel
            {
                FreeLimit = FreeJobLimit,
                FreeUsed = await _db.Jobs.CountAsync(j => j.CompanyId == companyId && j.IsFreeListing),
                ActiveJobs = await _db.Jobs.CountAsync(j => j.CompanyId == companyId
                                                          && j.Status == JobStatus.Active && j.Deadline >= now),
                ActivePlanName = active?.Plan?.Name,
                EndsAt = active?.EndsAt,
                MaxActiveJobs = active?.Plan?.MaxActiveJobs,
                CanFeature = active?.Plan?.IncludesFeatured == true
            };
        }

        public async Task<PostPermission> CanPostJobAsync(int companyId)
        {
            var status = await GetStatusAsync(companyId);

            // Rule 1: the first 5 jobs are free. Deleted jobs still count.
            if (status.FreeUsed < FreeJobLimit)
            {
                return new PostPermission(true, true, status.CanFeature,
                    $"This job uses one of your free listings ({status.FreeUsed} of {FreeJobLimit} used).");
            }

            // Rule 2: from the 6th job a membership is needed
            if (status.ActivePlanName == null)
            {
                return new PostPermission(false, false, false,
                    $"You have used all {FreeJobLimit} free job listings. Choose a membership to post more jobs.");
            }

            // Rule 3: Basic has a limit on active jobs, Premium does not
            if (status.MaxActiveJobs.HasValue && status.ActiveJobs >= status.MaxActiveJobs.Value)
            {
                return new PostPermission(false, false, status.CanFeature,
                    $"Your {status.ActivePlanName} membership allows {status.MaxActiveJobs} active jobs. " +
                    "Close a job or upgrade to Premium.");
            }

            return new PostPermission(true, false, status.CanFeature,
                $"This job will be posted under your {status.ActivePlanName} membership.");
        }

        // Called after a payment is confirmed (Sprint 6). Safe to call twice for the same payment.
        public async Task ActivateAsync(Payment payment)
        {
            if (await _db.Memberships.AnyAsync(m => m.PaymentId == payment.Id)) return;

            var plan = await _db.MembershipPlans.FirstAsync(p => p.Id == payment.MembershipPlanId);
            var now = DateTime.UtcNow;
            var start = now;

            // Buying the same plan again while it is still active adds the days after the current end date
            var current = await _db.Memberships
                .Where(m => m.CompanyId == payment.CompanyId && m.MembershipPlanId == plan.Id
                            && !m.IsCancelled && m.EndsAt > now)
                .OrderByDescending(m => m.EndsAt)
                .FirstOrDefaultAsync();
            if (current != null) start = current.EndsAt;

            _db.Memberships.Add(new Membership
            {
                CompanyId = payment.CompanyId,
                MembershipPlanId = plan.Id,
                PaymentId = payment.Id,
                StartsAt = start,
                EndsAt = start.AddDays(plan.DurationDays)
            });
            await _db.SaveChangesAsync();
        }
    }
}
