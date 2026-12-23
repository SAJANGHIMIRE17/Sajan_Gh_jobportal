using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sajan_Gh_jobportal.Models.Entities;
using Sajan_Gh_jobportal.Models.ViewModels;
using Sajan_Gh_jobportal.Services.Interfaces;

namespace Sajan_Gh_jobportal.Controllers
{
    public class JobsController : Controller
    {
        private const int PageSize = 6;

        private readonly IJobService _jobService;
        private readonly ICompanyService _companies;
        private readonly IMembershipService _membership;

        public JobsController(IJobService jobService, ICompanyService companies, IMembershipService membership)
        {
            _jobService = jobService;
            _companies = companies;
            _membership = membership;
        }

        // ---------- Public pages ----------

        public async Task<IActionResult> Index(JobFilter filter, int page = 1)
        {
            if (page < 1) page = 1;
            var result = await _jobService.GetPagedJobsAsync(filter, page, PageSize);
            return View(new JobListViewModel { Filter = filter, Result = result });
        }

        public async Task<IActionResult> Details(int id)
        {
            var job = await _jobService.GetDetailsAsync(id);
            if (job == null) return NotFound();
            return View(job);
        }

        // ---------- Job provider pages ----------

        [Authorize(Roles = "JobProvider")]
        public async Task<IActionResult> MyJobs()
        {
            var company = await CurrentCompanyAsync();
            if (company == null) return Forbid();

            var vm = new MyJobsViewModel
            {
                CompanyName = company.Name,
                Status = await _membership.GetStatusAsync(company.Id),
                Jobs = await _jobService.GetCompanyJobsAsync(company.Id)
            };
            return View(vm);
        }

        [Authorize(Roles = "JobProvider")]
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var company = await CurrentCompanyAsync();
            if (company == null) return Forbid();

            var permission = await _membership.CanPostJobAsync(company.Id);
            if (!permission.Allowed)
            {
                TempData["Error"] = permission.Message;
                return RedirectToAction(nameof(MyJobs));
            }

            var form = new JobFormViewModel();
            await PrepareFormAsync(form, company.Id, isNew: true);
            return View("Form", form);
        }

        [Authorize(Roles = "JobProvider")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(JobFormViewModel form)
        {
            var company = await CurrentCompanyAsync();
            if (company == null) return Forbid();

            if (ModelState.IsValid)
            {
                var result = await _jobService.CreateJobAsync(company.Id, form);
                if (result.Success)
                {
                    TempData["Message"] = "Your job has been posted.";
                    return RedirectToAction(nameof(MyJobs));
                }
                ModelState.AddModelError("", result.Error ?? "The job could not be saved.");
            }

            await PrepareFormAsync(form, company.Id, isNew: true);
            return View("Form", form);
        }

        [Authorize(Roles = "JobProvider")]
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var company = await CurrentCompanyAsync();
            if (company == null) return Forbid();

            var form = await _jobService.GetJobForEditAsync(id, company.Id);
            if (form == null) return NotFound();

            await PrepareFormAsync(form, company.Id, isNew: false);
            return View("Form", form);
        }

        [Authorize(Roles = "JobProvider")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(JobFormViewModel form)
        {
            var company = await CurrentCompanyAsync();
            if (company == null) return Forbid();

            if (ModelState.IsValid)
            {
                var result = await _jobService.UpdateJobAsync(company.Id, form);
                if (result.Success)
                {
                    TempData["Message"] = "Your job has been updated.";
                    return RedirectToAction(nameof(MyJobs));
                }
                if (result.Error == "Job not found.") return NotFound();
                ModelState.AddModelError("", result.Error ?? "The job could not be saved.");
            }

            await PrepareFormAsync(form, company.Id, isNew: false);
            return View("Form", form);
        }

        [Authorize(Roles = "JobProvider")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Close(int id)
        {
            var company = await CurrentCompanyAsync();
            if (company == null) return Forbid();

            var result = await _jobService.CloseJobAsync(id, company.Id);
            if (result.Success) TempData["Message"] = "The job has been closed.";
            else TempData["Error"] = result.Error;
            return RedirectToAction(nameof(MyJobs));
        }

        [Authorize(Roles = "JobProvider")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var company = await CurrentCompanyAsync();
            if (company == null) return Forbid();

            var result = await _jobService.DeleteJobAsync(id, company.Id);
            if (result.Success) TempData["Message"] = "The job has been deleted.";
            else TempData["Error"] = result.Error;
            return RedirectToAction(nameof(MyJobs));
        }

        // ---------- Helpers ----------

        private async Task<Company?> CurrentCompanyAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return null;
            return await _companies.GetByOwnerAsync(userId);
        }

        private async Task PrepareFormAsync(JobFormViewModel form, int companyId, bool isNew)
        {
            await _jobService.GetFormOptionsAsync(form);
            var status = await _membership.GetStatusAsync(companyId);
            form.CanFeature = status.CanFeature;

            if (isNew)
            {
                form.QuotaText = status.FreeUsed < status.FreeLimit
                    ? $"This job will use one of your free listings ({status.FreeUsed} of {status.FreeLimit} used so far)."
                    : status.ActivePlanName != null
                        ? $"This job will be posted under your {status.ActivePlanName} membership."
                        : "You have used all your free listings.";
            }
        }
    }
}
