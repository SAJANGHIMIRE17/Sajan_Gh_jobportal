using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sajan_Gh_jobportal.Data;
using Sajan_Gh_jobportal.Models.Entities;
using Sajan_Gh_jobportal.Models.ViewModels;

namespace Sajan_Gh_jobportal.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _users;
        private readonly SignInManager<ApplicationUser> _signIn;
        private readonly AppDbContext _db;

        public AccountController(UserManager<ApplicationUser> users,
                                 SignInManager<ApplicationUser> signIn,
                                 AppDbContext db)
        {
            _users = users;
            _signIn = signIn;
            _db = db;
        }

        [HttpGet]
        public async Task<IActionResult> Register()
        {
            var vm = new RegisterViewModel();
            await FillCities(vm);
            return View(vm);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel vm)
        {
            if (vm.Role != "JobSeeker" && vm.Role != "JobProvider")
                ModelState.AddModelError(nameof(vm.Role), "Please choose a valid account type.");

            if (vm.Role == "JobProvider")
            {
                if (string.IsNullOrWhiteSpace(vm.CompanyName))
                    ModelState.AddModelError(nameof(vm.CompanyName), "Company name is required for job providers.");
                if (vm.LocationId == null)
                    ModelState.AddModelError(nameof(vm.LocationId), "Please choose the company city.");
            }

            if (!ModelState.IsValid)
            {
                await FillCities(vm);
                return View(vm);
            }

            var user = new ApplicationUser
            {
                UserName = vm.Email.Trim(),
                Email = vm.Email.Trim(),
                FullName = vm.FullName.Trim(),
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            var result = await _users.CreateAsync(user, vm.Password);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError("", error.Description);
                await FillCities(vm);
                return View(vm);
            }

            await _users.AddToRoleAsync(user, vm.Role);

            if (vm.Role == "JobProvider")
            {
                _db.Companies.Add(new Company
                {
                    Name = vm.CompanyName!.Trim(),
                    Address = "",
                    Description = "",
                    Industry = "",
                    Website = "",
                    IsVerified = false,
                    LocationId = vm.LocationId!.Value,
                    OwnerUserId = user.Id
                });
            }
            else
            {
                _db.SeekerProfiles.Add(new SeekerProfile
                {
                    UserId = user.Id,
                    DesiredTitle = "",
                    Education = "",
                    Summary = "",
                    ExpectedSalary = 0,
                    ExperienceYears = 0
                });
            }
            await _db.SaveChangesAsync();

            await _signIn.SignInAsync(user, isPersistent: false);
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel vm)
        {
            if (!ModelState.IsValid) return View(vm);

            var user = await _users.FindByEmailAsync(vm.Email.Trim());
            if (user != null && !user.IsActive)
            {
                ModelState.AddModelError("", "This account has been deactivated. Please contact the admin.");
                return View(vm);
            }

            var result = await _signIn.PasswordSignInAsync(
                vm.Email.Trim(), vm.Password, vm.RememberMe, lockoutOnFailure: true);

            if (result.Succeeded)
            {
                if (!string.IsNullOrEmpty(vm.ReturnUrl) && Url.IsLocalUrl(vm.ReturnUrl))
                    return Redirect(vm.ReturnUrl);
                return RedirectToAction("Index", "Home");
            }

            if (result.IsLockedOut)
                ModelState.AddModelError("", "Too many failed attempts. Please try again in a few minutes.");
            else
                ModelState.AddModelError("", "Invalid email or password.");

            return View(vm);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signIn.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult AccessDenied() => View();

        private async Task FillCities(RegisterViewModel vm)
        {
            vm.Cities = await _db.Locations
                .OrderBy(l => l.City)
                .Select(l => new SelectListItem { Value = l.Id.ToString(), Text = l.City })
                .ToListAsync();
        }
    }
}