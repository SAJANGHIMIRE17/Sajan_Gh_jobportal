using Microsoft.EntityFrameworkCore;
using Sajan_Gh_jobportal.Data;
using Sajan_Gh_jobportal.Models.Enums;
using Sajan_Gh_jobportal.Models.ViewModels;
using Sajan_Gh_jobportal.Services.Helpers;
using Sajan_Gh_jobportal.Services.Interfaces;

namespace Sajan_Gh_jobportal.Services.Implementations
{
    // Content-based recommendations: score = 0.60 skills + 0.25 title + 0.15 location
    public class RecommendationService : IRecommendationService
    {
        private readonly AppDbContext _db;
        private readonly double _radiusKm;

        public RecommendationService(AppDbContext db, IConfiguration config)
        {
            _db = db;
            var radius = config.GetValue<double?>("Search:NearbyRadiusKm") ?? 40;
            _radiusKm = radius > 0 ? radius : 40;
        }

        public async Task<RecommendedPageViewModel> GetForSeekerAsync(string userId, int count)
        {
            var result = new RecommendedPageViewModel();

            var profile = await _db.SeekerProfiles.AsNoTracking()
                .Include(p => p.Skills)
                .Include(p => p.PreferredLocation)
                .FirstOrDefaultAsync(p => p.UserId == userId);
            if (profile == null) return result;

            var mySkillIds = profile.Skills.Select(s => s.SkillId).ToHashSet();
            var myWords = Words(profile.DesiredTitle);
            result.HasProfileInfo = mySkillIds.Count > 0 || myWords.Count > 0 || profile.PreferredLocation != null;

            var now = DateTime.UtcNow;
            var appliedJobIds = await _db.JobApplications
                .Where(a => a.SeekerUserId == userId)
                .Select(a => a.JobId)
                .ToListAsync();

            var jobs = await _db.Jobs.AsNoTracking()
                .Include(j => j.Company)
                .Include(j => j.Location)
                .Include(j => j.Skills).ThenInclude(s => s.Skill)
                .Where(j => j.Status == JobStatus.Active && j.Deadline >= now && !appliedJobIds.Contains(j.Id))
                .ToListAsync();

            var list = new List<RecommendedJobViewModel>();
            foreach (var job in jobs)
            {
                // 1. Skill match: share of the job's skills that the seeker has
                var matchedSkills = job.Skills
                    .Where(s => mySkillIds.Contains(s.SkillId))
                    .Select(s => s.Skill!.Name)
                    .ToList();
                double skill = job.Skills.Count == 0 ? 0 : (double)matchedSkills.Count / job.Skills.Count;

                // 2. Title similarity: shared words between desired title and job title
                double title = Jaccard(myWords, Words(job.Title));

                // 3. Location: preferred city scores 1, nearby cities less
                double location = 0;
                var preferred = profile.PreferredLocation;
                if (preferred != null)
                {
                    if (job.LocationId == preferred.Id)
                    {
                        location = 1;
                    }
                    else if (job.Location != null)
                    {
                        var km = GeoHelper.DistanceKm(preferred.Latitude, preferred.Longitude,
                                                      job.Location.Latitude, job.Location.Longitude);
                        location = Math.Max(0, 1 - km / _radiusKm);
                    }
                }

                var score = 0.60 * skill + 0.25 * title + 0.15 * location;
                if (score <= 0) continue;

                var reasons = new List<string>();
                if (matchedSkills.Count > 0) reasons.Add("Matches your skills: " + string.Join(", ", matchedSkills));
                if (title > 0) reasons.Add("Similar to your desired job title");
                if (location > 0) reasons.Add(location >= 1 ? "In your preferred city" : "Near your preferred city");

                list.Add(new RecommendedJobViewModel
                {
                    Id = job.Id,
                    Title = job.Title,
                    CompanyName = job.Company!.Name,
                    City = job.Location!.City,
                    JobType = job.JobType,
                    SalaryMin = job.SalaryMin,
                    SalaryMax = job.SalaryMax,
                    PostedAt = job.PostedAt,
                    IsFeatured = job.IsFeatured,
                    MatchPercent = (int)Math.Round(score * 100),
                    Reason = string.Join(". ", reasons)
                });
            }

            result.Items = list
                .OrderByDescending(x => x.MatchPercent)
                .ThenByDescending(x => x.PostedAt)
                .Take(count)
                .ToList();
            return result;
        }

        private static HashSet<string> Words(string? text)
        {
            return (text ?? "").ToLower()
                .Split(new[] { ' ', '-', '/', ',', '.', '(', ')' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(w => w.Length > 2)
                .ToHashSet();
        }

        // Jaccard similarity: shared words divided by all different words
        private static double Jaccard(HashSet<string> a, HashSet<string> b)
        {
            if (a.Count == 0 || b.Count == 0) return 0;
            var shared = a.Intersect(b).Count();
            var all = a.Count + b.Count - shared;
            return all == 0 ? 0 : (double)shared / all;
        }
    }
}
