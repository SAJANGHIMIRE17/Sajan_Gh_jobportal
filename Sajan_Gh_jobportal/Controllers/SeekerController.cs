using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sajan_Gh_jobportal.Models.ViewModels;
using Sajan_Gh_jobportal.Services.Interfaces;

namespace Sajan_Gh_jobportal.Controllers
{
    [Authorize(Roles = "JobSeeker")]
    public class SeekerController : Controller
    {
        private readonly ISeekerProfileService _profiles;
        private readonly IRecommendationService _recommendations;

        public SeekerController(ISeekerProfileService profiles, IRecommendationService recommendations)
        {
            _profiles = profiles;
            _recommendations = recommendations;
        }

        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var vm = await _profiles.GetAsync(UserId());
            if (vm == null) return NotFound();
            return View(vm);
        }

        [HttpPost, ValidateAntiForgeryToken, RequestSizeLimit(6_000_000)]
        public async Task<IActionResult> Profile(SeekerProfileViewModel vm)
        {
            if (ModelState.IsValid)
            {
                var result = await _profiles.SaveAsync(UserId(), vm);
                if (result.Success)
                {
                    TempData["Message"] = "Your profile has been saved.";
                    return RedirectToAction(nameof(Profile));
                }
                ModelState.AddModelError("", result.Error ?? "The profile could not be saved.");
            }

            await _profiles.PrepareAsync(UserId(), vm);
            return View(vm);
        }

        public async Task<IActionResult> Recommended()
        {
            return View(await _recommendations.GetForSeekerAsync(UserId(), 10));
        }

        private string UserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    }
}
