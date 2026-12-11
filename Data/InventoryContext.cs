using InventoryMvcApp.Models;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Data;

public class InventoryContext(DbContextOptions<InventoryContext> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Equipment> Equipments => Set<Equipment>();
    public DbSet<Borrower> Borrowers => Set<Borrower>();
    public DbSet<BorrowRecord> BorrowRecords => Set<BorrowRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Equipment>().HasIndex(e => e.AssetTag).IsUnique();
        modelBuilder.Entity<Borrower>().HasIndex(b => b.IdNumber).IsUnique();
        modelBuilder.Entity<Category>()
            .HasMany(c => c.Equipments)
            .WithOne(e => e.Category)
            .HasForeignKey(e => e.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<BorrowRecord>()
            .HasOne(r => r.Borrower)
            .WithMany(b => b.BorrowRecords)
            .HasForeignKey(r => r.BorrowerId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<BorrowRecord>()
            .HasOne(r => r.Equipment)
            .WithMany(e => e.BorrowRecords)
            .HasForeignKey(r => r.EquipmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
