using MCBA.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics; //silence in-memory "no transactions" warnings...

public static class DbContextFactory
{
    //helper to spin up isolated in-memory contexts for each test...
    public static MCBADbContext Create(string name)
    {
        var opt = new DbContextOptionsBuilder<MCBADbContext>()
            .UseInMemoryDatabase(name)
            .EnableSensitiveDataLogging()
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)) //ignore bogus tx warning...
            .Options;

        return new MCBADbContext(opt);
    }
}
