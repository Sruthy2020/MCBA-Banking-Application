using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MCBA.Infrastructure.Entities;

namespace MCBA.Infrastructure.Configurations;

//ef core config for the account entity...
public class AccountConfig : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> e)
    {
        //primary key is the account number...
        e.HasKey(x => x.AccountNumber);

        //numbers come from the app (no identity/autogen in db)...
        e.Property(x => x.AccountNumber).ValueGeneratedNever();

        //table-level constraints...
        e.ToTable(t =>
        {
            //enforce only checking 'C' or savings 'S' at the db level...
            t.HasCheckConstraint("CK_Account_AccountType_CS", "[AccountType] IN ('C','S')");
        });
    }
}
