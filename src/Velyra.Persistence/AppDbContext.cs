using Microsoft.EntityFrameworkCore;
using Velyra.Domain.Entities;

namespace Velyra.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Aluno> Alunos { get; set; } = null!;
    public DbSet<Plano> Planos { get; set; } = null!;
    public DbSet<Pagamento> Pagamentos { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        // Exemplo de configuração adicional Fluent API (se necessário no futuro)
        modelBuilder.Entity<Aluno>()
            .HasOne(a => a.Plano)
            .WithMany()
            .HasForeignKey(a => a.PlanoId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Aluno>()
            .Property(a => a.TenantId)
            .IsRequired();

        modelBuilder.Entity<Aluno>()
            .HasIndex(a => new { a.TenantId, a.CPF })
            .IsUnique();

        modelBuilder.Entity<Aluno>()
            .Property(a => a.Nome)
            .HasMaxLength(150)
            .IsRequired();

        modelBuilder.Entity<Aluno>()
            .Property(a => a.Email)
            .HasMaxLength(150)
            .IsRequired();

        modelBuilder.Entity<Aluno>()
            .Property(a => a.CPF)
            .HasMaxLength(11)
            .IsRequired();

        modelBuilder.Entity<Plano>()
            .Property(p => p.TenantId)
            .IsRequired();

        modelBuilder.Entity<Plano>()
            .Property(p => p.Nome)
            .HasMaxLength(100)
            .IsRequired();

        modelBuilder.Entity<Plano>()
            .Property(p => p.Valor)
            .HasColumnType("decimal(18,2)")
            .IsRequired();

        modelBuilder.Entity<Pagamento>()
            .Property(p => p.Valor)
            .HasColumnType("decimal(18,2)")
            .IsRequired();

        modelBuilder.Entity<Pagamento>()
            .Property(p => p.Status)
            .HasMaxLength(50)
            .IsRequired();

        modelBuilder.Entity<Pagamento>()
            .Property(p => p.MetodoPagamento)
            .HasMaxLength(50)
            .IsRequired();

        modelBuilder.Entity<Pagamento>()
            .Property(p => p.Acompanhamento)
            .HasMaxLength(100)
            .IsRequired(false);
    }
}
