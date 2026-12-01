using CoHome.AI.Clients;
using CoHome.Business.Application;
using CoHome.Entities;
using CoHome.Entities.Enums;
using CoHome.Tests.TestInfrastructure;
using static CoHome.Tests.TestInfrastructure.TestDatabase;

namespace CoHome.Tests.Application;

public class ApplicationTests : IDisposable
{
    private readonly TestDatabase _db = new();

    private ServiceFactory CreateFactory() =>
        new(_db.CreateContext, new FakeAiClient(), receiptFolder: Path.GetTempPath(),
            passwordHasher: new FakePasswordHasher(), now: () => new DateTime(2026, 12, 1));

    [Fact]
    public async Task Scope_ProvidesWorkingServices()
    {
        var factory = CreateFactory();

        await using (var scope = factory.CreateScope())
        {
            var summary = await scope.Dashboard.GetSummaryAsync(Ayse);
            Assert.Equal(330m, summary.MyBalance);

            var report = await scope.Reports.BuildMonthlyReportAsync(Ayse, 2026, 11);
            Assert.True(report.HasAiSummary);
        }

        // Her kapsam kendi DbContext'ini açar; önceki kapsam kapandıktan sonra yenisi çalışır.
        await using var second = factory.CreateScope();
        Assert.Equal(4, (await second.House.GetResidentsAsync(Ayse)).Count);
    }

    [Fact]
    public void Scope_ReusesSameServiceInstance()
    {
        using var scope = CreateFactory().CreateScope();

        Assert.Same(scope.Expenses, scope.Expenses);
        Assert.Equal(2, scope.Tasks.Strategies.Count);
    }

    [Fact]
    public void Factory_ReportsDemoMode()
    {
        Assert.True(CreateFactory().IsDemoAi);
    }

    [Fact]
    public void Session_SignInAndOut()
    {
        var session = new UserSession();
        var changes = 0;
        session.Changed += (_, _) => changes++;

        Assert.False(session.IsSignedIn);
        Assert.Throws<InvalidOperationException>(() => session.RequireUserId());

        session.SignIn(new User { Id = 1, HouseId = 1, FullName = "Ayşe Yılmaz", Role = UserRole.HouseAdmin });
        Assert.True(session.IsAdmin);
        Assert.Equal(1, session.RequireUserId());

        session.SignOut();
        Assert.False(session.IsSignedIn);
        Assert.False(session.IsAdmin);
        Assert.Equal(2, changes);
    }

    [Fact]
    public void Session_RefreshForOtherUser_Throws()
    {
        var session = new UserSession();
        session.SignIn(new User { Id = 1, HouseId = 1, FullName = "Ayşe", Role = UserRole.HouseAdmin });

        Assert.Throws<InvalidOperationException>(() => session.Refresh(new User { Id = 2, HouseId = 1 }));
    }

    public void Dispose() => _db.Dispose();
}
