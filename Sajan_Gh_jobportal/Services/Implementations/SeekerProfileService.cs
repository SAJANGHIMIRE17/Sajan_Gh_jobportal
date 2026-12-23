using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sajan_Gh_jobportal.Data;
using Sajan_Gh_jobportal.Models.Entities;
using Sajan_Gh_jobportal.Models.ViewModels;
using Sajan_Gh_jobportal.Services.Interfaces;

namespace Sajan_Gh_jobportal.Services.Implementations
{
    public class SeekerProfileService : ISeekerProfileService
    {
        private readonly AppDbContext _db;
        private readonly ICvStorage _cv;

        public SeekerProfileService(AppDbContext db, ICvStorage cv)
        {
            _db = db;
            _cv = cv;
        }

        public async Task<SeekerProfileViewModel?> GetAsync(string userId)
        {
            var p = await _db.SeekerProfiles.AsNoTracking()
                .Include(x => x.Skills)
                .FirstOrDefaultAsync(x => x.UserId == userId);
            if (p == null) return null;

            var vm = new SeekerProfileViewModel
            {
                DesiredTitle = p.DesiredTitle,
                Education = p.Education,
                ExperienceYears = p.ExperienceYears,
                ExpectedSalary = p.ExpectedSalary,
                Summary = p.Summary,
                PreferredLocationId = p.PreferredLocationId,
                SelectedSkillIds = p.Skills.Select(s => s.SkillId).ToList()
            };
            await PrepareAsync(userId, vm);
            return vm;
        }

        // Fills the drop-down lists and the "has a CV" flag
        public async Task PrepareAsync(string userId, SeekerProfileViewModel vm)
        {
            vm.Cities = await _db.Locations.AsNoTracking()
                .OrderBy(l => l.City)
                .Select(l => new SelectListItem { Value = l.Id.ToString(), Text = l.City })
                .ToListAsync();

            vm.AllSkills = await _db.Skills.AsNoTracking()
                .OrderBy(s => s.Name)
                .Select(s => new SelectListItem { Value = s.Id.ToString(), Text = s.Name })
                .ToListAsync();

            vm.HasCv = await _db.SeekerProfiles
                .AnyAsync(p => p.UserId == userId && p.CvFileName != null && p.CvFileName != "");
        }

        public async Task<ServiceResult> SaveAsync(string userId, SeekerProfileViewModel vm)
        {
            var profile = await _db.SeekerProfiles.Include(p => p.Skills)
                .FirstOrDefaultAsync(p => p.UserId == userId);
            if (profile == null) return ServiceResult.Fail("Profile not found.");

            if (vm.CvFile != null && vm.CvFile.Length > 0)
            {
                var saved = await _cv.SaveAsync(vm.CvFile);
                if (!saved.Ok) return ServiceResult.Fail(saved.Error ?? "The CV could not be saved.");
                profile.CvFileName = saved.StoredName;
            }

            int? preferred = vm.PreferredLocationId;
            if (preferred.HasValue && !await _db.Locations.AnyAsync(l => l.Id == preferred.Value))
                preferred = null;

            profile.DesiredTitle = vm.DesiredTitle?.Trim() ?? "";
            profile.Education = vm.Education?.Trim() ?? "";
            profile.ExperienceYears = vm.ExperienceYears;
            profile.ExpectedSalary = vm.ExpectedSalary;
            profile.Summary = vm.Summary?.Trim() ?? "";
            profile.PreferredLocationId = preferred;

            _db.SeekerSkills.RemoveRange(profile.Skills);
            profile.Skills.Clear();
            var ids = vm.SelectedSkillIds.Distinct().ToList();
            var validIds = await _db.Skills.Where(s => ids.Contains(s.Id)).Select(s => s.Id).ToListAsync();
            foreach (var id in validIds)
                profile.Skills.Add(new SeekerSkill { SkillId = id });

            await _db.SaveChangesAsync();
            return ServiceResult.Ok();
        }
    }
}
