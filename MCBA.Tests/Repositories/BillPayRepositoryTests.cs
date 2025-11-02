using System;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using MCBA.AdminApi.Repositories;
using MCBA.Infrastructure.Entities;
using MCBA.Tests.TestHelpers;
using Xunit;

public class BillPayRepositoryTests
{
    //not-found id should be a no-op (no throw, no changes)...
    [Fact]
    public async Task SetBlockedAsync_returns_when_not_found()
    {
        //arrange...fresh in-memory db + repo...
        var db = DbContextFactory.Create(nameof(SetBlockedAsync_returns_when_not_found));
        var repo = new BillPayRepository(db);

        //act...block a missing id (should silently do nothing)...
        await repo.BlockAsync(404);

        //assert...db still empty...
        (await repo.GetAllAsync(null)).Should().BeEmpty();
    }

    //terminal statuses must not be mutated by block calls...
    [Theory]
    [InlineData('C')] //cancelled...
    [InlineData('F')] //failed...
    public async Task SetBlockedAsync_skips_when_status_is_terminal(char status)
    {
        //arrange...seed one row in a terminal state...
        var db = DbContextFactory.Create(nameof(SetBlockedAsync_skips_when_status_is_terminal) + status);
        db.BillPays.Add(new BillPay {
            BillPayID = 2, AccountNumber = 1, PayeeID = 1, Amount = 10m,
            Period = 'O', Status = status, ScheduleTimeUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var repo = new BillPayRepository(db);

        //act...try to block it (should be ignored)...
        await repo.BlockAsync(2);

        //assert...status remains untouched...
        (await repo.GetByIdAsync(2))!.Status.Should().Be(status);
    }

    //blocked filter should split B vs non-B and return all when null...
    [Fact]
    public async Task GetAllAsync_filters_blocked_flag()
    {
        //arrange...seed one blocked, one pending...
        var db = DbContextFactory.Create(nameof(GetAllAsync_filters_blocked_flag));
        db.BillPays.AddRange(
            new BillPay { BillPayID = 10, AccountNumber=1, PayeeID=1, Amount=1m, Period='O', Status='B', ScheduleTimeUtc=DateTime.UtcNow },
            new BillPay { BillPayID = 11, AccountNumber=1, PayeeID=1, Amount=1m, Period='O', Status='P', ScheduleTimeUtc=DateTime.UtcNow }
        );
        await db.SaveChangesAsync();
        var repo = new BillPayRepository(db);

        //act...fetch each view...
        var blocked = await repo.GetAllAsync(true);
        var notBlocked = await repo.GetAllAsync(false);
        var all = await repo.GetAllAsync(null);

        //assert...slices match expectations...
        blocked.Should().OnlyContain(b => b.Status == 'B');
        notBlocked.Should().OnlyContain(b => b.Status != 'B');
        all.Should().HaveCount(2);
    }

    
}
