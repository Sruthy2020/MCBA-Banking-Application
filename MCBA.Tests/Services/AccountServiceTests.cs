using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using MCBA.Infrastructure.Entities;
using MCBA.Tests.TestHelpers;
using MCBA.Web.Services;
using Xunit;

public class AccountServiceTests
{
    [Fact]
    public async Task GetAccountsForCustomerAsync_returns_ordered_dtos_only_for_owner()
    {
        //arrange:seed owner + 2 accounts + a foreign account we should filter out...
        var db = DbContextFactory.Create(nameof(GetAccountsForCustomerAsync_returns_ordered_dtos_only_for_owner));
        db.Customers.Add(new Customer { CustomerID = 1, Name = "n" });
        db.Accounts.AddRange(
            new Account { AccountNumber = 2002, CustomerID = 1, AccountType = "S", Balance = 10 },
            new Account { AccountNumber = 2001, CustomerID = 1, AccountType = "C", Balance = 20 },
            new Account { AccountNumber = 3001, CustomerID = 2, AccountType = "S", Balance = 999 } //not mine...
        );
        await db.SaveChangesAsync();

        var svc = new AccountService(db);

        //act:fetch list for customer 1...
        var rows = await svc.GetAccountsForCustomerAsync(1);

        //assert:only owner accounts, ordered ascending by number...
        rows.Select(a => a.AccountNumber).Should().Equal(2001, 2002);
        rows.Should().OnlyContain(a => a.CustomerID == 1);
    }

    [Fact]
    public async Task AccountExistsAsync_true_and_false()
    {
        //arrange:add one known account...
        var db = DbContextFactory.Create(nameof(AccountExistsAsync_true_and_false));
        db.Accounts.Add(new Account { AccountNumber = 5005, CustomerID = 9, AccountType = "S", Balance = 0 });
        await db.SaveChangesAsync();
        var svc = new AccountService(db);

        //act+assert:hit for existing then miss for random number...
        (await svc.AccountExistsAsync(5005)).Should().BeTrue();
        (await svc.AccountExistsAsync(1234)).Should().BeFalse();
    }
}
