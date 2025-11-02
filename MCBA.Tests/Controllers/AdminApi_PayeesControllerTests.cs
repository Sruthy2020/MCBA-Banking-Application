using System.Threading.Tasks;
using FluentAssertions;
using MCBA.AdminApi.Controllers;
using MCBA.AdminApi.Repositories;
using MCBA.Infrastructure.Entities;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

public class AdminApi_PayeesControllerTests
{
    [Fact]
    public async Task GetById_returns_404_when_missing()
    {
        //arrange...mock returns null so controller should 404...
        var repo = new Mock<IPayeeRepository>();
        repo.Setup(r => r.GetByIdAsync(9)).ReturnsAsync((Payee?)null);
        var ctl = new PayeesController(repo.Object);

        //act...ask for a missing id...
        var res = await ctl.GetById(9);

        //assert...should be not found...
        res.Result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task Update_not_found_returns_404()
    {
        //arrange...no row for id=7...
        var repo = new Mock<IPayeeRepository>();
        repo.Setup(r => r.GetByIdAsync(7)).ReturnsAsync((Payee?)null);
        var ctl = new PayeesController(repo.Object);

        //act...try updating a missing payee...
        var res = await ctl.Update(7, new PayeesController.UpdatePayeeDto { Name = "X" });

        //assert...controller returns 404...
        res.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task Update_maps_fields_and_returns_NoContent()
    {
        //arrange...seed an existing payee entity...
        var payee = new Payee { PayeeID = 5, Name = "Old", Address="A", City="C", State="VIC", Postcode="3000", Phone="(03) 1234 5678" };
        var repo = new Mock<IPayeeRepository>();
        repo.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(payee);
        var ctl = new PayeesController(repo.Object);

        //arrange...payload has whitespace the action should trim...
        var dto = new PayeesController.UpdatePayeeDto
        {
            Name = " New Name ",
            Address = " New Addr ",
            City = " New City ",
            State = " NSW ",
            Postcode = " 2000 ",
            Phone = " (02) 8123 4567 "
        };

        //act...send the update...
        var res = await ctl.Update(5, dto);

        //assert...204 no content and entity fields updated+trimmed...
        res.Should().BeOfType<NoContentResult>();
        payee.Name.Should().Be("New Name");
        payee.Address.Should().Be("New Addr");
        payee.City.Should().Be("New City");
        payee.State.Should().Be("NSW");
        payee.Postcode.Should().Be("2000");
        payee.Phone.Should().Be("(02) 8123 4567");

        //assert...repo update called once on same payee id...
        repo.Verify(r => r.UpdateAsync(It.Is<Payee>(p => p.PayeeID == 5)), Times.Once);
    }
}
