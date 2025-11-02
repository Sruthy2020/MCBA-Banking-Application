using Microsoft.EntityFrameworkCore;
using MCBA.Infrastructure.Entities;

namespace MCBA.Infrastructure;

//ef core dbcontext for the mcba app...
public class MCBADbContext : DbContext
{
    public MCBADbContext(DbContextOptions<MCBADbContext> options) : base(options) {}

    //tables as dbsets (convention based names)...
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Login> Logins => Set<Login>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<Payee> Payees => Set<Payee>();
    public DbSet<BillPay> BillPays => Set<BillPay>();

    //apply all entitytypeconfiguration<> classes from this assembly...
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MCBADbContext).Assembly);
    }
}
