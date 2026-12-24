using Microsoft.EntityFrameworkCore;
using SOA.ReportService.Models;

namespace SOA.ReportService.Data
{
    public class ReportDbContext : DbContext
    {
        public ReportDbContext(DbContextOptions<ReportDbContext> options)
            : base(options)
        {
        }

        public DbSet<OrderReport> OrderReports => Set<OrderReport>();

        public DbSet<ProductReport> ProductReports => Set<ProductReport>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<OrderReport>(entity =>
            {
                entity.ToTable("orders_reports");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).HasColumnName("id");
                entity.Property(e => e.OrderId).HasColumnName("order_id");
                entity.Property(e => e.TotalRevenue).HasColumnName("total_revenue").HasColumnType("decimal(18,2)");
                entity.Property(e => e.TotalCost).HasColumnName("total_cost").HasColumnType("decimal(18,2)");
                entity.Property(e => e.TotalProfit).HasColumnName("total_profit").HasColumnType("decimal(18,2)");

                entity.HasMany(e => e.ProductReports)
                    .WithOne(p => p.OrderReport)
                    .HasForeignKey(p => p.OrderReportId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<ProductReport>(entity =>
            {
                entity.ToTable("product_reports");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).HasColumnName("id");
                entity.Property(e => e.OrderReportId).HasColumnName("order_report_id");
                entity.Property(e => e.ProductId).HasColumnName("product_id");
                entity.Property(e => e.TotalSold).HasColumnName("total_sold");
                entity.Property(e => e.Revenue).HasColumnName("revenue").HasColumnType("decimal(18,2)");
                entity.Property(e => e.Cost).HasColumnName("cost").HasColumnType("decimal(18,2)");
                entity.Property(e => e.Profit).HasColumnName("profit").HasColumnType("decimal(18,2)");
            });
        }
    }
}
