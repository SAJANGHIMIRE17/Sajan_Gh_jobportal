using Microsoft.EntityFrameworkCore;
using Sajan_Gh_jobportal.Data;
using Sajan_Gh_jobportal.Models.Enums;
using Sajan_Gh_jobportal.Models.ViewModels;
using Sajan_Gh_jobportal.Services.Interfaces;

namespace Sajan_Gh_jobportal.Services.Implementations
{
    public class JobService : IJobService
    {
        private readonly AppDbContext _db;

        public JobService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<PagedResult<JobCardViewModel>> GetPagedJobsAsync(JobFilter filter, int page, int pageSize)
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

            if (!string.IsNullOrWhiteSpace(filter.City))
            {
                // Works for every city. Short names such as "ktm" come from the Aliases column.
                // Nearby cities are added in Sprint 5.
                var c = filter.City.Trim().ToLower();
                var locationIds = await _db.Locations
                    .Where(l => l.City.ToLower() == c
                             || ("," + l.Aliases.ToLower() + ",").Contains("," + c + ",")
                             || l.City.ToLower().Contains(c))
                    .Select(l => l.Id)
                    .ToListAsync();
                query = query.Where(j => locationIds.Contains(j.LocationId));
            }

            if (filter.JobTypes.Count > 0)
                query = query.Where(j => filter.JobTypes.Contains(j.JobType));

            if (filter.MinSalary.HasValue)
                query = query.Where(j => j.SalaryMax >= filter.MinSalary.Value);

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
    }
}
