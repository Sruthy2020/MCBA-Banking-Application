using FluentAssertions;
using MCBA.Web.ViewModel;
using Xunit;

public class StatementTransactionRowTests
{
    [Theory]
    [InlineData('D', "Deposit")]
    [InlineData('W', "Withdraw")]
    [InlineData('T', "Transfer")]
    [InlineData('S', "Service")]
    [InlineData('X', "Other")]
    public void TransactionTypeName_maps_labels(char type, string expected)
    {
        //arrange...row with simple type code...
        var row = new StatementVm.TransactionRow { TransactionType = type };

        //assert...display label matches our mapping...
        row.TransactionTypeName.Should().Be(expected);
    }
}
