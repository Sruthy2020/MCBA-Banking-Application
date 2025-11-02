using System;
using System.Linq;
using FluentAssertions;
using MCBA.Infrastructure.Entities;
using MCBA.Infrastructure.Mapping;
using MCBA.Infrastructure.Models;
using Xunit;

public class DomainMappingTests
{
    [Fact]
    public void Account_entity_to_dto_maps_fields_and_transactions()
    {
        //arrange...entity with one transaction...
        var e = new Account {
            AccountNumber = 1234, AccountType = "S", Balance = 10m, CustomerID = 9999,
            Transactions = { new Transaction { TransactionID = 1, TransactionType='D', AccountNumber=1234, Amount=10m, TransactionTimeUtc=DateTime.UtcNow } }
        };

        //act...convert to dto...
        var d = e.ToDto();

        //assert...scalar fields + nested transactions mapped...
        d.AccountNumber.Should().Be(1234);
        d.AccountType.Should().Be(AccountType.Savings);
        d.Balance.Should().Be(10m);
        d.CustomerID.Should().Be(9999);
        d.Transactions.Should().HaveCount(1);
    }

    [Theory]
    [InlineData("S", AccountType.Savings)]
    [InlineData("C", AccountType.Checking)]
    public void Account_dto_to_entity_maps_type_code(string code, AccountType enumVal)
    {
        //arrange...dto with target enum...
        var d = new AccountDto { AccountNumber=1234, AccountType=enumVal, Balance=1m, CustomerID=1000 };

        //act...map to ef entity...
        var e = d.ToEntity();

        //assert...enum converted to single-letter code...
        e.AccountType.Should().Be(code);
    }

    [Fact]
    public void Unknown_account_type_code_throws()
    {
        //arrange...unsupported account type...
        var e = new Account { AccountNumber=1, AccountType="X", Balance=0, CustomerID=1 };

        //act...calling ToDto should raise...
        Action act = () => e.ToDto();

        //assert...boom for invalid code...
        act.Should().Throw<ArgumentOutOfRangeException>();
    }
}
