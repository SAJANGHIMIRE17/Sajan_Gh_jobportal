using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Sajan_Gh_jobportal.Data;
using Sajan_Gh_jobportal.Models.Entities;
using Sajan_Gh_jobportal.Models.Enums;
using Sajan_Gh_jobportal.Models.ViewModels;
using Sajan_Gh_jobportal.Services.Helpers;
using Sajan_Gh_jobportal.Services.Implementations;
using Sajan_Gh_jobportal.Services.Payments;

namespace Sajan_Gh_jobportal.Tests
{
    // A pretend Khalti, so the tests never need the internet
    public class FakeGateway : IPaymentGateway
    {
        private readonly string _status;
        private readonly long _paisa;

        public FakeGateway(string status, long paisa)
        {
            _status = status;
            _paisa = paisa;
        }

        public string Name => "Fake";

        public Task<GatewayInitResult> InitiateAsync(GatewayInitRequest request)
            => Task.FromResult(new GatewayInitResult(true, "test-pidx", "https://example.test/pay", null));

        public Task<GatewayVerifyResult> VerifyAsync(string pidx)
            => Task.FromResult(new GatewayVerifyResult(_status, _paisa, "TXN1"));
    }

    [TestClass]
    public class PortalTests
    {
        // A new empty database for every test, with the seeded plans and cities
        private static AppDbContext NewDb()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            var db = new AppDbContext(options);
            db.Database.EnsureCreated();
            return db;
        }

        private static IConfiguration EmptyConfig() => new ConfigurationBuilder().Build();

        private static Job NewJob(int companyId, int locationId) => new Job
        {
            CompanyId = companyId,
            Title = "Developer",
            Category = "IT",
            Description = "A test job for the unit tests.",
            LocationId = locationId,
            Deadline = DateTime.UtcNow.AddDays(10),
            IsFreeListing = true
        };

        private static async Task<Company> AddCompanyAsync(AppDbContext db)
        {
            var company = new Company { Name = "Test Co", OwnerUserId = "owner-1", LocationId = 1 };
            db.Companies.Add(company);
            await db.SaveChangesAsync();
            return company;
        }

        [TestMethod]
        public void Job_IsOpen_OnlyWhenActiveAndBeforeDeadline()
        {
            var job = NewJob(1, 1);
            Assert.IsTrue(job.IsOpen(DateTime.UtcNow));
            Assert.IsFalse(job.IsOpen(DateTime.UtcNow.AddDays(20)));

            job.Close();
            Assert.IsFalse(job.IsOpen(DateTime.UtcNow));
        }

        [TestMethod]
        public void Membership_IsActive_OnlyInsideItsDates()
        {
            var now = DateTime.UtcNow;
            var membership = new Membership { StartsAt = now.AddDays(-1), EndsAt = now.AddDays(1) };

            Assert.IsTrue(membership.IsActiveAt(now));
            Assert.IsFalse(membership.IsActiveAt(now.AddDays(5)));
        }

        [TestMethod]
        public void Distance_KathmanduToLalitpurIsShort_AndToPokharaIsLong()
        {
            var lalitpur = GeoHelper.DistanceKm(27.7172, 85.3240, 27.6588, 85.3247);
            var pokhara = GeoHelper.DistanceKm(27.7172, 85.3240, 28.2096, 83.9856);

            Assert.IsTrue(lalitpur > 5 && lalitpur < 8);
            Assert.IsTrue(pokhara > 130 && pokhara < 160);
        }

        [TestMethod]
        public async Task Search_Ktm_ShowsNearbyCity_ButNotFarCity()
        {
            using var db = NewDb();
            var company = await AddCompanyAsync(db);
            db.Jobs.AddRange(NewJob(company.Id, 2), NewJob(company.Id, 7));   // Lalitpur and Pokhara
            await db.SaveChangesAsync();

            var service = new JobService(db, new MembershipService(db), EmptyConfig());
            var result = await service.GetPagedJobsAsync(new JobFilter { City = "ktm" }, 1, 6);

            Assert.AreEqual(1, result.TotalCount);
            Assert.AreEqual("Lalitpur", result.Items[0].City);
        }

        [TestMethod]
        public async Task SixthJob_WithoutMembership_IsBlocked()
        {
            using var db = NewDb();
            var company = await AddCompanyAsync(db);
            var service = new MembershipService(db);

            for (int i = 0; i < 4; i++) db.Jobs.Add(NewJob(company.Id, 1));
            await db.SaveChangesAsync();
            Assert.IsTrue((await service.CanPostJobAsync(company.Id)).Allowed);    // the 5th is free

            db.Jobs.Add(NewJob(company.Id, 1));
            await db.SaveChangesAsync();
            Assert.IsFalse((await service.CanPostJobAsync(company.Id)).Allowed);   // the 6th is blocked
        }

        [TestMethod]
        public async Task SameSeeker_CannotApplyTwice()
        {
            using var db = NewDb();
            var company = await AddCompanyAsync(db);
            var job = NewJob(company.Id, 1);
            db.Jobs.Add(job);
            db.SeekerProfiles.Add(new SeekerProfile { UserId = "seeker-1", CvFileName = "cv.pdf" });
            await db.SaveChangesAsync();

            // No file is uploaded here, so the CV storage is never used
            var service = new ApplicationService(db, null!);

            Assert.IsTrue((await service.ApplyAsync(job.Id, "seeker-1", "Hello", null)).Success);
            Assert.IsFalse((await service.ApplyAsync(job.Id, "seeker-1", "Hello again", null)).Success);
            Assert.AreEqual(1, await db.JobApplications.CountAsync());
        }

        private static async Task<(PaymentService Service, AppDbContext Db, int CompanyId)> PaymentSetupAsync(
            string gatewayStatus, long paisa)
        {
            var db = NewDb();
            var company = await AddCompanyAsync(db);
            db.Payments.Add(new Payment { CompanyId = company.Id, MembershipPlanId = 2, AmountNpr = 11, Pidx = "p1" });
            await db.SaveChangesAsync();

            var service = new PaymentService(db, new FakeGateway(gatewayStatus, paisa),
                                             new MembershipService(db), EmptyConfig());
            return (service, db, company.Id);
        }

        [TestMethod]
        public async Task CompletedPayment_CheckedTwice_CreatesOneMembership()
        {
            var (service, db, companyId) = await PaymentSetupAsync("Completed", 1100);

            await service.VerifyPaymentAsync("p1", companyId);
            var second = await service.VerifyPaymentAsync("p1", companyId);

            Assert.AreEqual(PaymentOutcome.Completed, second.Outcome);
            Assert.AreEqual(1, await db.Memberships.CountAsync());
        }

        [TestMethod]
        public async Task CancelledPayment_CreatesNoMembership()
        {
            var (service, db, companyId) = await PaymentSetupAsync("User canceled", 1100);

            var result = await service.VerifyPaymentAsync("p1", companyId);

            Assert.AreEqual(PaymentOutcome.Failed, result.Outcome);
            Assert.AreEqual(0, await db.Memberships.CountAsync());
        }

        [TestMethod]
        public async Task WrongAmount_IsRejected()
        {
            var (service, db, companyId) = await PaymentSetupAsync("Completed", 100);

            var result = await service.VerifyPaymentAsync("p1", companyId);

            Assert.AreEqual(PaymentOutcome.Failed, result.Outcome);
            Assert.AreEqual(0, await db.Memberships.CountAsync());
        }
    }
}
