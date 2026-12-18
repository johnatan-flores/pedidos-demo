using Pedidos.Api.Data;
using Pedidos.Api.Domain;
using Pedidos.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace Pedidos.Tests;

class RelogioFixo(DateTime agora) : Relogio { public override DateTime Agora() => agora; }

public class PedidosTests
{
    static readonly DateTime Agora = new(2026, 12, 18, 20, 0, 0);

    static (LojaDb db, PedidoService svc) Montar()
    {
        var db = new LojaDb(new DbContextOptionsBuilder<LojaDb>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Categorias.AddRange(DemoSeeder.Cardapio());
        db.Bairros.AddRange(DemoSeeder.Bairros());
        db.SaveChanges();
        return (db, new PedidoService(db, new RelogioFixo(Agora)));
    }

    static int Var(LojaDb db, string produto, string variacao) =>
        db.Variacoes.Include(v => v.Produto).First(v => v.Produto!.Nome == produto && v.Nome == variacao).Id;

    static PedidoReq Req(List<ItemReq> itens, TipoPedido tipo = TipoPedido.Retirada, int? bairro = null, string? end = null,
        Pagamento pg = Pagamento.Pix, decimal? troco = null) => new(itens, "Rafael", "(11) 91234-5678", tipo, bairro, end, pg, troco, null);

    [Fact]
    public async Task Preco_vem_do_servidor_e_soma_a_taxa_do_bairro()
    {
        var (db, svc) = Montar();
        var pinheiros = db.Bairros.First(b => b.Nome == "Pinheiros");
        var (p, erros) = await svc.CriarAsync(Req([new(Var(db, "Margherita", "Grande"), 2, "bem assada"), new(Var(db, "Refrigerante lata", "Lata"), 1, null)],
            TipoPedido.Entrega, pinheiros.Id, "Rua Harmonia, 120"), automatico: true);
        Assert.Null(erros);
        Assert.Equal(151m, p!.Subtotal);   // 2 x 72 + 7
        Assert.Equal(7m, p.TaxaEntrega);
        Assert.Equal(158m, p.Total);
        Assert.Equal(101, p.Numero);
        Assert.Equal("11 91234-5678", p.ClienteWhatsapp);
    }

    [Fact]
    public async Task Retirada_nao_cobra_entrega_e_numero_do_dia_avanca()
    {
        var (db, svc) = Montar();
        var item = new ItemReq(Var(db, "Tiramisù", "Pote"), 1, null);
        var (a, _) = await svc.CriarAsync(Req([item]), true);
        var (b, _) = await svc.CriarAsync(Req([item]), true);
        Assert.Equal(0m, a!.TaxaEntrega);
        Assert.Equal(102, b!.Numero);
    }

    [Fact]
    public async Task Item_esgotado_e_recusado()
    {
        var (db, svc) = Montar();
        var burrata = db.Produtos.First(p => p.Nome == "Burrata com tomate assado");
        burrata.Disponivel = false; db.SaveChanges();
        var (p, erros) = await svc.CriarAsync(Req([new(Var(db, "Burrata com tomate assado", "Porção"), 1, null)]), true);
        Assert.Null(p);
        Assert.Contains("esgotar", erros!["itens"][0]);
    }

    [Fact]
    public async Task Entrega_exige_bairro_e_endereco_e_troco_maior_que_total()
    {
        var (db, svc) = Montar();
        var item = new ItemReq(Var(db, "Margherita", "Broto"), 1, null);
        var (_, e1) = await svc.CriarAsync(Req([item], TipoPedido.Entrega), true);
        Assert.True(e1!.ContainsKey("bairro") && e1.ContainsKey("endereco"));
        var (_, e2) = await svc.CriarAsync(Req([item], pg: Pagamento.Dinheiro, troco: 10), true);
        Assert.True(e2!.ContainsKey("troco"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(21)]
    public async Task Quantidade_fora_do_limite_e_recusada(int q)
    {
        var (db, svc) = Montar();
        var (_, erros) = await svc.CriarAsync(Req([new(Var(db, "Margherita", "Broto"), q, null)]), true);
        Assert.True(erros!.ContainsKey("itens"));
    }

    [Fact]
    public void Fluxo_de_status_depende_do_tipo()
    {
        var ent = new Pedido { Tipo = TipoPedido.Entrega, Status = StatusPedido.EmPreparo };
        var ret = new Pedido { Tipo = TipoPedido.Retirada, Status = StatusPedido.EmPreparo };
        Assert.Equal(StatusPedido.SaiuParaEntrega, Regras.Proximo(ent));
        Assert.Equal(StatusPedido.Pronto, Regras.Proximo(ret));
        Assert.Null(Regras.Proximo(new Pedido { Status = StatusPedido.Entregue }));
        Regras.Aplicar(ent, StatusPedido.SaiuParaEntrega, Agora);
        Assert.Equal(Agora, ent.ProntoEm);
    }
}
