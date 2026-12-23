using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sajan_Gh_jobportal.Data;
using Sajan_Gh_jobportal.Models.Entities;
using Sajan_Gh_jobportal.Models.ViewModels;
using Sajan_Gh_jobportal.Services.Interfaces;

namespace Sajan_Gh_jobportal.Services.Implementations
{
    public class CompanyService : ICompanyService
    {
        private readonly AppDbContext _db;

        public CompanyService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<Company?> GetByOwnerAsync(string userId)
        {
            return await _db.Companies.AsNoTracking().FirstOrDefaultAsync(c => c.OwnerUserId == userId);
        }

        public async Task<CompanyProfileViewModel?> GetProfileAsync(string userId)
        {
            var c = await _db.Companies.AsNoTracking().FirstOrDefaultAsync(x => x.OwnerUserId == userId);
            if (c == null) return null;

            return new CompanyProfileViewModel
            {
                Name = c.Name,
                Industry = c.Industry,
                Address = c.Address,
                Website = c.Website,
                Description = c.Description,
                LocationId = c.LocationId,
                IsVerified = c.IsVerified,
                Cities = await CityOptionsAsync()
            };
        }

        public async Task<ServiceResult> UpdateProfileAsync(string userId, CompanyProfileViewModel vm)
        {
            var company = await _db.Companies.FirstOrDefaultAsync(c => c.OwnerUserId == userId);
            if (company == null) return ServiceResult.Fail("Company not found.");

            if (!await _db.Locations.AnyAsync(l => l.Id == vm.LocationId))
                return ServiceResult.Fail("Please choose a valid city.");

            company.Name = vm.Name.Trim();
            company.Industry = vm.Industry?.Trim() ?? "";
            company.Address = vm.Address?.Trim() ?? "";
            company.Website = vm.Website?.Trim() ?? "";
            company.Description = vm.Description?.Trim() ?? "";
            company.LocationId = vm.LocationId;

            await _db.SaveChangesAsync();
            return ServiceResult.Ok();
        }

        public async Task<List<SelectListItem>> CityOptionsAsync()
        {
            return await _db.Locations.AsNoTracking()
                .OrderBy(l => l.City)
                .Select(l => new SelectListItem { Value = l.Id.ToString(), Text = l.City })
                .ToListAsync();
        }
    }
}
