using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sajan_Gh_jobportal.Models.ViewModels;
using Sajan_Gh_jobportal.Services.Interfaces;

namespace Sajan_Gh_jobportal.Controllers
{
    [Authorize(Roles = "JobProvider")]
    public class MembershipController : Controller
    {
        private readonly ICompanyService _companies;
        private readonly IMembershipService _membership;
        private readonly IPaymentService _payments;

        public MembershipController(ICompanyService companies, IMembershipService membership, IPaymentService payments)
        {
            _companies = companies;
            _membership = membership;
            _payments = payments;
        }

        public async Task<IActionResult> Plans()
        {
            var company = await _companies.GetByOwnerAsync(UserId());
            if (company == null) return Forbid();

            var vm = new MembershipPageViewModel
            {
                Plans = await _membership.GetPlansAsync(),
                Status = await _membership.GetStatusAsync(company.Id)
            };
            return View(vm);
        }

        public async Task<IActionResult> History()
        {
            var company = await _companies.GetByOwnerAsync(UserId());
            if (company == null) return Forbid();

            return View(await _payments.GetHistoryAsync(company.Id));
        }

        private string UserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    }
}
