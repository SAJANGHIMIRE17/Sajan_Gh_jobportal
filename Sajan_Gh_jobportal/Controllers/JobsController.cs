using Microsoft.AspNetCore.Mvc;
using Sajan_Gh_jobportal.Models.ViewModels;
using Sajan_Gh_jobportal.Services.Interfaces;

namespace Sajan_Gh_jobportal.Controllers
{
    public class JobsController : Controller
    {
        private const int PageSize = 6;
        private readonly IJobService _jobService;

        public JobsController(IJobService jobService)
        {
            _jobService = jobService;
        }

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
    }
}
