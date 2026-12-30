using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Authentication.Domain.Roles;

namespace Authentication.Persistence.Configurations.SqlServer.Mappings;

public class PermissionMapping : IEntityTypeConfiguration<Permission>
{
    public void Configure(EntityTypeBuilder<Permission> builder)
    {
        builder.ToTable("Permissions");
        builder.Property(p => p.Code).HasMaxLength(50);
        builder.Property(p => p.Description).HasMaxLength(150);
        builder.HasIndex(p => p.Code).IsUnique();
        builder.HasData(
            new { Id = 1, Code = "categories.view", Description = "Ver categorias" },
            new { Id = 2, Code = "categories.edit", Description = "Criar, editar e inativar categorias" },
            new { Id = 3, Code = "products.view", Description = "Ver produtos" },
            new { Id = 4, Code = "products.edit", Description = "Criar, editar e inativar produtos" },
            new { Id = 5, Code = "stock.view", Description = "Ver movimentações de estoque" },
            new { Id = 6, Code = "stock.edit", Description = "Movimentar estoque e definir o mínimo" });
    }
}
