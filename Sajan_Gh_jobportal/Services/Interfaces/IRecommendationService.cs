using Sajan_Gh_jobportal.Models.ViewModels;

namespace Sajan_Gh_jobportal.Services.Interfaces
{
    public interface IRecommendationService
    {
        Task<RecommendedPageViewModel> GetForSeekerAsync(string userId, int count);
    }
}
