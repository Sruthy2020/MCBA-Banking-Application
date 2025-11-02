using System.Threading.Tasks;
using FluentAssertions;
using MCBA.Web.Services;
using MCBA.Infrastructure.Entities;
using MCBA.Tests.TestHelpers;
using MCBA.Web.Security;
using Xunit;

public class LoginServiceTests
{
    [Fact]
    public async Task LoginAsync_valid_returns_customer_dto()
    {
        //arrange:add matching login row with hashed password...
        var db = DbContextFactory.Create(nameof(LoginAsync_valid_returns_customer_dto));
        db.Customers.Add(new Customer{ CustomerID=1234, Name="Ada" });
        db.Logins.Add(new Login{ LoginID="00001234", CustomerID=1234, PasswordHash=MCBA.Web.Security.PasswordHelper.Hash("p@ss") });
        await db.SaveChangesAsync();

        var svc = new LoginService(db);

        //act:attempt login...
        var dto = await svc.LoginAsync("00001234","p@ss");

        //assert:success and name matches...
        dto.Should().NotBeNull();
        dto!.Name.Should().Be("Ada");
    }

    [Fact]
    public async Task LoginAsync_invalid_loginId_returns_null()
    {
        //arrange:empty db so id won’t match...
        var db = DbContextFactory.Create(nameof(LoginAsync_invalid_loginId_returns_null));
        var svc = new LoginService(db);

        //act+assert:null for unknown id...
        var res = await svc.LoginAsync("nope", "pw");
        res.Should().BeNull();
    }

    [Fact]
    public async Task LoginAsync_bad_password_returns_null()
    {
        //arrange:valid id but wrong password...
        var db = DbContextFactory.Create(nameof(LoginAsync_bad_password_returns_null));
        db.Customers.Add(new Customer { CustomerID = 7, Name = "n" });
        db.Logins.Add(new Login
        {
            LoginID = "00000007",
            CustomerID = 7,
            PasswordHash = PasswordHelper.Hash("correct")
        });
        await db.SaveChangesAsync();

        var svc = new LoginService(db);

        //act+assert:bad password rejected...
        var res = await svc.LoginAsync("00000007", "wrong");
        res.Should().BeNull();
    }
}
