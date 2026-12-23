using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Sajan_Gh_jobportal.Data;
using Sajan_Gh_jobportal.Models.Entities;
using Sajan_Gh_jobportal.Models.Enums;
using Sajan_Gh_jobportal.Models.ViewModels;
using Sajan_Gh_jobportal.Services.Interfaces;

namespace Sajan_Gh_jobportal.Services.Implementations
{
    public class AdminService : IAdminService
    {
        private readonly AppDbContext _db;
        private readonly UserManager<ApplicationUser> _users;

        public AdminService(AppDbContext db, UserManager<ApplicationUser> users)
        {
            _db = db;
            _users = users;
        }

        public async Task<AdminDashboardViewModel> GetDashboardAsync()
        {
            var now = DateTime.UtcNow;
            return new AdminDashboardViewModel
            {
                TotalUsers = await _db.Users.CountAsync(),
                Providers = await CountInRoleAsync("JobProvider"),
                Seekers = await CountInRoleAsync("JobSeeker"),
                ActiveJobs = await _db.Jobs.CountAsync(j => j.Status == JobStatus.Active && j.Deadline >= now),
                Applications = await _db.JobApplications.CountAsync(),
                CompletedPayments = await _db.Payments.CountAsync(p => p.Status == PaymentStatus.Completed),
                Revenue = await _db.Payments
                    .Where(p => p.Status == PaymentStatus.Completed)
                    .SumAsync(p => (decimal?)p.AmountNpr) ?? 0
            };
        }

        public async Task<List<AdminUserRow>> GetUsersAsync(string? search)
        {
            var query = _db.Users.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim().ToLower();
                query = query.Where(u => u.FullName.ToLower().Contains(s)
                                      || (u.Email != null && u.Email.ToLower().Contains(s)));
            }

            var users = await query.OrderByDescending(u => u.CreatedAt).Take(200).ToListAsync();
            var ids = users.Select(u => u.Id).ToList();

            var roles = await (from ur in _db.UserRoles
                               join r in _db.Roles on ur.RoleId equals r.Id
                               where ids.Contains(ur.UserId)
                               select new { ur.UserId, RoleName = r.Name })
                              .ToListAsync();
            var roleByUser = roles.GroupBy(x => x.UserId).ToDictionary(g => g.Key, g => g.First().RoleName ?? "");

            return users.Select(u => new AdminUserRow
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email ?? "",
                Role = roleByUser.TryGetValue(u.Id, out var role) ? role : "",
                CreatedAt = u.CreatedAt,
                IsActive = u.IsActive
            }).ToList();
        }

        public async Task<ServiceResult> SetUserActiveAsync(string targetUserId, bool active, string adminUserId)
        {
            if (targetUserId == adminUserId)
                return ServiceResult.Fail("You cannot change your own account.");

            var user = await _users.FindByIdAsync(targetUserId);
            if (user == null) return ServiceResult.Fail("User not found.");

            if (await _users.IsInRoleAsync(user, "Admin"))
                return ServiceResult.Fail("Admin accounts cannot be blocked.");

            user.IsActive = active;
            await _users.UpdateAsync(user);

            // A new security stamp signs the user out of any session that is still open
            await _users.UpdateSecurityStampAsync(user);
            return ServiceResult.Ok();
        }

        public async Task<List<AdminCompanyRow>> GetCompaniesAsync()
        {
            return await _db.Companies.AsNoTracking()
                .OrderBy(c => c.IsVerified)
                .ThenBy(c => c.Name)
                .Select(c => new AdminCompanyRow
                {
                    Id = c.Id,
                    Name = c.Name,
                    OwnerEmail = c.Owner!.Email ?? "",
                    City = c.Location!.City,
                    IsVerified = c.IsVerified,
                    JobCount = _db.Jobs.Count(j => j.CompanyId == c.Id && j.Status != JobStatus.Deleted)
                })
                .ToListAsync();
        }

        public async Task<ServiceResult> VerifyCompanyAsync(int companyId, bool verified)
        {
            var company = await _db.Companies.FirstOrDefaultAsync(c => c.Id == companyId);
            if (company == null) return ServiceResult.Fail("Company not found.");

            company.IsVerified = verified;
            await _db.SaveChangesAsync();
            return ServiceResult.Ok();
        }

        public async Task<List<PaymentRowViewModel>> GetPaymentsAsync()
        {
            return await _db.Payments.AsNoTracking()
                .OrderByDescending(p => p.CreatedAt)
                .Take(200)
                .Select(p => new PaymentRowViewModel
                {
                    Id = p.Id,
                    CompanyName = p.Company!.Name,
                    PlanName = p.Plan!.Name,
                    AmountNpr = p.AmountNpr,
                    Status = p.Status,
                    Pidx = p.Pidx,
                    TransactionId = p.TransactionId,
                    CreatedAt = p.CreatedAt,
                    PaidAt = p.PaidAt,
                    Remarks = p.Remarks
                })
                .ToListAsync();
        }

        private async Task<int> CountInRoleAsync(string roleName)
        {
            return await (from ur in _db.UserRoles
                          join r in _db.Roles on ur.RoleId equals r.Id
                          where r.Name == roleName
                          select ur.UserId).CountAsync();
        }
    }
}
