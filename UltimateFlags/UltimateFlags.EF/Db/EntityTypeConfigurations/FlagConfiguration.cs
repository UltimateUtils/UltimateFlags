using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UltimateFlags.Abstraction.Entities;

namespace UltimateFlags.EF.Db.EntityTypeConfigurations;

public class FlagConfiguration : IEntityTypeConfiguration<Flag>
{
    public void Configure(EntityTypeBuilder<Flag> flagEntity)
    {
        // todo - Validate characters in Name
        flagEntity.HasIndex(flag => flag.Name);
        flagEntity.HasIndex(flag => flag.IsOn);
        flagEntity.HasIndex(flag => flag.CreatedAt);
        flagEntity.HasIndex(flag => flag.UpdatedAt);
        flagEntity.HasIndex(flag => flag.DeletedAt);
        flagEntity.HasIndex(flag => new { flag.ParentId, flag.Name }).IsUnique();

        // Key is "<parent key>.<name>", so a unique Key also enforces (ParentId, Name) uniqueness for root flags,
        // whose NULL ParentId the index above does not constrain on most providers. It also serves IsOn lookups.
        flagEntity.HasIndex(flag => flag.Key).IsUnique();
        flagEntity.HasQueryFilter(flag => flag.DeletedAt == null);
    }
}
