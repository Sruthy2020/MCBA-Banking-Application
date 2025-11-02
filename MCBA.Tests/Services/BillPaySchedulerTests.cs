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

public class BillPaySchedulerTests
{
    // simple helper: DI with a scoped DbContext pointing at a named in-memory DB
    private static ServiceProvider BuildProvider(string dbName)
    {
        var services = new ServiceCollection();
        services.AddDbContext<MCBADbContext>(o => o.UseInMemoryDatabase(dbName), ServiceLifetime.Scoped);
        return services.BuildServiceProvider();
    }

    // just call the private processor once (reflection only for tests)
    private static async Task InvokePrivateOnceAsync(BillPayScheduler s)
    {
        var m = typeof(BillPayScheduler).GetMethod(
            "ProcessDueBillsAsync",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        await (Task)m!.Invoke(s, new object[] { CancellationToken.None })!;
    }

    [Fact]
    public async Task Processes_one_off_sets_status_S_and_debits()
    {
        // unique db name per test to avoid cross-test leaks
        var dbName = nameof(Processes_one_off_sets_status_S_and_debits) + "-" + Guid.NewGuid().ToString("N");

        // seed: one-off bill due now with enough funds
        var seedOpts = new DbContextOptionsBuilder<MCBADbContext>().UseInMemoryDatabase(dbName).Options;
        using (var db = new MCBADbContext(seedOpts))
        {
            db.Customers.Add(new Customer { CustomerID = 1, Name = "n" });
            db.Accounts.Add(new Account { AccountNumber = 1001, CustomerID = 1, AccountType = "S", Balance = 50m });
            db.Payees.Add(new Payee { PayeeID = 1, Name = "Util" });
            db.BillPays.Add(new BillPay
            {
                BillPayID = 1, AccountNumber = 1001, PayeeID = 1, Amount = 10m,
                Period = 'O', Status = 'P', ScheduleTimeUtc = DateTime.UtcNow.AddMinutes(-1) // due
            });
            await db.SaveChangesAsync();
        }

        // run scheduler (it gets its own scoped DbContext via DI)
        using var provider = BuildProvider(dbName);
        var scheduler = new BillPayScheduler(
            provider.GetRequiredService<IServiceScopeFactory>(),
            new NullLogger<BillPayScheduler>());

        await InvokePrivateOnceAsync(scheduler);

        // verify using a fresh context so tracking doesn’t bite us
        using var scope = provider.CreateScope();
        var verify = scope.ServiceProvider.GetRequiredService<MCBADbContext>();

        var bp = await verify.BillPays.FindAsync(1);
        bp!.Status.Should().Be('S');                 // settled
        (await verify.Accounts.FindAsync(1001))!.Balance.Should().Be(40m); // debited 10
    }

    [Fact]
    public async Task Processes_monthly_reschedules_and_keeps_status_P()
    {
        // fresh db for this test too
        var dbName = nameof(Processes_monthly_reschedules_and_keeps_status_P) + "-" + Guid.NewGuid().ToString("N");

        var now = DateTime.UtcNow.AddMinutes(-1);

        // seed: monthly bill, should move forward but stay pending
        using (var db = new MCBADbContext(new DbContextOptionsBuilder<MCBADbContext>().UseInMemoryDatabase(dbName).Options))
        {
            db.Customers.Add(new Customer { CustomerID = 1, Name = "n" });
            db.Accounts.Add(new Account { AccountNumber = 1001, CustomerID = 1, AccountType = "S", Balance = 100m });
            db.Payees.Add(new Payee { PayeeID = 1, Name = "Util" });
            db.BillPays.Add(new BillPay
            {
                BillPayID = 2, AccountNumber = 1001, PayeeID = 1, Amount = 10m,
                Period = 'M', Status = 'P', ScheduleTimeUtc = now
            });
            await db.SaveChangesAsync();
        }

        using var provider = BuildProvider(dbName);
        var scheduler = new BillPayScheduler(
            provider.GetRequiredService<IServiceScopeFactory>(),
            new NullLogger<BillPayScheduler>());

        await InvokePrivateOnceAsync(scheduler);

        // check results with a clean context
        using var scope = provider.CreateScope();
        var verify = scope.ServiceProvider.GetRequiredService<MCBADbContext>();

        var bp = await verify.BillPays.FindAsync(2);
        bp!.Status.Should().Be('P');                 // still pending
        bp.ScheduleTimeUtc.Should().BeAfter(now);    // moved forward a month
        (await verify.Accounts.FindAsync(1001))!.Balance.Should().Be(90m); // debited 10
    }
}
