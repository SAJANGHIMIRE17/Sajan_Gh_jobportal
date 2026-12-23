using Microsoft.AspNetCore.Http;
using Sajan_Gh_jobportal.Services.Interfaces;

namespace Sajan_Gh_jobportal.Services.Implementations
{
    // Saves CV files in App_Data/cvs (outside wwwroot, so nobody can open them by typing a link)
    public class CvStorage : ICvStorage
    {
        private static readonly string[] AllowedExtensions = { ".pdf", ".doc", ".docx" };
        private const long MaxBytes = 5 * 1024 * 1024;

        private readonly string _folder;

        public CvStorage(IWebHostEnvironment env)
        {
            _folder = Path.Combine(env.ContentRootPath, "App_Data", "cvs");
            Directory.CreateDirectory(_folder);
        }

        public async Task<CvSaveResult> SaveAsync(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return new CvSaveResult(false, null, "Please choose a file.");

            if (file.Length > MaxBytes)
                return new CvSaveResult(false, null, "The CV must be 5 MB or smaller.");

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(ext))
                return new CvSaveResult(false, null, "Only PDF, DOC and DOCX files are allowed.");

            // Check the first bytes, so a text file renamed to .pdf is not accepted
            var header = new byte[8];
            int read;
            using (var s = file.OpenReadStream())
            {
                read = await s.ReadAsync(header, 0, header.Length);
            }
            if (!LooksValid(ext, header, read))
                return new CvSaveResult(false, null, "The file content does not match its type.");

            // The stored name is random, so file names from users are never trusted
            var storedName = Guid.NewGuid().ToString("N") + ext;
            using (var target = File.Create(Path.Combine(_folder, storedName)))
            {
                await file.CopyToAsync(target);
            }
            return new CvSaveResult(true, storedName, null);
        }

        public Stream? OpenRead(string storedName)
        {
            var safeName = Path.GetFileName(storedName);   // removes any folder parts
            var full = Path.Combine(_folder, safeName);
            return File.Exists(full) ? File.OpenRead(full) : null;
        }

        private static bool LooksValid(string ext, byte[] h, int read)
        {
            if (read < 4) return false;
            return ext switch
            {
                ".pdf" => h[0] == 0x25 && h[1] == 0x50 && h[2] == 0x44 && h[3] == 0x46,    // %PDF
                ".docx" => h[0] == 0x50 && h[1] == 0x4B,                                   // PK (zip)
                ".doc" => h[0] == 0xD0 && h[1] == 0xCF && h[2] == 0x11 && h[3] == 0xE0,    // old Word format
                _ => false
            };
        }
    }
}
