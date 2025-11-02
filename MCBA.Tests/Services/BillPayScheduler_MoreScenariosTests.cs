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

public class BillPayScheduler_MoreScenariosTests
{
    // tiny helper: DI with scoped DbContext against a named in-memory DB
    private static ServiceProvider BuildProvider(string dbName)
    {
        var services = new ServiceCollection();
        services.AddDbContext<MCBADbContext>(o => o.UseInMemoryDatabase(dbName), ServiceLifetime.Scoped);
        return services.BuildServiceProvider();
    }

    // call the private processor once (just for tests)
    private static async Task InvokeProcessAsync(BillPayScheduler s)
    {
        var m = typeof(BillPayScheduler).GetMethod(
            "ProcessDueBillsAsync",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance
        );
        await (Task)m!.Invoke(s, new object[] { CancellationToken.None })!;
    }

    [Fact]
    public async Task Insufficient_funds_marks_failed_and_sets_error()
    {
        // unique DB name so tests don't clash
        var dbName = nameof(Insufficient_funds_marks_failed_and_sets_error) + "-" + Guid.NewGuid().ToString("N");

        // seed: low balance, big bill -> should fail
        using (var db = new MCBADbContext(new DbContextOptionsBuilder<MCBADbContext>().UseInMemoryDatabase(dbName).Options))
        {
            db.Customers.Add(new Customer { CustomerID = 1, Name = "n" });
            db.Accounts.Add(new Account { AccountNumber = 1001, CustomerID = 1, AccountType = "S", Balance = 5m });
            db.Payees.Add(new Payee { PayeeID = 1, Name = "Util" });
            db.BillPays.Add(new BillPay
            {
                BillPayID = 10, AccountNumber = 1001, PayeeID = 1, Amount = 50m,
                Period = 'O', Status = 'P', ScheduleTimeUtc = DateTime.UtcNow.AddMinutes(-1) // due now
            });
            await db.SaveChangesAsync();
        }

        // run scheduler with its own scoped context
        using var provider = BuildProvider(dbName);
        var scheduler = new BillPayScheduler(
            provider.GetRequiredService<IServiceScopeFactory>(),
            new NullLogger<BillPayScheduler>());

        await InvokeProcessAsync(scheduler);

        // verify using a fresh context (no stale tracking)
        using var scope = provider.CreateScope();
        var verify = scope.ServiceProvider.GetRequiredService<MCBADbContext>();

        var bp = await verify.BillPays.FindAsync(10);
        bp!.Status.Should().Be('F');                          // should be failed
        bp.Error.Should().Contain("Insufficient funds");      // with reason
        bp.LastAttemptUtc.Should().NotBeNull();               // attempt recorded
    }

    [Fact]
    public async Task Missing_account_records_not_settled()
    {
        // new DB just for this test
        var dbName = nameof(Missing_account_records_not_settled) + "-" + Guid.NewGuid().ToString("N");

        // seed: bill points to a non-existent account
        using (var db = new MCBADbContext(new DbContextOptionsBuilder<MCBADbContext>().UseInMemoryDatabase(dbName).Options))
        {
            db.Customers.Add(new Customer { CustomerID = 1, Name = "n" });
            db.Payees.Add(new Payee { PayeeID = 1, Name = "Util" });
            db.BillPays.Add(new BillPay
            {
                BillPayID = 11, AccountNumber = 9999, PayeeID = 1, Amount = 1m,
                Period = 'O', Status = 'P', ScheduleTimeUtc = DateTime.UtcNow.AddMinutes(-1)
            });
            await db.SaveChangesAsync();
        }

        // run scheduler once
        using var provider = BuildProvider(dbName);
        var scheduler = new BillPayScheduler(
            provider.GetRequiredService<IServiceScopeFactory>(),
            new NullLogger<BillPayScheduler>());

        await InvokeProcessAsync(scheduler);

        // check result with a clean context
        using var scope = provider.CreateScope();
        var verify = scope.ServiceProvider.GetRequiredService<MCBADbContext>();

        var bp = await verify.BillPays.FindAsync(11);
        bp!.Status.Should().NotBe('S'); // not settled; impl may keep P or set F
    }
}
