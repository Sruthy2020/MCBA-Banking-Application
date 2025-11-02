using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using MCBA.AdminApi.Repositories;
using MCBA.Infrastructure.Entities;
using MCBA.Tests.TestHelpers;
using Xunit;

public class PayeeRepositoryTests
{
    //postcode filter should behave like substring contains...
    [Fact]
    public async Task GetAllAsync_filters_by_postcode_contains()
    {
        //arrange...two rows with different postcodes...
        var db = DbContextFactory.Create(nameof(GetAllAsync_filters_by_postcode_contains));
        db.Payees.AddRange(
            new Payee { Name = "A", Postcode = "3000" },
            new Payee { Name = "B", Postcode = "3123" }
        );
        await db.SaveChangesAsync();
        var repo = new PayeeRepository(db);

        //act...search for "31"...
        var rows = await repo.GetAllAsync("31");

        //assert...only B should match...
        rows.Should().ContainSingle(r => r.Name == "B");
    }

    //no filter returns all, ordered by Name ascending...
    [Fact]
    public async Task GetAllAsync_no_filter_returns_all_sorted_by_name()
    {
        //arrange...unsorted names...
        var db = DbContextFactory.Create(nameof(GetAllAsync_no_filter_returns_all_sorted_by_name));
        db.Payees.AddRange(
            new Payee { Name = "Charlie", Postcode = "4000" },
            new Payee { Name = "Alice",   Postcode = "3000" },
            new Payee { Name = "Bob",     Postcode = "2000" }
        );
        await db.SaveChangesAsync();
        var repo = new PayeeRepository(db);

        //act...pull all...
        var rows = await repo.GetAllAsync(null);

        //assert...alphabetical order + count...
        rows.Select(r => r.Name).Should().ContainInOrder("Alice", "Bob", "Charlie");
        rows.Should().HaveCount(3);
    }

    //contains match can hit multiple rows...
    [Fact]
    public async Task GetAllAsync_filters_by_postcode_contains_multiple_matches()
    {
        //arrange..."31" appears in two postcodes...
        var db = DbContextFactory.Create(nameof(GetAllAsync_filters_by_postcode_contains_multiple_matches));
        db.Payees.AddRange(
            new Payee { Name = "A", Postcode = "3123" },
            new Payee { Name = "B", Postcode = "1312" },
            new Payee { Name = "C", Postcode = "9999" }
        );
        await db.SaveChangesAsync();
        var repo = new PayeeRepository(db);

        //act...query "31"...
        var rows = await repo.GetAllAsync("31");

        //assert...A + B returned (order by name)...
        rows.Select(r => r.Name).Should().BeEquivalentTo(new[] { "A", "B" });
    }

    //lookup by id returns either entity or null...
    [Fact]
    public async Task GetByIdAsync_found_and_missing()
    {
        //arrange...seed a target id...
        var db = DbContextFactory.Create(nameof(GetByIdAsync_found_and_missing));
        db.Payees.Add(new Payee { PayeeID = 7, Name = "Zed", Postcode = "7000" });
        await db.SaveChangesAsync();
        var repo = new PayeeRepository(db);

        //act...get 7 and 8...
        var found   = await repo.GetByIdAsync(7);
        var missing = await repo.GetByIdAsync(8);

        //assert...7 exists, 8 doesn't...
        found.Should().NotBeNull();
        found!.Name.Should().Be("Zed");
        missing.Should().BeNull();
    }

    //UpdateAsync should persist property changes...
    [Fact]
    public async Task UpdateAsync_persists_changes()
    {
        //arrange...seed then modify tracked entity...
        var db = DbContextFactory.Create(nameof(UpdateAsync_persists_changes));
        db.Payees.Add(new Payee { PayeeID = 1, Name = "Old", Postcode = "1111", Phone = "(03) 1111 1111" });
        await db.SaveChangesAsync();
        var repo = new PayeeRepository(db);

        var entity = await repo.GetByIdAsync(1);
        entity!.Name = "New";
        entity.Phone = "(03) 2222 2222";

        //act...save via repo...
        await repo.UpdateAsync(entity);

        //assert...reloaded shows new values...
        var reloaded = await repo.GetByIdAsync(1);
        reloaded!.Name.Should().Be("New");
        reloaded.Phone.Should().Be("(03) 2222 2222");
    }

}
