using Microsoft.AspNetCore.Mvc.Rendering;
using Sajan_Gh_jobportal.Models.Entities;
using Sajan_Gh_jobportal.Models.ViewModels;

namespace Sajan_Gh_jobportal.Services.Interfaces
{
    public interface ICompanyService
    {
        Task<Company?> GetByOwnerAsync(string userId);
        Task<CompanyProfileViewModel?> GetProfileAsync(string userId);
        Task<ServiceResult> UpdateProfileAsync(string userId, CompanyProfileViewModel vm);
        Task<List<SelectListItem>> CityOptionsAsync();
    }
}
