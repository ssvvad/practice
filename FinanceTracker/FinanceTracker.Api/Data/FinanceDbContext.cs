using FinanceTracker.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Api.Data;

public sealed class FinanceDbContext(DbContextOptions<FinanceDbContext> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<ExpenseItem> ExpenseItems => Set<ExpenseItem>();
    public DbSet<Transaction> Transactions => Set<Transaction>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Category>().ToTable(t => t.HasCheckConstraint("CK_Category_Budget", "MonthlyBudgetKopecks >= 0"));
        model.Entity<Category>().Property(x => x.Name).HasMaxLength(120).IsRequired();
        model.Entity<ExpenseItem>().Property(x => x.Name).HasMaxLength(120).IsRequired();
        model.Entity<ExpenseItem>().HasOne(x => x.Category).WithMany(x => x.ExpenseItems)
            .HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<Transaction>().ToTable(t => t.HasCheckConstraint("CK_Transaction_Amount", "AmountKopecks > 0 AND AmountKopecks <= 100000000"));
        model.Entity<Transaction>().Property(x => x.Comment).HasMaxLength(250).IsRequired();
        model.Entity<Transaction>().HasOne(x => x.ExpenseItem).WithMany(x => x.Transactions)
            .HasForeignKey(x => x.ExpenseItemId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<Transaction>().HasIndex(x => x.Date);
    }
}
