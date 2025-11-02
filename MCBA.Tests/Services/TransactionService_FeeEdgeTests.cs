using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using MCBA.Infrastructure.Entities;
using MCBA.Infrastructure.Models;
using MCBA.Tests.TestHelpers;
using MCBA.Web.Services;
using Xunit;

public class TransactionService_FeeEdgeTests
{
    [Fact]
    public async Task Third_chargeable_operation_adds_service_txn()
    {
        //arrange:two prior chargeables so next one should incur fee...
        var db=DbContextFactory.Create(nameof(Third_chargeable_operation_adds_service_txn));
        db.Customers.Add(new Customer{CustomerID=1,Name="n"});
        db.Accounts.Add(new Account{AccountNumber=1001,CustomerID=1,AccountType="S",Balance=1000m});
        db.Transactions.Add(new Transaction{AccountNumber=1001,TransactionType='W',Amount=10,TransactionTimeUtc=System.DateTime.UtcNow.AddMinutes(-3)});
        db.Transactions.Add(new Transaction{AccountNumber=1001,TransactionType='T',DestinationAccountNumber=2002,Amount=10,TransactionTimeUtc=System.DateTime.UtcNow.AddMinutes(-2)});
        await db.SaveChangesAsync();
        var svc=new TransactionService(db);

        //act:perform another chargeable op (withdraw)...
        var r=await svc.WithdrawAsync(new WithdrawRequest{CustomerID=1,AccountNumber=1001,Amount=5m});

        //assert:we expect a 'W' plus trailing 'S' fee entry...
        var types=db.Transactions.OrderBy(t=>t.TransactionID).Select(t=>t.TransactionType).ToList();
        types.Should().Contain(new[]{'W','S'});
    }
}
