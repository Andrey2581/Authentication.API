using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Authentication.Domain.AccessLogs;

namespace Authentication.Persistence.Configurations.SqlServer.Mappings;

public class AccessLogMapping : IEntityTypeConfiguration<AccessLog>
{
    public void Configure(EntityTypeBuilder<AccessLog> builder)
    {
        builder.ToTable("AccessLogs");
        builder.Property(l => l.Event).HasConversion<string>().HasMaxLength(20);
        builder.Property(l => l.IpAddress).HasMaxLength(AccessLog.IpAddressMaxLength);
        builder.Property(l => l.UserAgent).HasMaxLength(AccessLog.UserAgentMaxLength);
        builder.HasOne(l => l.User).WithMany().HasForeignKey(l => l.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}
