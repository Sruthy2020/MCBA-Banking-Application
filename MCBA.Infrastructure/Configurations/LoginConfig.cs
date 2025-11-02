using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MCBA.Infrastructure.Entities;

namespace MCBA.Infrastructure.Configurations;

//ef core config for login entity...
public class LoginConfig : IEntityTypeConfiguration<Login>
{
    public void Configure(EntityTypeBuilder<Login> e)
    {
        //primary key is the login id (string)...
        e.HasKey(x => x.LoginID);

        //table-level constraint: login id must be exactly 8 digits...
        e.ToTable(t =>
        {
            t.HasCheckConstraint(
                "CK_Login_LoginID_8digits",
                "LEN([LoginID]) = 8 AND [LoginID] NOT LIKE '%[^0-9]%'"
            );
        });
    }
}
