using Microsoft.EntityFrameworkCore;
using PromptVault.Api.Models;

namespace PromptVault.Api.Data;

/// <summary>
/// Prompt Vault 的 EF Core 資料庫內容類別。
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Snippet> Snippets => Set<Snippet>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Snippet>(entity =>
        {
            entity.ToTable("Snippets");
            entity.HasKey(s => s.Id);

            entity.Property(s => s.Title)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(s => s.Content)
                .IsRequired();

            entity.Property(s => s.Category)
                .IsRequired()
                .HasMaxLength(50);

            // 明確對應 PostgreSQL text[] 並給予空陣列預設值，避免資料表出現 null
            entity.Property(s => s.Tags)
                .HasColumnType("text[]")
                .HasDefaultValueSql("'{}'::text[]")
                .IsRequired();

            entity.Property(s => s.CopyCount)
                .HasDefaultValue(0);

            entity.Property(s => s.CreatedAt)
                .IsRequired();

            entity.Property(s => s.UpdatedAt)
                .IsRequired();

            // 建立常用排序與分類篩選索引
            entity.HasIndex(s => s.Category);
            entity.HasIndex(s => s.UpdatedAt);
        });
    }
}
