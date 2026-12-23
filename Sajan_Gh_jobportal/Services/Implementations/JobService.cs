using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sajan_Gh_jobportal.Data;
using Sajan_Gh_jobportal.Models.Entities;
using Sajan_Gh_jobportal.Models.Enums;
using Sajan_Gh_jobportal.Models.ViewModels;
using Sajan_Gh_jobportal.Services.Helpers;
using Sajan_Gh_jobportal.Services.Interfaces;

namespace Sajan_Gh_jobportal.Services.Implementations
{
    public class JobService : IJobService
    {
        private readonly AppDbContext _db;
        private readonly IMembershipService _membership;
        private readonly double _radiusKm;

        public JobService(AppDbContext db, IMembershipService membership, IConfiguration config)
        {
            _db = db;
            _membership = membership;
            // How far "nearby" means, in kilometres. Used by the search in Sprint 5.
            var radius = config.GetValue<double?>("Search:NearbyRadiusKm") ?? 40;
            _radiusKm = radius > 0 ? radius : 40;
        }

        // ---------- Reading jobs (everyone) ----------

        // Open jobs that match the keyword, job type and salary filters
        private IQueryable<Job> FilteredOpenJobs(JobFilter filter)
        {
            var now = DateTime.UtcNow;
            var query = _db.Jobs.AsNoTracking()
                .Where(j => j.Status == JobStatus.Active && j.Deadline >= now);

            if (!string.IsNullOrWhiteSpace(filter.Keyword))
            {
                var k = filter.Keyword.Trim().ToLower();
                query = query.Where(j => j.Title.ToLower().Contains(k)
                                      || j.Description.ToLower().Contains(k)
                                      || j.Category.ToLower().Contains(k));
            }

            if (filter.JobTypes.Count > 0)
                query = query.Where(j => filter.JobTypes.Contains(j.JobType));

            if (filter.MinSalary.HasValue)
                query = query.Where(j => j.SalaryMax >= filter.MinSalary.Value);

            return query;
        }

        public async Task<PagedResult<JobCardViewModel>> GetPagedJobsAsync(JobFilter filter, int page, int pageSize)
        {
            var query = FilteredOpenJobs(filter);

            // No city typed: simple paging, featured jobs first, then the newest
            if (string.IsNullOrWhiteSpace(filter.City))
            {
                var total = await query.CountAsync();
                var items = await query
                    .OrderByDescending(j => j.IsFeatured)
                    .ThenByDescending(j => j.PostedAt)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(j => new JobCardViewModel
                    {
                        Id = j.Id,
                        Title = j.Title,
                        CompanyName = j.Company!.Name,
                        City = j.Location!.City,
                        JobType = j.JobType,
                        SalaryMin = j.SalaryMin,
                        SalaryMax = j.SalaryMax,
                        PostedAt = j.PostedAt,
                        IsFeatured = j.IsFeatured
                    })
                    .ToListAsync();

                return new PagedResult<JobCardViewModel>
                {
                    Items = items,
                    Page = page,
                    PageSize = pageSize,
                    TotalCount = total
                };
            }

            // STEP 1: find the city the user typed (its name, an alias such as "ktm", or the start of a name)
            var locations = await _db.Locations.AsNoTracking().ToListAsync();
            var origin = FindLocation(locations, filter.City);
            if (origin == null)
            {
                return new PagedResult<JobCardViewModel>
                {
                    Page = page,
                    PageSize = pageSize,
                    TotalCount = 0,
                    Note = $"We could not find a city called \"{filter.City.Trim()}\". Check the spelling or leave the city empty."
                };
            }

            // STEP 2: distance from that city to every city (Haversine formula), then keep the nearby ones
            var distance = locations.ToDictionary(
                l => l.Id,
                l => GeoHelper.DistanceKm(origin.Latitude, origin.Longitude, l.Latitude, l.Longitude));
            var nearbyIds = distance.Where(d => d.Value <= _radiusKm).Select(d => d.Key).ToList();

            // STEP 3: open jobs in the searched city and in the nearby cities
            var candidates = await query
                .Where(j => nearbyIds.Contains(j.LocationId))
                .Select(j => new
                {
                    j.Id,
                    j.Title,
                    j.Category,
                    j.Description,
                    j.LocationId,
                    j.JobType,
                    j.SalaryMin,
                    j.SalaryMax,
                    j.PostedAt,
                    j.IsFeatured,
                    CompanyName = j.Company!.Name,
                    City = j.Location!.City
                })
                .ToListAsync();

            // STEP 4: score every job. Score = 0.50 relevance + 0.35 proximity + 0.15 recency (+0.05 if featured)
            var now = DateTime.UtcNow;
            var keyword = filter.Keyword?.Trim().ToLower();
            var ranked = candidates
                .Select(c =>
                {
                    var km = distance[c.LocationId];
                    var relevance = Relevance(keyword, c.Title, c.Category, c.Description);
                    var proximity = Math.Max(0, 1 - km / _radiusKm);
                    var recency = Math.Max(0, 1 - (now - c.PostedAt).TotalDays / 30.0);
                    var score = 0.50 * relevance + 0.35 * proximity + 0.15 * recency + (c.IsFeatured ? 0.05 : 0);
                    return new { Job = c, Km = km, Score = score };
                })
                .OrderByDescending(x => x.Score)
                .ThenByDescending(x => x.Job.PostedAt)
                .ToList();

            // STEP 5: take the requested page
            var pageItems = ranked
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new JobCardViewModel
                {
                    Id = x.Job.Id,
                    Title = x.Job.Title,
                    CompanyName = x.Job.CompanyName,
                    City = x.Job.City,
                    JobType = x.Job.JobType,
                    SalaryMin = x.Job.SalaryMin,
                    SalaryMax = x.Job.SalaryMax,
                    PostedAt = x.Job.PostedAt,
                    IsFeatured = x.Job.IsFeatured,
                    DistanceKm = x.Job.LocationId == origin.Id ? null : x.Km
                })
                .ToList();

            return new PagedResult<JobCardViewModel>
            {
                Items = pageItems,
                Page = page,
                PageSize = pageSize,
                TotalCount = ranked.Count,
                Note = ranked.Count == 0
                    ? $"No jobs found in {origin.City} or in nearby cities within {_radiusKm:0} km."
                    : $"Showing jobs in {origin.City} and nearby cities within {_radiusKm:0} km, best matches first."
            };
        }

        // Matches the typed text to a city: exact name, then alias, then start of name, then part of name
        private static Location? FindLocation(List<Location> all, string text)
        {
            var t = text.Trim().ToLower();
            return all.FirstOrDefault(l => l.City.ToLower() == t)
                ?? all.FirstOrDefault(l => l.Aliases
                       .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                       .Any(a => a.ToLower() == t))
                ?? all.FirstOrDefault(l => l.City.ToLower().StartsWith(t))
                ?? all.FirstOrDefault(l => l.City.ToLower().Contains(t));
        }

        // How well the keyword matches: title 1.0, category 0.7, description 0.4, no keyword 1.0
        private static double Relevance(string? keyword, string title, string category, string description)
        {
            if (string.IsNullOrEmpty(keyword)) return 1.0;
            if (title.ToLower().Contains(keyword)) return 1.0;
            if (category.ToLower().Contains(keyword)) return 0.7;
            if (description.ToLower().Contains(keyword)) return 0.4;
            return 0.0;
        }

        public async Task<JobDetailsViewModel?> GetDetailsAsync(int id)
        {
            var now = DateTime.UtcNow;
            return await _db.Jobs.AsNoTracking()
                .Where(j => j.Id == id && j.Status != JobStatus.Deleted)
                .Select(j => new JobDetailsViewModel
                {
                    Id = j.Id,
                    Title = j.Title,
                    CompanyName = j.Company!.Name,
                    CompanyDescription = j.Company!.Description,
                    City = j.Location!.City,
                    JobType = j.JobType,
                    SalaryMin = j.SalaryMin,
                    SalaryMax = j.SalaryMax,
                    PostedAt = j.PostedAt,
                    IsFeatured = j.IsFeatured,
                    Description = j.Description,
                    Category = j.Category,
                    Deadline = j.Deadline,
                    Openings = j.Openings,
                    IsOpen = j.Status == JobStatus.Active && j.Deadline >= now,
                    Skills = j.Skills.Select(s => s.Skill!.Name).ToList()
                })
                .FirstOrDefaultAsync();
        }

        public async Task<List<JobCardViewModel>> GetLatestAsync(int count)
        {
            var result = await GetPagedJobsAsync(new JobFilter(), 1, count);
            return result.Items;
        }

        // ---------- Managing jobs (job providers) ----------

        public async Task GetFormOptionsAsync(JobFormViewModel form)
        {
            form.Cities = await _db.Locations.AsNoTracking()
                .OrderBy(l => l.City)
                .Select(l => new SelectListItem { Value = l.Id.ToString(), Text = l.City })
                .ToListAsync();

            form.AllSkills = await _db.Skills.AsNoTracking()
                .OrderBy(s => s.Name)
                .Select(s => new SelectListItem { Value = s.Id.ToString(), Text = s.Name })
                .ToListAsync();
        }

        public async Task<JobFormViewModel?> GetJobForEditAsync(int jobId, int companyId)
        {
            var job = await _db.Jobs.AsNoTracking()
                .Include(j => j.Skills)
                .FirstOrDefaultAsync(j => j.Id == jobId && j.CompanyId == companyId && j.Status != JobStatus.Deleted);
            if (job == null) return null;

            return new JobFormViewModel
            {
                Id = job.Id,
                Title = job.Title,
                Category = job.Category,
                Description = job.Description,
                LocationId = job.LocationId,
                JobType = job.JobType,
                SalaryMin = job.SalaryMin,
                SalaryMax = job.SalaryMax,
                Openings = job.Openings,
                Deadline = job.Deadline.Date,
                IsFeatured = job.IsFeatured,
                SelectedSkillIds = job.Skills.Select(s => s.SkillId).ToList()
            };
        }

        public async Task<List<ProviderJobRow>> GetCompanyJobsAsync(int companyId)
        {
            return await _db.Jobs.AsNoTracking()
                .Where(j => j.CompanyId == companyId && j.Status != JobStatus.Deleted)
                .OrderByDescending(j => j.PostedAt)
                .Select(j => new ProviderJobRow
                {
                    Id = j.Id,
                    Title = j.Title,
                    City = j.Location!.City,
                    Deadline = j.Deadline,
                    Status = j.Status,
                    IsFeatured = j.IsFeatured,
                    IsFreeListing = j.IsFreeListing,
                    ApplicationCount = _db.JobApplications.Count(a => a.JobId == j.Id)
                })
                .ToListAsync();
        }

        public async Task<ServiceResult> CreateJobAsync(int companyId, JobFormViewModel form)
        {
            // The membership rules decide if this company may post and whether the job is free
            var permission = await _membership.CanPostJobAsync(companyId);
            if (!permission.Allowed) return ServiceResult.Fail(permission.Message);

            if (!await _db.Locations.AnyAsync(l => l.Id == form.LocationId))
                return ServiceResult.Fail("Please choose a valid city.");

            var job = new Job
            {
                CompanyId = companyId,
                Title = form.Title.Trim(),
                Category = form.Category.Trim(),
                Description = form.Description.Trim(),
                LocationId = form.LocationId,
                JobType = form.JobType,
                SalaryMin = form.SalaryMin,
                SalaryMax = form.SalaryMax,
                Openings = form.Openings,
                PostedAt = DateTime.UtcNow,
                Deadline = EndOfDayUtc(form.Deadline),
                Status = JobStatus.Active,
                IsFeatured = form.IsFeatured && permission.CanFeature,
                IsFreeListing = permission.IsFree
            };

            await AttachSkillsAsync(job, form.SelectedSkillIds);

            _db.Jobs.Add(job);
            await _db.SaveChangesAsync();
            return ServiceResult.Ok(job.Id);
        }

        public async Task<ServiceResult> UpdateJobAsync(int companyId, JobFormViewModel form)
        {
            var job = await _db.Jobs.Include(j => j.Skills)
                .FirstOrDefaultAsync(j => j.Id == form.Id && j.CompanyId == companyId && j.Status != JobStatus.Deleted);
            if (job == null) return ServiceResult.Fail("Job not found.");

            if (!await _db.Locations.AnyAsync(l => l.Id == form.LocationId))
                return ServiceResult.Fail("Please choose a valid city.");

            var membership = await _membership.GetActiveMembershipAsync(companyId);
            var canFeature = membership?.Plan?.IncludesFeatured == true;

            job.Title = form.Title.Trim();
            job.Category = form.Category.Trim();
            job.Description = form.Description.Trim();
            job.LocationId = form.LocationId;
            job.JobType = form.JobType;
            job.SalaryMin = form.SalaryMin;
            job.SalaryMax = form.SalaryMax;
            job.Openings = form.Openings;
            job.Deadline = EndOfDayUtc(form.Deadline);
            job.IsFeatured = canFeature && form.IsFeatured;

            _db.JobSkills.RemoveRange(job.Skills);
            job.Skills.Clear();
            await AttachSkillsAsync(job, form.SelectedSkillIds);

            await _db.SaveChangesAsync();
            return ServiceResult.Ok(job.Id);
        }

        public async Task<ServiceResult> CloseJobAsync(int jobId, int companyId)
        {
            var job = await _db.Jobs.FirstOrDefaultAsync(j => j.Id == jobId && j.CompanyId == companyId
                                                             && j.Status != JobStatus.Deleted);
            if (job == null) return ServiceResult.Fail("Job not found.");

            job.Close();
            await _db.SaveChangesAsync();
            return ServiceResult.Ok();
        }

        // Soft delete: hidden from everyone, but still counted in the 5 free jobs
        public async Task<ServiceResult> DeleteJobAsync(int jobId, int companyId)
        {
            var job = await _db.Jobs.FirstOrDefaultAsync(j => j.Id == jobId && j.CompanyId == companyId
                                                             && j.Status != JobStatus.Deleted);
            if (job == null) return ServiceResult.Fail("Job not found.");

            job.Status = JobStatus.Deleted;
            await _db.SaveChangesAsync();
            return ServiceResult.Ok();
        }

        // ---------- Helpers ----------

        // Npgsql only accepts UTC dates, so the deadline becomes 23:59:59 UTC on the chosen day
        private static DateTime EndOfDayUtc(DateTime date)
        {
            return DateTime.SpecifyKind(date.Date.AddDays(1).AddSeconds(-1), DateTimeKind.Utc);
        }

        private async Task AttachSkillsAsync(Job job, List<int> skillIds)
        {
            var ids = skillIds.Distinct().ToList();
            if (ids.Count == 0) return;

            var validIds = await _db.Skills.Where(s => ids.Contains(s.Id)).Select(s => s.Id).ToListAsync();
            foreach (var id in validIds)
                job.Skills.Add(new JobSkill { SkillId = id });
        }
    }
}
