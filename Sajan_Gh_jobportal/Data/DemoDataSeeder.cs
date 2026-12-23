using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Sajan_Gh_jobportal.Models.Entities;
using Sajan_Gh_jobportal.Models.Enums;

namespace Sajan_Gh_jobportal.Data
{
    public static class DemoDataSeeder
    {
        public static async Task SeedAsync(AppDbContext context, UserManager<ApplicationUser> userManager, string password)
        {
            if (await context.Jobs.AnyAsync()) return;   // seed only once

            var rnd = new Random(2026);
            var now = DateTime.UtcNow;
            var locations = await context.Locations.OrderBy(l => l.Id).ToListAsync();

            // Skills
            string[] skillNames = { "C#", "ASP.NET Core", "SQL", "Git", "HTML / CSS", "JavaScript", "Python",
                "Java", "Excel", "Communication", "Accounting", "Sales", "Customer Service", "Figma", "Testing", "React" };
            foreach (var n in skillNames)
                if (!await context.Skills.AnyAsync(s => s.Name == n)) context.Skills.Add(new Skill { Name = n });
            await context.SaveChangesAsync();
            var skills = await context.Skills.ToListAsync();

            // 50 companies (10 name starts x 5 name endings)
            string[] pre = { "Himalayan", "Everest", "Lumbini", "Annapurna", "Rara", "Patan", "Gorkha", "Mustang", "Sagarmatha", "Koshi" };
            string[] post = { "Soft", "Traders", "Bank", "Logistics", "Learning" };
            string[] industry = { "Software", "Retail", "Finance", "Transport", "Education" };
            var companies = new List<Company>();
            for (int i = 0; i < 50; i++)
            {
                var user = new ApplicationUser
                {
                    UserName = $"company{i + 1}@demo.elevate",
                    Email = $"company{i + 1}@demo.elevate",
                    FullName = $"Owner of {pre[i % 10]} {post[i / 10]}",
                    EmailConfirmed = true
                };
                if (!(await userManager.CreateAsync(user, password)).Succeeded) continue;
                await userManager.AddToRoleAsync(user, "JobProvider");
                var loc = locations[i % locations.Count];
                companies.Add(new Company
                {
                    OwnerUserId = user.Id,
                    Name = $"{pre[i % 10]} {post[i / 10]}",
                    Industry = industry[i / 10],
                    Address = $"{loc.City}, Nepal",
                    Website = $"https://www.company{i + 1}.example",
                    Description = $"{pre[i % 10]} {post[i / 10]} is a growing {industry[i / 10].ToLower()} company based in {loc.City}.",
                    IsVerified = i % 5 != 0,
                    LocationId = loc.Id
                });
            }
            context.Companies.AddRange(companies);
            await context.SaveChangesAsync();

            // 50 job seekers
            string[] first = { "Aarav", "Sita", "Ram", "Gita", "Bikash", "Anita", "Sujan", "Pooja", "Nabin", "Rina" };
            string[] last = { "Sharma", "Thapa", "Gurung", "Shrestha", "Karki" };
            string[] titles = { "Software Developer", "Accountant", "Sales Executive", "Teacher", "Customer Support Officer" };
            var seekerIds = new List<string>();
            for (int i = 0; i < 50; i++)
            {
                var user = new ApplicationUser
                {
                    UserName = $"seeker{i + 1}@demo.elevate",
                    Email = $"seeker{i + 1}@demo.elevate",
                    FullName = $"{first[i % 10]} {last[i / 10]}",
                    EmailConfirmed = true
                };
                if (!(await userManager.CreateAsync(user, password)).Succeeded) continue;
                await userManager.AddToRoleAsync(user, "JobSeeker");
                seekerIds.Add(user.Id);
                var profile = new SeekerProfile
                {
                    UserId = user.Id,
                    DesiredTitle = titles[i % 5],
                    Education = i % 2 == 0 ? "Bachelor's degree" : "Diploma",
                    ExperienceYears = rnd.Next(0, 8),
                    ExpectedSalary = 20000 + rnd.Next(0, 8) * 5000,
                    Summary = "Motivated candidate looking for a suitable opportunity.",
                    PreferredLocationId = locations[rnd.Next(locations.Count)].Id
                };
                foreach (var s in skills.OrderBy(_ => rnd.Next()).Take(3))
                    profile.Skills.Add(new SeekerSkill { SkillId = s.Id });
                context.SeekerProfiles.Add(profile);
            }
            await context.SaveChangesAsync();

            // 50 jobs (one per company)
            string[] jobTitles = { "Junior .NET Developer", "Accounts Assistant", "Sales Representative", "Mathematics Teacher",
                "Customer Support Agent", "QA Intern", "Web Designer", "Office Administrator", "Data Entry Operator", "Marketing Officer" };
            string[] cats = { "IT", "Finance", "Sales", "Education", "Support", "IT", "Design", "Administration", "Administration", "Marketing" };
            var types = Enum.GetValues<JobType>();
            for (int i = 0; i < 50; i++)
            {
                var c = companies.ElementAtOrDefault(i);
                if (c == null) break;
                var min = 20000 + rnd.Next(0, 10) * 5000;
                var job = new Job
                {
                    CompanyId = c.Id,
                    Title = jobTitles[i % 10],
                    Category = cats[i % 10],
                    Description = $"{c.Name} is looking for a {jobTitles[i % 10]}. You will work with a friendly team and grow your skills.",
                    LocationId = c.LocationId,
                    JobType = types[i % types.Length],
                    SalaryMin = min,
                    SalaryMax = min + 15000,
                    Openings = 1 + i % 3,
                    PostedAt = now.AddDays(-rnd.Next(0, 30)),
                    Deadline = now.AddDays(10 + rnd.Next(0, 50)),
                    Status = JobStatus.Active,
                    IsFeatured = i % 10 == 0,
                    IsFreeListing = true
                };
                foreach (var s in skills.OrderBy(_ => rnd.Next()).Take(3))
                    job.Skills.Add(new JobSkill { SkillId = s.Id });
                context.Jobs.Add(job);
            }
            await context.SaveChangesAsync();

            // A few applications so the dashboards are not empty (no CV file attached)
            var jobs = await context.Jobs.OrderBy(j => j.Id).ToListAsync();
            for (int i = 0; i < 20 && i < seekerIds.Count; i++)
            {
                for (int k = 0; k < 2; k++)
                {
                    var job = jobs[(i * 2 + k) % jobs.Count];
                    context.JobApplications.Add(new JobApplication
                    {
                        JobId = job.Id,
                        SeekerUserId = seekerIds[i],
                        CoverNote = "I am interested in this role.",
                        Status = (ApplicationStatus)rnd.Next(0, 5),
                        AppliedAt = now.AddDays(-rnd.Next(0, 10))
                    });
                }
            }
            await context.SaveChangesAsync();
        }
    }
}
