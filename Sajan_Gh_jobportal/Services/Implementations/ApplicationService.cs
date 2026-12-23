using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sajan_Gh_jobportal.Data;
using Sajan_Gh_jobportal.Models.Entities;
using Sajan_Gh_jobportal.Models.Enums;
using Sajan_Gh_jobportal.Models.ViewModels;
using Sajan_Gh_jobportal.Services.Interfaces;

namespace Sajan_Gh_jobportal.Services.Implementations
{
    public class ApplicationService : IApplicationService
    {
        private readonly AppDbContext _db;
        private readonly ICvStorage _cv;

        public ApplicationService(AppDbContext db, ICvStorage cv)
        {
            _db = db;
            _cv = cv;
        }

        public async Task<ApplyViewModel?> GetApplyFormAsync(int jobId, string seekerUserId)
        {
            var job = await _db.Jobs.AsNoTracking()
                .Include(j => j.Company)
                .FirstOrDefaultAsync(j => j.Id == jobId && j.Status != JobStatus.Deleted);
            if (job == null) return null;

            return new ApplyViewModel
            {
                JobId = job.Id,
                JobTitle = job.Title,
                CompanyName = job.Company!.Name,
                IsOpen = job.IsOpen(DateTime.UtcNow),
                AlreadyApplied = await _db.JobApplications
                    .AnyAsync(a => a.JobId == jobId && a.SeekerUserId == seekerUserId),
                HasProfileCv = await _db.SeekerProfiles
                    .AnyAsync(p => p.UserId == seekerUserId && p.CvFileName != null && p.CvFileName != "")
            };
        }

        public async Task<ServiceResult> ApplyAsync(int jobId, string seekerUserId, string? coverNote, IFormFile? cv)
        {
            var job = await _db.Jobs.FirstOrDefaultAsync(j => j.Id == jobId && j.Status != JobStatus.Deleted);
            if (job == null || !job.IsOpen(DateTime.UtcNow))
                return ServiceResult.Fail("This job is closed or does not exist.");

            // One application per seeker per job
            if (await _db.JobApplications.AnyAsync(a => a.JobId == jobId && a.SeekerUserId == seekerUserId))
                return ServiceResult.Fail("You have already applied for this job.");

            // Use the uploaded CV, or the CV saved on the profile
            string? cvName;
            if (cv != null && cv.Length > 0)
            {
                var saved = await _cv.SaveAsync(cv);
                if (!saved.Ok) return ServiceResult.Fail(saved.Error ?? "The CV could not be saved.");
                cvName = saved.StoredName;
            }
            else
            {
                cvName = await _db.SeekerProfiles
                    .Where(p => p.UserId == seekerUserId)
                    .Select(p => p.CvFileName)
                    .FirstOrDefaultAsync();
            }
            if (string.IsNullOrEmpty(cvName))
                return ServiceResult.Fail("Please upload a CV, or add one to your profile first.");

            _db.JobApplications.Add(new JobApplication
            {
                JobId = jobId,
                SeekerUserId = seekerUserId,
                CoverNote = coverNote?.Trim() ?? "",
                CvFileName = cvName,
                Status = ApplicationStatus.Applied,
                AppliedAt = DateTime.UtcNow
            });

            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // The unique index (JobId + SeekerUserId) catches two clicks at the same moment
                return ServiceResult.Fail("You have already applied for this job.");
            }
            return ServiceResult.Ok();
        }

        public async Task<List<MyApplicationRow>> GetForSeekerAsync(string seekerUserId)
        {
            return await _db.JobApplications.AsNoTracking()
                .Where(a => a.SeekerUserId == seekerUserId)
                .OrderByDescending(a => a.AppliedAt)
                .Select(a => new MyApplicationRow
                {
                    ApplicationId = a.Id,
                    JobId = a.JobId,
                    JobTitle = a.Job!.Title,
                    CompanyName = a.Job!.Company!.Name,
                    City = a.Job!.Location!.City,
                    AppliedAt = a.AppliedAt,
                    Status = a.Status
                })
                .ToListAsync();
        }

        public async Task<ApplicationsDashboardViewModel> GetForProviderAsync(string ownerUserId, int? jobId)
        {
            var vm = new ApplicationsDashboardViewModel { SelectedJobId = jobId };

            var company = await _db.Companies.AsNoTracking().FirstOrDefaultAsync(c => c.OwnerUserId == ownerUserId);
            if (company == null) return vm;
            vm.CompanyName = company.Name;

            vm.Jobs = await _db.Jobs.AsNoTracking()
                .Where(j => j.CompanyId == company.Id && j.Status != JobStatus.Deleted)
                .OrderByDescending(j => j.PostedAt)
                .Select(j => new SelectListItem { Value = j.Id.ToString(), Text = j.Title, Selected = jobId != null && j.Id == jobId })
                .ToListAsync();

            var query = _db.JobApplications.AsNoTracking()
                .Where(a => a.Job!.CompanyId == company.Id && a.Job!.Status != JobStatus.Deleted);
            if (jobId.HasValue) query = query.Where(a => a.JobId == jobId.Value);

            vm.Rows = await query
                .OrderByDescending(a => a.AppliedAt)
                .Select(a => new ApplicationRow
                {
                    Id = a.Id,
                    JobId = a.JobId,
                    JobTitle = a.Job!.Title,
                    SeekerName = a.Seeker!.FullName,
                    SeekerEmail = a.Seeker!.Email ?? "",
                    AppliedAt = a.AppliedAt,
                    Status = a.Status,
                    CoverNote = a.CoverNote,
                    HasCv = a.CvFileName != null && a.CvFileName != ""
                })
                .ToListAsync();

            return vm;
        }

        public async Task<ServiceResult> UpdateStatusAsync(int applicationId, ApplicationStatus status, string ownerUserId)
        {
            if (!Enum.IsDefined(status)) return ServiceResult.Fail("Unknown status.");

            var app = await _db.JobApplications
                .Include(a => a.Job).ThenInclude(j => j!.Company)
                .FirstOrDefaultAsync(a => a.Id == applicationId);

            // A provider can only change applications for their own jobs
            if (app == null || app.Job?.Company?.OwnerUserId != ownerUserId)
                return ServiceResult.Fail("Application not found.");

            app.Status = status;
            await _db.SaveChangesAsync();
            return ServiceResult.Ok();
        }

        public async Task<CvAccess?> GetCvAccessAsync(int applicationId, string userId, bool isAdmin)
        {
            var app = await _db.JobApplications.AsNoTracking()
                .Include(a => a.Seeker)
                .Include(a => a.Job).ThenInclude(j => j!.Company)
                .FirstOrDefaultAsync(a => a.Id == applicationId);

            if (app == null || string.IsNullOrEmpty(app.CvFileName)) return null;

            var allowed = isAdmin
                          || app.SeekerUserId == userId
                          || app.Job?.Company?.OwnerUserId == userId;
            if (!allowed) return null;

            var ext = Path.GetExtension(app.CvFileName);
            var safeName = new string((app.Seeker?.FullName ?? "applicant")
                .Where(ch => char.IsLetterOrDigit(ch) || ch == ' ').ToArray()).Trim();
            if (safeName.Length == 0) safeName = "applicant";
            return new CvAccess(app.CvFileName, $"CV {safeName}{ext}");
        }
    }
}
