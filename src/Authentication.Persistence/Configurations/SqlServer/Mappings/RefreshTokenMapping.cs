using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Authentication.Domain.Sessions;
using Authentication.Domain.Users;

namespace Authentication.Persistence.Configurations.SqlServer.Mappings;

public class RefreshTokenMapping : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshTokens");
        builder.Property(t => t.TokenHash).HasMaxLength(64);
        builder.HasIndex(t => t.TokenHash).IsUnique();
        // Impede que duas renovações simultâneas usem o mesmo token.
        builder.Property(t => t.RevokedAt).IsConcurrencyToken();
        builder.HasOne<User>().WithMany().HasForeignKey(t => t.UserId);
    }
}
