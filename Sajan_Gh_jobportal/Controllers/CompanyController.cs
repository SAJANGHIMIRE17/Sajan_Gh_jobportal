using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sajan_Gh_jobportal.Models.ViewModels;
using Sajan_Gh_jobportal.Services.Interfaces;

namespace Sajan_Gh_jobportal.Controllers
{
    [Authorize(Roles = "JobProvider")]
    public class CompanyController : Controller
    {
        private readonly ICompanyService _companies;

        public CompanyController(ICompanyService companies)
        {
            _companies = companies;
        }

        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var vm = await _companies.GetProfileAsync(UserId());
            if (vm == null) return NotFound();
            return View(vm);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(CompanyProfileViewModel vm)
        {
            if (ModelState.IsValid)
            {
                var result = await _companies.UpdateProfileAsync(UserId(), vm);
                if (result.Success)
                {
                    TempData["Message"] = "Company profile saved.";
                    return RedirectToAction(nameof(Profile));
                }
                ModelState.AddModelError("", result.Error ?? "Could not save the profile.");
            }

            vm.Cities = await _companies.CityOptionsAsync();
            return View(vm);
        }

        private string UserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    }
}
