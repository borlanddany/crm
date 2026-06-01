using CRM.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CRM.Persistence;

public class AppDbContext : DbContext
{
#pragma warning disable IL2026, IL3050
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
#pragma warning restore IL2026, IL3050

    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Department
        modelBuilder.Entity<Department>(e =>
        {
            e.ToTable("departments");
            e.HasKey(d => d.Id);
            e.Property(d => d.Name).HasMaxLength(100).IsRequired();
        });

        // Client
        modelBuilder.Entity<Client>(e =>
        {
            e.ToTable("clients");
            e.HasKey(c => c.Id);
            e.Property(c => c.Name).HasMaxLength(200).IsRequired();
            e.Property(c => c.Email).HasMaxLength(255).IsRequired();
            e.Property(c => c.Phone).HasMaxLength(50);
            e.Property(c => c.Company).HasMaxLength(200);
            e.HasOne(c => c.Department)
             .WithMany(d => d.Clients)
             .HasForeignKey(c => c.DepartmentId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // Product
        modelBuilder.Entity<Product>(e =>
        {
            e.ToTable("products");
            e.HasKey(p => p.Id);
            e.Property(p => p.Name).HasMaxLength(200).IsRequired();
            e.Property(p => p.Sku).HasMaxLength(100).IsRequired();
            e.HasIndex(p => p.Sku).IsUnique();
            e.HasOne(p => p.OwnerClient)
             .WithMany(c => c.Products)
             .HasForeignKey(p => p.OwnerClientId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // Employee
        modelBuilder.Entity<Employee>(e =>
        {
            e.ToTable("employees");
            e.HasKey(emp => emp.Id);
            e.Property(emp => emp.Name).HasMaxLength(200).IsRequired();
            e.Property(emp => emp.Email).HasMaxLength(255).IsRequired();
            e.Property(emp => emp.Role).HasMaxLength(100).IsRequired();
            e.HasOne(emp => emp.Department)
             .WithMany(d => d.Employees)
             .HasForeignKey(emp => emp.DepartmentId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // SupportTicket
        modelBuilder.Entity<SupportTicket>(e =>
        {
            e.ToTable("support_tickets");
            e.HasKey(t => t.Id);
            e.Property(t => t.Subject).HasMaxLength(500).IsRequired();
            e.Property(t => t.Description).HasMaxLength(4000).IsRequired();
            e.Property(t => t.Status).HasConversion<int>();
            e.HasOne(t => t.Client)
             .WithMany(c => c.SupportTickets)
             .HasForeignKey(t => t.ClientId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(t => t.Product)
             .WithMany(p => p.SupportTickets)
             .HasForeignKey(t => t.ProductId)
             .OnDelete(DeleteBehavior.SetNull)
             .IsRequired(false);
            e.HasOne(t => t.AssignedToEmployee)
             .WithMany(emp => emp.AssignedTickets)
             .HasForeignKey(t => t.AssignedToEmployeeId)
             .OnDelete(DeleteBehavior.SetNull)
             .IsRequired(false);
        });
    }
}
