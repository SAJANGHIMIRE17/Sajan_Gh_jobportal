using Microsoft.AspNetCore.Http;

namespace Sajan_Gh_jobportal.Services.Interfaces
{
    public record CvSaveResult(bool Ok, string? StoredName, string? Error);

    public interface ICvStorage
    {
        Task<CvSaveResult> SaveAsync(IFormFile file);
        Stream? OpenRead(string storedName);
    }
}
