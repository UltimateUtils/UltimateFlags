using Microsoft.EntityFrameworkCore;
using UltimateFlags.Abstraction.Entities;
using UltimateFlags.EF.Db.EntityTypeConfigurations;

namespace UltimateFlags.EF.Db;

/// <summary>
///     Base context for UltimateFlags. Derive your own context from it and give the derived constructor a
///     <c>DbContextOptions&lt;TDerived&gt;</c> parameter (not the non-generic <see cref="DbContextOptions" />):
///     <code>
///     public class MyFlagDbContext : FlagDbContext
///     {
///         public MyFlagDbContext(DbContextOptions&lt;MyFlagDbContext&gt; options) : base(options) { }
///     }
///     </code>
///     With the non-generic parameter, EF Core throws once the application registers another DbContext after it,
///     because the non-generic options then resolve to that other context's options.
/// </summary>
public class FlagDbContext : FlagDbContext<FlagDbContext>
{
    public FlagDbContext(DbContextOptions options)
        : base(options)
    {
    }
}

public class FlagDbContext<TContext> : DbContext
    where TContext : DbContext
{
    protected const string ConcurrencyToken = "ConcurrencyToken";

    public FlagDbContext(DbContextOptions options) : base(options)
    {
    }

    public DbSet<Flag> Flags => Set<Flag>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new FlagConfiguration());

        modelBuilder
            .Entity<Flag>()
            .Property(p => p.ConcurrencyToken)
            .IsConcurrencyToken();

        base.OnModelCreating(modelBuilder);
    }
}
