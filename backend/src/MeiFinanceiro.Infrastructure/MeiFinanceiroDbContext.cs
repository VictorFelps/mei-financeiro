using MeiFinanceiro.Domain;
using Microsoft.EntityFrameworkCore;

namespace MeiFinanceiro.Infrastructure;

/// <summary>Contexto do EF Core. Tabelas: categorias e transacoes.</summary>
public sealed class MeiFinanceiroDbContext : DbContext
{
    public MeiFinanceiroDbContext(DbContextOptions<MeiFinanceiroDbContext> options)
        : base(options)
    {
    }

    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Transacao> Transacoes => Set<Transacao>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Categoria>(entity =>
        {
            entity.ToTable("categorias");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Id).ValueGeneratedOnAdd();
            entity.Property(c => c.Nome).HasMaxLength(100).IsRequired();
            entity.Property(c => c.Tipo).IsRequired();
            entity.HasIndex(c => c.Nome).IsUnique();
        });

        modelBuilder.Entity<Transacao>(entity =>
        {
            entity.ToTable("transacoes");
            entity.HasKey(t => t.Id);
            entity.Property(t => t.Id).ValueGeneratedOnAdd();
            entity.Property(t => t.Descricao).HasMaxLength(200).IsRequired();
            // Dinheiro: 18 dígitos, 2 casas decimais — sem erro de arredondamento.
            entity.Property(t => t.Valor).HasColumnType("decimal(18,2)").IsRequired();
            entity.Property(t => t.Tipo).IsRequired();
            entity.Property(t => t.Data).IsRequired();
            entity.Property(t => t.CriadoEm).IsRequired();

            entity.HasOne(t => t.Categoria)
                .WithMany()
                .HasForeignKey(t => t.CategoriaId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(t => t.Data);
        });
    }
}
