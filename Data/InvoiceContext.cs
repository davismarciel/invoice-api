using Microsoft.EntityFrameworkCore;
using invoice-api.Models;

namespace invoice-api.Data
{
    public class InvoiceContext : DbContext
    {
        public InvoiceContext(DbContextOptions<InvoiceContext> options) : base(options)
        {
        }

        public DbSet<Invoice> Invoices { get; set; }
        public DbSet<InvoiceItem> InvoiceItems { get; set; }
        public DbSet<SagaStep> SagaSteps { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

     
            modelBuilder.Entity<Invoice>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Number).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Status).IsRequired();
                entity.Property(e => e.CreationDate).IsRequired();
                entity.Property(e => e.FailureReason).HasMaxLength(500);
                
                entity.HasIndex(e => e.Number).IsUnique();
            });

            modelBuilder.Entity<InvoiceItem>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.ProductId).IsRequired();
                entity.Property(e => e.ProductName).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Quantity).IsRequired().HasPrecision(18, 3);
                entity.Property(e => e.UnitPrice).IsRequired().HasPrecision(18, 2);
                
                entity.HasOne(e => e.Invoice)
                      .WithMany(e => e.Items)
                      .HasForeignKey(e => e.InvoiceId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<SagaStep>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.InvoiceId).IsRequired();
                entity.Property(e => e.StepName).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Status).IsRequired();
                entity.Property(e => e.CreatedAt).IsRequired();
                entity.Property(e => e.ErrorMessage).HasMaxLength(500);
                entity.Property(e => e.Data).HasMaxLength(1000);
                
                entity.HasOne(e => e.Invoice)
                      .WithMany()
                      .HasForeignKey(e => e.InvoiceId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

        }
    }
}
