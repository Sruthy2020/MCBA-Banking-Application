using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MCBA.Infrastructure.Entities;

namespace MCBA.Infrastructure.Configurations;

//ef core config for payee entity...
public class PayeeConfig : IEntityTypeConfiguration<Payee>
{
    public void Configure(EntityTypeBuilder<Payee> e)
    {
        //pk is payeeid...
        e.HasKey(x => x.PayeeID);

        //table-level constraints to keep data clean...
        e.ToTable(t =>
        {
            //state must be 2-3 uppercase letters (e.g., VIC, NSW)...
            t.HasCheckConstraint("CK_Payee_State",
                "LEN([State]) IN (2,3) AND [State] NOT LIKE '%[^A-Z]%'");

            //postcode must be exactly 4 digits...
            t.HasCheckConstraint("CK_Payee_Postcode",
                "LEN([Postcode]) = 4 AND [Postcode] NOT LIKE '%[^0-9]%'");

            //phone must match (0X) XXXX XXXX format with spaces...
            t.HasCheckConstraint("CK_Payee_Phone",
                "LTRIM(RTRIM([Phone])) LIKE '(0[0-9]) [0-9][0-9][0-9][0-9] [0-9][0-9][0-9][0-9]'");
        });
    }
}
