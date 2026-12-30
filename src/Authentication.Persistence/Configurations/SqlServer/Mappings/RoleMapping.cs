using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Authentication.Domain.Roles;

namespace Authentication.Persistence.Configurations.SqlServer.Mappings;

public class RoleMapping : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("Roles");
        builder.Property(r => r.Name).HasMaxLength(Role.NameMaxLength);
        builder.HasIndex(r => r.Name).IsUnique();
        builder.HasMany(r => r.Permissions).WithMany().UsingEntity("RolePermissions");
        builder.HasData(new { Id = Role.AdministratorId, Name = "Administrador", IsAdministrator = true });
    }
}
