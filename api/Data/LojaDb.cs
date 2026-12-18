using Pedidos.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Pedidos.Api.Data;

public class LojaDb(DbContextOptions<LojaDb> options) : DbContext(options)
{
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Produto> Produtos => Set<Produto>();
    public DbSet<Variacao> Variacoes => Set<Variacao>();
    public DbSet<Bairro> Bairros => Set<Bairro>();
    public DbSet<Pedido> Pedidos => Set<Pedido>();
    public DbSet<ItemPedido> Itens => Set<ItemPedido>();
    public DbSet<Configuracao> Configuracoes => Set<Configuracao>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Categoria>().Property(x => x.Nome).HasMaxLength(40);
        b.Entity<Produto>(e =>
        {
            e.Property(x => x.Nome).HasMaxLength(60);
            e.Property(x => x.Descricao).HasMaxLength(160);
        });
        b.Entity<Variacao>(e => { e.Property(x => x.Nome).HasMaxLength(30); e.Property(x => x.Preco).HasPrecision(10, 2); });
        b.Entity<Bairro>(e => { e.Property(x => x.Nome).HasMaxLength(60); e.Property(x => x.Taxa).HasPrecision(10, 2); });
        b.Entity<Pedido>(e =>
        {
            e.Property(x => x.Codigo).HasMaxLength(8);
            e.HasIndex(x => x.Codigo).IsUnique();
            e.Property(x => x.ClienteNome).HasMaxLength(60);
            e.Property(x => x.ClienteWhatsapp).HasMaxLength(16);
            e.Property(x => x.Endereco).HasMaxLength(160);
            e.Property(x => x.Observacao).HasMaxLength(200);
            foreach (var p in new[] { "Subtotal", "TaxaEntrega", "Total", "TrocoPara" }) e.Property(p).HasPrecision(10, 2);
            foreach (var p in new[] { "CriadoEm", "PreparoEm", "ProntoEm", "EntregueEm", "CanceladoEm" }) e.Property(p).HasColumnType("timestamp without time zone");
            e.HasIndex(x => x.CriadoEm);
        });
        b.Entity<ItemPedido>(e =>
        {
            e.Property(x => x.Produto).HasMaxLength(60);
            e.Property(x => x.Variacao).HasMaxLength(30);
            e.Property(x => x.Observacao).HasMaxLength(120);
            e.Property(x => x.PrecoUnitario).HasPrecision(10, 2);
        });
        b.Entity<Configuracao>(e => { e.HasKey(x => x.Chave); e.Property(x => x.Chave).HasMaxLength(40); e.Property(x => x.Valor).HasMaxLength(200); });
    }
}
