using System;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using MCBA.Infrastructure.Entities;
using MCBA.Infrastructure.Models;
using MCBA.Tests.TestHelpers;
using MCBA.Web.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

public class TransactionServiceTests
{
    [Fact]
    public async Task DepositAsync_valid_increases_balance_and_adds_txn()
    {
        //arrange:simple deposit scenario...
        var db = DbContextFactory.Create(nameof(DepositAsync_valid_increases_balance_and_adds_txn));
        db.Customers.Add(new Customer { CustomerID = 1234, Name = "n" });
        db.Accounts.Add(new Account { AccountNumber = 4100, CustomerID = 1234, AccountType = "S", Balance = 100m });
        await db.SaveChangesAsync();

        var svc = new TransactionService(db);
        var req = new DepositRequest { CustomerID = 1234, AccountNumber = 4100, Amount = 25m, Comment = "test" };

        //act:deposit...
        var result = await svc.DepositAsync(req);

        //assert:balance + row written...
        result.NewBalance.Should().Be(125m);
        (await db.Transactions.CountAsync()).Should().Be(1);
        (await db.Transactions.SingleAsync()).TransactionType.Should().Be('D');
    }

    [Fact]
    public async Task WithdrawAsync_insufficient_savings_throws()
    {
        //arrange:savings can’t go below 0...
        var db = DbContextFactory.Create(nameof(WithdrawAsync_insufficient_savings_throws));
        db.Customers.Add(new Customer { CustomerID = 1234, Name = "n" });
        db.Accounts.Add(new Account { AccountNumber = 4100, CustomerID = 1234, AccountType = "S", Balance = 10m });
        await db.SaveChangesAsync();

        var svc = new TransactionService(db);
        var req = new WithdrawRequest { CustomerID = 1234, AccountNumber = 4100, Amount = 25m };

        //act+assert:throws with message...
        var act = async () => await svc.WithdrawAsync(req);
        (await Assert.ThrowsAsync<InvalidOperationException>(act)).Message.Should().Contain("Insufficient funds");
    }

    [Theory]
    [InlineData("S", 10, 15, false)] //savings: can’t dip below 0...
    [InlineData("C", 10, 460, true)] //checking: overdraft allowed to -500...
    public async Task Withdraw_minimum_rules(string type, decimal start, decimal take, bool ok)
    {
        //arrange:build requested account type state...
        var db = DbContextFactory.Create(nameof(Withdraw_minimum_rules) + type);
        db.Customers.Add(new Customer { CustomerID = 1, Name = "n" });
        db.Accounts.Add(new Account { AccountNumber = 1001, CustomerID = 1, AccountType = type, Balance = start });
        await db.SaveChangesAsync();

        var svc = new TransactionService(db);
        var req = new WithdrawRequest { CustomerID = 1, AccountNumber = 1001, Amount = take };

        //act/assert:branch on expected outcome...
        if (ok)
        {
            var res = await svc.WithdrawAsync(req);
            res.NewBalance.Should().Be(start - take);
        }
        else
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() => svc.WithdrawAsync(req));
        }
    }

    [Fact]
    public async Task Transfer_same_account_rejected()
    {
        //arrange:source==destination should blow up...
        var db = DbContextFactory.Create(nameof(Transfer_same_account_rejected));
        db.Customers.Add(new Customer { CustomerID = 1, Name = "n" });
        db.Accounts.Add(new Account { AccountNumber = 1001, CustomerID = 1, AccountType = "S", Balance = 100 });
        await db.SaveChangesAsync();
        var svc = new TransactionService(db);

        //act+assert:invalid request...
        await Assert.ThrowsAsync<InvalidOperationException>(() => svc.TransferAsync(new TransferRequest
        {
            CustomerID = 1,
            SourceAccountNumber = 1001,
            DestinationAccountNumber = 1001,
            Amount = 10
        }));
    }

    [Fact]
    public async Task Deposit_negative_throws()
    {
        //arrange:negative amount is invalid...
        var db = DbContextFactory.Create(nameof(Deposit_negative_throws));
        db.Customers.Add(new Customer { CustomerID = 1, Name = "n" });
        db.Accounts.Add(new Account { AccountNumber = 1001, CustomerID = 1, AccountType = "S", Balance = 0 });
        await db.SaveChangesAsync();

        var svc = new TransactionService(db);

        //act+assert:argument out of range thrown...
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            svc.DepositAsync(new DepositRequest { CustomerID = 1, AccountNumber = 1001, Amount = -1 }));
    }

    [Fact]
    public async Task Withdraw_negative_throws()
    {
        //arrange:negative withdrawal also invalid...
        var db = DbContextFactory.Create(nameof(Withdraw_negative_throws));
        db.Customers.Add(new Customer { CustomerID = 1, Name = "n" });
        db.Accounts.Add(new Account { AccountNumber = 1001, CustomerID = 1, AccountType = "S", Balance = 100 });
        await db.SaveChangesAsync();

        var svc = new TransactionService(db);

        //act+assert:argument out of range again...
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            svc.WithdrawAsync(new WithdrawRequest { CustomerID = 1, AccountNumber = 1001, Amount = -1 }));
    }

    [Fact]
    public async Task Withdraw_applies_fee_after_free_quota()
    {
        //arrange:two chargeables consumed so third adds fee row...
        var db = DbContextFactory.Create(nameof(Withdraw_applies_fee_after_free_quota));
        db.Customers.Add(new Customer { CustomerID = 1, Name = "n" });
        db.Accounts.Add(new Account { AccountNumber = 1001, CustomerID = 1, AccountType = "S", Balance = 100m });

        db.Transactions.AddRange(
            new Transaction { AccountNumber = 1001, TransactionType = 'W', Amount = 1, TransactionTimeUtc = DateTime.UtcNow.AddMinutes(-3) },
            new Transaction { AccountNumber = 1001, TransactionType = 'T', DestinationAccountNumber = 2002, Amount = 1, TransactionTimeUtc = DateTime.UtcNow.AddMinutes(-2) }
        );
        await db.SaveChangesAsync();

        var svc = new TransactionService(db);

        //act:withdraw triggers fee...
        var res = await svc.WithdrawAsync(new WithdrawRequest { CustomerID = 1, AccountNumber = 1001, Amount = 10m });

        //assert:new balance includes 0.01 fee and we have one 'S' row...
        res.NewBalance.Should().BeApproximately(100m - 10m - 0.01m, 0.0001m);
        (await db.Transactions.CountAsync(t => t.TransactionType == 'S')).Should().Be(1);

        //optional:ensure order is W then S...
        var txns = await db.Transactions.OrderBy(t => t.TransactionID).ToListAsync();
        txns[^2].TransactionType.Should().Be('W');
        txns[^1].TransactionType.Should().Be('S');
    }

    [Fact]
    public async Task Transfer_destination_missing_throws()
    {
        //arrange:destination account not found...
        var db = DbContextFactory.Create(nameof(Transfer_destination_missing_throws));
        db.Customers.Add(new Customer { CustomerID = 1, Name = "n" });
        db.Accounts.Add(new Account { AccountNumber = 1001, CustomerID = 1, AccountType = "S", Balance = 100 });
        await db.SaveChangesAsync();

        var svc = new TransactionService(db);

        //act+assert:blows up due to missing destination...
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            svc.TransferAsync(new TransferRequest { CustomerID = 1, SourceAccountNumber = 1001, DestinationAccountNumber = 9999, Amount = 5 }));
    }

    [Fact]
    public async Task Transfer_insufficient_due_to_min_balance_on_savings_throws()
    {
        //arrange:source savings would go below zero...
        var db = DbContextFactory.Create(nameof(Transfer_insufficient_due_to_min_balance_on_savings_throws));
        db.Customers.Add(new Customer { CustomerID = 1, Name = "n" });
        db.Accounts.AddRange(
            new Account { AccountNumber = 1001, CustomerID = 1, AccountType = "S", Balance = 5 },
            new Account { AccountNumber = 2001, CustomerID = 2, AccountType = "S", Balance = 0 }
        );
        await db.SaveChangesAsync();

        var svc = new TransactionService(db);

        //act+assert:blocked by min balance rule...
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            svc.TransferAsync(new TransferRequest { CustomerID = 1, SourceAccountNumber = 1001, DestinationAccountNumber = 2001, Amount = 10 }));
    }

    [Fact]
    public async Task Transfer_outgoing_fee_after_quota_and_incoming_free_mirrors()
    {
        //arrange:source has consumed quota; outgoing fee should apply but incoming free...
        var db = DbContextFactory.Create(nameof(Transfer_outgoing_fee_after_quota_and_incoming_free_mirrors));
        db.Customers.Add(new Customer { CustomerID = 1, Name = "n" });
        db.Accounts.AddRange(
            new Account { AccountNumber = 1001, CustomerID = 1, AccountType = "C", Balance = 100m },
            new Account { AccountNumber = 2002, CustomerID = 9, AccountType = "S", Balance = 0m }
        );

        db.Transactions.AddRange(
            new Transaction { AccountNumber = 1001, TransactionType = 'W', Amount = 1, TransactionTimeUtc = DateTime.UtcNow.AddMinutes(-5) },
            new Transaction { AccountNumber = 1001, TransactionType = 'T', DestinationAccountNumber = 3003, Amount = 1, TransactionTimeUtc = DateTime.UtcNow.AddMinutes(-4) }
        );
        await db.SaveChangesAsync();

        var svc = new TransactionService(db);

        //pre-count transfers to assert delta...
        var tBefore = await db.Transactions.CountAsync(t => t.TransactionType == 'T');

        //act:perform transfer with comment...
        var res = await svc.TransferAsync(new TransferRequest
        {
            CustomerID = 1,
            SourceAccountNumber = 1001,
            DestinationAccountNumber = 2002,
            Amount = 10m,
            Comment = "x"
        });

        //assert:source paid 0.05 fee, destination got full 10...
        res.Source.NewBalance.Should().BeApproximately(100m - 10m - 0.05m, 0.0001m);
        res.Destination.NewBalance.Should().Be(10m);

        //exactly two T rows added (outbound + inbound mirror)...
        var tAfter = await db.Transactions.CountAsync(t => t.TransactionType == 'T');
        (tAfter - tBefore).Should().Be(2);

        //one service-charge row for the source...
        (await db.Transactions.CountAsync(t => t.TransactionType == 'S')).Should().Be(1);
    }
}
