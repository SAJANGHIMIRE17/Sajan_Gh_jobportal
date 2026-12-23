namespace Sajan_Gh_jobportal.Services
{
    // Services return this instead of throwing errors for normal problems such as "already applied"
    public class ServiceResult
    {
        public bool Success { get; private set; }
        public string? Error { get; private set; }
        public int? Id { get; private set; }

        public static ServiceResult Ok(int? id = null) => new ServiceResult { Success = true, Id = id };
        public static ServiceResult Fail(string error) => new ServiceResult { Success = false, Error = error };
    }
}
