using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MCBA.Infrastructure.Entities;

namespace MCBA.Infrastructure.Configurations;

//ef core config for billpay table...
public class BillPayConfig : IEntityTypeConfiguration<BillPay>
{
    public void Configure(EntityTypeBuilder<BillPay> e)
    {
        //pk is billpayid...
        e.HasKey(x => x.BillPayID);

        //link to account (no cascade delete so we don’t nuke payments accidentally)...
        e.HasOne(x => x.Account)
         .WithMany()
         .HasForeignKey(x => x.AccountNumber)
         .OnDelete(DeleteBehavior.Restrict);

        //link to payee (also restrict deletes)...
        e.HasOne(x => x.Payee)
         .WithMany(p => p.BillPays)
         .HasForeignKey(x => x.PayeeID)
         .OnDelete(DeleteBehavior.Restrict);

        //index on account+schedule for quick lookups...
        e.HasIndex(x => new { x.AccountNumber, x.ScheduleTimeUtc });

        //store status as char(1) with default 'P' (pending)...
        e.Property(x => x.Status).HasColumnType("char(1)").HasDefaultValue('P');

        //db-level validation rules...
        e.ToTable(t =>
        {
            //amount must be > 0...
            t.HasCheckConstraint("CK_BillPay_Amount_Positive", "[Amount] > 0");

            //period only 'O' (once) or 'M' (monthly)...
            t.HasCheckConstraint("CK_BillPay_Period_OM", "[Period] IN ('O','M')");

            //status must be one of these valid codes...
            t.HasCheckConstraint("CK_BillPay_Status_PFCS", "[Status] IN ('P','F','C','S','B')");
        });
    }
}
