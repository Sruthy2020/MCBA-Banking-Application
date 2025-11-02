using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MCBA.Infrastructure;
using MCBA.Infrastructure.Entities;
using MCBA.Web.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

public class BillPayScheduler_FailureTests
{
    // build DI with a scoped DbContext using a unique in-memory DB name
    private static ServiceProvider BuildProvider(string dbName)
    {
        var services = new ServiceCollection();
        services.AddDbContext<MCBADbContext>(o => o.UseInMemoryDatabase(dbName), ServiceLifetime.Scoped);
        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task Insufficient_funds_marks_failed_and_sets_error()
    {
        // unique DB per test so nothing leaks across runs
        var dbName = nameof(Insufficient_funds_marks_failed_and_sets_error) + "-" + Guid.NewGuid().ToString("N");

        // seed test data (separate context, quick and clean)
        using (var db = new MCBADbContext(
                   new DbContextOptionsBuilder<MCBADbContext>().UseInMemoryDatabase(dbName).Options))
        {
            db.Customers.Add(new Customer { CustomerID = 1, Name = "n" });
            db.Accounts.Add(new Account { AccountNumber = 1001, CustomerID = 1, AccountType = "S", Balance = 1m });
            db.Payees.Add(new Payee { PayeeID = 1, Name = "Util" });
            db.BillPays.Add(new BillPay
            {
                BillPayID = 99,
                AccountNumber = 1001,
                PayeeID = 1,
                Amount = 10m,
                Period = 'O',
                Status = 'P',
                ScheduleTimeUtc = DateTime.UtcNow.AddMinutes(-1) // due now
            });
            await db.SaveChangesAsync();
        }

        // spin up DI so the scheduler gets its own scoped DbContext
        using var provider = BuildProvider(dbName);
        var scheduler = new BillPayScheduler(
            provider.GetRequiredService<IServiceScopeFactory>(),
            new NullLogger<BillPayScheduler>());

        // call the private processor once (reflection for test only)
        var m = typeof(BillPayScheduler).GetMethod(
            "ProcessDueBillsAsync",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        await (Task)m!.Invoke(scheduler, new object[] { CancellationToken.None })!;

        // verify using a fresh context (no old tracking hanging around)
        using var scope = provider.CreateScope();
        var verify = scope.ServiceProvider.GetRequiredService<MCBADbContext>();

        var bp = await verify.BillPays.FindAsync(99);
        bp!.Status.Should().Be('F');                 // should fail
        bp.Error.Should().NotBeNullOrWhiteSpace();   // and record a reason
    }
}
