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
    public DbSet<Usuario> Usuarios { get; set; } = null!;
    public DbSet<RefreshToken> RefreshTokens { get; set; } = null!;
    public DbSet<RegistroAuditoria> RegistrosAuditoria { get; set; } = null!;
    public DbSet<Tenant> Tenants { get; set; } = null!;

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
            .HasMaxLength(20)
            .IsRequired();

        modelBuilder.Entity<Pagamento>()
            .Property(p => p.MetodoPagamento)
            .HasMaxLength(50)
            .IsRequired(false);

        modelBuilder.Entity<Pagamento>()
            .Property(p => p.DataVencimento)
            .IsRequired();

        modelBuilder.Entity<Pagamento>()
            .Property(p => p.DataRegistro)
            .IsRequired();

        modelBuilder.Entity<Pagamento>()
            .Property(p => p.Acompanhamento)
            .HasMaxLength(100)
            .IsRequired(false);

        modelBuilder.Entity<Pagamento>()
            .HasIndex(p => new { p.AlunoId, p.Status, p.DataVencimento });

        modelBuilder.Entity<Usuario>()
            .Property(u => u.TenantId)
            .IsRequired();

        modelBuilder.Entity<Usuario>()
            .Property(u => u.Nome)
            .HasMaxLength(150)
            .IsRequired();

        modelBuilder.Entity<Usuario>()
            .Property(u => u.Email)
            .HasMaxLength(150)
            .IsRequired();

        modelBuilder.Entity<Usuario>()
            .Property(u => u.SenhaHash)
            .HasMaxLength(500)
            .IsRequired();

        modelBuilder.Entity<Usuario>()
            .HasIndex(u => new { u.TenantId, u.Email })
            .IsUnique();

        modelBuilder.Entity<Tenant>()
            .Property(t => t.Nome)
            .HasMaxLength(150)
            .IsRequired();

        modelBuilder.Entity<Tenant>()
            .Property(t => t.Slug)
            .HasMaxLength(63)
            .IsRequired();

        modelBuilder.Entity<Tenant>()
            .HasIndex(t => t.Slug)
            .IsUnique();

        modelBuilder.Entity<RefreshToken>()
            .Property(r => r.TokenHash)
            .HasMaxLength(500)
            .IsRequired();

        modelBuilder.Entity<RefreshToken>()
            .HasOne(r => r.Usuario)
            .WithMany(u => u.RefreshTokens)
            .HasForeignKey(r => r.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<RegistroAuditoria>()
            .Property(r => r.TenantId)
            .IsRequired();

        modelBuilder.Entity<RegistroAuditoria>()
            .Property(r => r.Recurso)
            .HasMaxLength(100);

        modelBuilder.Entity<RegistroAuditoria>()
            .Property(r => r.OrigemHash)
            .HasMaxLength(500);

        modelBuilder.Entity<RegistroAuditoria>()
            .Property(r => r.CorrelacaoId)
            .HasMaxLength(100);
    }
}
