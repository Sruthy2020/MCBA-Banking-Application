using System;
using FluentAssertions;
using MCBA.Web.ViewModel;
using Xunit;

public class BillPayCreateVmValidationTests
{
    [Fact]
    public void Has_reasonable_defaults()
    {
        //arrange...new vm with ctor defaults...
        var vm = new BillPayCreateVm();

        //assert...defaults are one-off + scheduled in the future-ish...
        vm.Period.Should().Be('O');
        vm.ScheduleLocal.Should().BeAfter(DateTime.Now.AddMinutes(-1));
    }
}
