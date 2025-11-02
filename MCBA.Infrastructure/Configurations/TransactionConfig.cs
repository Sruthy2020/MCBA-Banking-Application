using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MCBA.Infrastructure.Entities;

namespace MCBA.Infrastructure.Configurations;

//ef core config for the transaction entity...
public class TransactionConfig : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> e)
    {
        //pk is transactionid...
        e.HasKey(x => x.TransactionID);

        //handy indexes for queries by time and by account+time...
        e.HasIndex(x => x.TransactionTimeUtc);
        e.HasIndex(x => new { x.AccountNumber, x.TransactionTimeUtc });

        //main account link (restrict deletes so history stays intact)...
        e.HasOne(x => x.Account)
         .WithMany(a => a.Transactions)
         .HasForeignKey(x => x.AccountNumber)
         .OnDelete(DeleteBehavior.Restrict);

        //optional destination account (also restrict delete)...
        e.HasOne(x => x.DestinationAccount)
         .WithMany()
         .HasForeignKey(x => x.DestinationAccountNumber)
         .OnDelete(DeleteBehavior.Restrict);

        //table-level sanity checks...
        e.ToTable(t =>
        {
            //amounts must be positive (direction handled by type/semantics)...
            t.HasCheckConstraint("CK_Transaction_Amount_Positive", "[Amount] > 0");

            //only allow known transaction type codes...
            t.HasCheckConstraint("CK_Transaction_Type", "[TransactionType] IN ('D','W','T','S','B')");
        });
    }
}
