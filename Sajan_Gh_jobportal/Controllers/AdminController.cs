using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sajan_Gh_jobportal.Services.Interfaces;

namespace Sajan_Gh_jobportal.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly IAdminService _admin;

        public AdminController(IAdminService admin)
        {
            _admin = admin;
        }

        public async Task<IActionResult> Index()
        {
            return View(await _admin.GetDashboardAsync());
        }

        public async Task<IActionResult> Users(string? q)
        {
            ViewBag.Query = q;
            return View(await _admin.GetUsersAsync(q));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> BlockUser(string id, bool active, string? q)
        {
            var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
            var result = await _admin.SetUserActiveAsync(id, active, adminId);
            if (result.Success) TempData["Message"] = active ? "The user has been unblocked." : "The user has been blocked.";
            else TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Users), new { q });
        }

        public async Task<IActionResult> Companies()
        {
            return View(await _admin.GetCompaniesAsync());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyCompany(int id, bool verified)
        {
            var result = await _admin.VerifyCompanyAsync(id, verified);
            if (result.Success) TempData["Message"] = verified ? "The company is now verified." : "Verification removed.";
            else TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Companies));
        }

        public async Task<IActionResult> Payments()
        {
            return View(await _admin.GetPaymentsAsync());
        }
    }
}
