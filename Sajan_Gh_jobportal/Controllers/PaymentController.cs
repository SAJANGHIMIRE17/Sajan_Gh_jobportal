using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sajan_Gh_jobportal.Models.ViewModels;
using Sajan_Gh_jobportal.Services.Interfaces;

namespace Sajan_Gh_jobportal.Controllers
{
    [Authorize(Roles = "JobProvider")]
    public class PaymentController : Controller
    {
        private readonly ICompanyService _companies;
        private readonly IPaymentService _payments;

        public PaymentController(ICompanyService companies, IPaymentService payments)
        {
            _companies = companies;
            _payments = payments;
        }

        // Step 1: start the payment and send the provider to Khalti
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Pay(int planId)
        {
            var company = await _companies.GetByOwnerAsync(UserId());
            if (company == null) return Forbid();

            var returnUrl = Url.Action(nameof(Return), "Payment", null, Request.Scheme, Request.Host.Value)!;
            var websiteUrl = $"{Request.Scheme}://{Request.Host}";

            var result = await _payments.StartPaymentAsync(
                company.Id, planId, returnUrl, websiteUrl, company.Name, User.Identity?.Name ?? "");

            if (!result.Success)
            {
                TempData["Error"] = result.Error;
                return RedirectToAction("Plans", "Membership");
            }
            return Redirect(result.PaymentUrl!);
        }

        // Step 2: Khalti sends the provider back here. The service checks the payment with Khalti.
        [HttpGet]
        public async Task<IActionResult> Return(string? pidx)
        {
            var company = await _companies.GetByOwnerAsync(UserId());
            if (company == null) return Forbid();

            if (string.IsNullOrWhiteSpace(pidx))
                return RedirectToAction("Plans", "Membership");

            var r = await _payments.VerifyPaymentAsync(pidx, company.Id);
            return View("Result", new PaymentResultViewModel
            {
                Outcome = r.Outcome,
                Message = r.Message,
                PlanName = r.PlanName,
                EndsAt = r.MembershipEndsAt,
                Pidx = pidx
            });
        }

        private string UserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    }
}
