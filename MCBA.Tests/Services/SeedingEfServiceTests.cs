using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using MCBA.Infrastructure.Seeding;
using MCBA.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Xunit;

public class SeedingEfServiceTests
{
    [Fact]
    public async Task SeedIfEmpty_adds_customers_accounts_logins()
    {
        //arrange:fake http returns one tiny customer payload...
        var db=DbContextFactory.Create(nameof(SeedIfEmpty_adds_customers_accounts_logins));
        var json="""[{"CustomerID":2100,"Name":"Test","Accounts":[{"AccountNumber":4100,"AccountType":"S","CustomerID":2100,"Transactions":[{"Amount":100,"Comment":"Opening balance","TransactionTimeUtc":"2025-02-01T10:00:00Z"}]}],"Login":{"LoginID":"12345678","PasswordHash":"Rfc2898DeriveBytes$50000$MrW2CQoJvjPMlynGLkGFrg==$x8iV0TiDbEXndl0Fg8V3Rw91j5f5nztWK1zu7eQa0EE="}}]""";
        var handler=new FakeHttpMessageHandler((req,ct)=>Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(json)}));
        var httpFactory=new HttpClientFactoryStub(new HttpClient(handler));
        var logger=Microsoft.Extensions.Logging.Abstractions.NullLogger<SeedingEfService>.Instance;
        var svc=new SeedingEfService(db,httpFactory,logger);

        //act:run seeding...
        await svc.SeedIfEmptyAsync();

        //assert:all four tables got something...
        (await db.Customers.CountAsync()).Should().Be(1);
        (await db.Accounts.CountAsync()).Should().Be(1);
        (await db.Logins.CountAsync()).Should().Be(1);
        (await db.Transactions.CountAsync()).Should().Be(1);
    }

    //tiny IHttpClientFactory stub for tests...
    private sealed class HttpClientFactoryStub:IHttpClientFactory
    {
        private readonly HttpClient _client;
        public HttpClientFactoryStub(HttpClient c)=>_client=c;
        public HttpClient CreateClient(string name)=>_client;
    }
}
