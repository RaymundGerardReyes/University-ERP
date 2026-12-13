namespace Library.Infrastructure.Persistence;

using Library.Domain.Aggregates;
using Microsoft.EntityFrameworkCore;

public sealed class LibraryDbContext : DbContext
{
    public LibraryDbContext(DbContextOptions<LibraryDbContext> options)
        : base(options)
    {
    }

    public DbSet<CatalogItem> CatalogItems => Set<CatalogItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("library");

        modelBuilder.Entity<CatalogItem>(entity =>
        {
            entity.ToTable("CatalogItems");
            entity.HasKey(i => i.Id);
            entity.Property(i => i.Title).IsRequired().HasMaxLength(256);
            entity.Property(i => i.Author).IsRequired().HasMaxLength(200);
            entity.Property(i => i.Isbn).IsRequired().HasMaxLength(50);
            entity.Property(i => i.ItemType).IsRequired().HasMaxLength(50);
        });

        base.OnModelCreating(modelBuilder);
    }
}
