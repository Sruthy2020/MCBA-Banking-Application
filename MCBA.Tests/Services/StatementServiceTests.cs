using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using MCBA.Infrastructure.Entities;
using MCBA.Web.Services;
using MCBA.Tests.TestHelpers;
using System.IO;
using Xunit;

public class StatementServiceTests
{
    [Fact]
    public async Task GetTransactionsPageAsync_paginates_desc_by_time()
    {
        //arrange:10 txns ascending times so page 0 returns newest 4...
        var db = DbContextFactory.Create(nameof(GetTransactionsPageAsync_paginates_desc_by_time));
        var cust = new Customer{ CustomerID=7, Name="n" };
        var acc = new Account{ AccountNumber=7001, CustomerID=7, AccountType="S", Balance=0 };
        db.Customers.Add(cust);
        db.Accounts.Add(acc);
        for (int i=0;i<10;i++)
        {
            db.Transactions.Add(new Transaction{
                AccountNumber=7001, TransactionType='D', Amount=1+i, TransactionTimeUtc=System.DateTime.UtcNow.AddMinutes(i)
            });
        }
        await db.SaveChangesAsync();
        var svc = new StatementService(db);

        //act:page 0 of size 4...
        var (rows,total) = await svc.GetTransactionsPageAsync(7,7001,pageIndex:0,pageSize:4);

        //assert:count and latest-first ordering...
        total.Should().Be(10);
        rows.Should().HaveCount(4);
        rows.First().Amount.Should().Be(10);
    }

    [Fact]
    public async Task GetBalanceAsync_throws_when_not_owned()
    {
        //arrange:account belongs to someone else...
        var db = DbContextFactory.Create(nameof(GetBalanceAsync_throws_when_not_owned));
        db.Customers.Add(new Customer { CustomerID = 1, Name = "n" });
        db.Accounts.Add(new Account { AccountNumber = 1001, CustomerID = 2, AccountType = "S", Balance = 5 });
        await db.SaveChangesAsync();

        var svc = new StatementService(db);

        //act+assert:ownership guard kicks in...
        var act = async () => await svc.GetBalanceAsync(1, 1001);
        (await Assert.ThrowsAsync<System.InvalidOperationException>(act))
            .Message.Should().Contain("not owned");
    }

    [Fact]
    public async Task GetTransactionsPageAsync_throws_when_not_owned()
    {
        //arrange:foreign account again...
        var db = DbContextFactory.Create(nameof(GetTransactionsPageAsync_throws_when_not_owned));
        db.Customers.Add(new Customer { CustomerID = 1, Name = "n" });
        db.Accounts.Add(new Account { AccountNumber = 1001, CustomerID = 2, AccountType = "S", Balance = 0 });
        await db.SaveChangesAsync();

        var svc = new StatementService(db);

        //act+assert:blocked by same guard...
        var act = async () => await svc.GetTransactionsPageAsync(1, 1001, 0, 4);
        (await Assert.ThrowsAsync<System.InvalidOperationException>(act)).Message.Should().Contain("not owned");
    }

    [Fact]
    public async Task ExportAllAsync_writes_file_and_has_content()
    {
        //arrange:one txn to show up in export text...
        var db = DbContextFactory.Create(nameof(ExportAllAsync_writes_file_and_has_content));
        db.Customers.Add(new Customer { CustomerID = 1, Name = "n" });
        db.Accounts.Add(new Account { AccountNumber = 1001, CustomerID = 1, AccountType = "S", Balance = 0 });
        db.Transactions.Add(new Transaction
        {
            AccountNumber = 1001, TransactionType = 'D', Amount = 12.34m,
            TransactionTimeUtc = System.DateTime.UtcNow, Comment = "seed"
        });
        await db.SaveChangesAsync();

        var svc = new StatementService(db);

        //act:generate text file...
        var path = await svc.ExportAllAsync(1, 1001);

        //assert:file created and contains identifiers...
        File.Exists(path).Should().BeTrue();
        var text = await File.ReadAllTextAsync(path);
        text.Should().Contain("Transaction History").And.Contain("Account: 1001").And.Contain("seed");
    }
}
