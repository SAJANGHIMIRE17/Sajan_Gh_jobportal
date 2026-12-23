using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sajan_Gh_jobportal.Models.Enums;
using Sajan_Gh_jobportal.Models.ViewModels;
using Sajan_Gh_jobportal.Services.Interfaces;

namespace Sajan_Gh_jobportal.Controllers
{
    public class ApplicationsController : Controller
    {
        private readonly IApplicationService _apps;
        private readonly ICvStorage _cv;

        public ApplicationsController(IApplicationService apps, ICvStorage cv)
        {
            _apps = apps;
            _cv = cv;
        }

        // ---------- Job seeker ----------

        [Authorize(Roles = "JobSeeker")]
        [HttpGet]
        public async Task<IActionResult> Apply(int jobId)
        {
            var form = await _apps.GetApplyFormAsync(jobId, UserId());
            if (form == null) return NotFound();
            return View(form);
        }

        [Authorize(Roles = "JobSeeker")]
        [HttpPost, ValidateAntiForgeryToken, RequestSizeLimit(6_000_000)]
        public async Task<IActionResult> Apply(ApplyViewModel vm)
        {
            if (ModelState.IsValid)
            {
                var result = await _apps.ApplyAsync(vm.JobId, UserId(), vm.CoverNote, vm.CvFile);
                if (result.Success)
                {
                    TempData["Message"] = "Your application has been sent.";
                    return RedirectToAction(nameof(MyApplications));
                }
                ModelState.AddModelError("", result.Error ?? "Your application could not be sent.");
            }

            var form = await _apps.GetApplyFormAsync(vm.JobId, UserId());
            if (form == null) return NotFound();
            form.CoverNote = vm.CoverNote;
            return View(form);
        }

        [Authorize(Roles = "JobSeeker")]
        public async Task<IActionResult> MyApplications()
        {
            return View(await _apps.GetForSeekerAsync(UserId()));
        }

        // ---------- Job provider ----------

        [Authorize(Roles = "JobProvider")]
        public async Task<IActionResult> Dashboard(int? jobId)
        {
            return View(await _apps.GetForProviderAsync(UserId(), jobId));
        }

        [Authorize(Roles = "JobProvider")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, ApplicationStatus status, int? jobId)
        {
            var result = await _apps.UpdateStatusAsync(id, status, UserId());
            if (result.Success) TempData["Message"] = "Application status updated.";
            else TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Dashboard), new { jobId });
        }

        // ---------- CV download (applicant, owner of the job, or admin) ----------

        [Authorize]
        public async Task<IActionResult> Cv(int id)
        {
            var access = await _apps.GetCvAccessAsync(id, UserId(), User.IsInRole("Admin"));
            if (access == null) return NotFound();

            var stream = _cv.OpenRead(access.StoredName);
            if (stream == null) return NotFound();

            return File(stream, ContentTypeFor(access.StoredName), access.DownloadName);
        }

        private string UserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

        private static string ContentTypeFor(string fileName)
        {
            return Path.GetExtension(fileName).ToLowerInvariant() switch
            {
                ".pdf" => "application/pdf",
                ".doc" => "application/msword",
                ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                _ => "application/octet-stream"
            };
        }
    }
}
