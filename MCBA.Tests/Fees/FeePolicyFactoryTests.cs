using FluentAssertions;
using MCBA.Web.Fees;
using Xunit;

public class FeePolicyFactoryTests
{
    [Fact]
    public void Policies_have_expected_fees_and_consumption_flags()
    {
        //deposit should be free and not consume the monthly free quota...
        FeePolicyFactory.ForDeposit().CalculateFee(123).Should().Be(0m);
        FeePolicyFactory.ForDeposit().ConsumesFreeTransaction.Should().BeFalse();

        //withdraw should be 1c per $100 and consume the free quota...
        FeePolicyFactory.ForWithdraw().CalculateFee(100).Should().Be(0.01m);
        FeePolicyFactory.ForWithdraw().ConsumesFreeTransaction.Should().BeTrue();

        //incoming transfer should be free and not consume the free quota...
        FeePolicyFactory.ForTransferIncoming().CalculateFee(100).Should().Be(0m);
        FeePolicyFactory.ForTransferIncoming().ConsumesFreeTransaction.Should().BeFalse();

        //outgoing transfer has a fee and should consume the free quota...
        FeePolicyFactory.ForTransferOutgoing().CalculateFee(100).Should().Be(0.05m);
        FeePolicyFactory.ForTransferOutgoing().ConsumesFreeTransaction.Should().BeTrue();
    }
}
