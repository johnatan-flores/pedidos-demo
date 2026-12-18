using System.Text.RegularExpressions;
using Pedidos.Api.Data;
using Pedidos.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Pedidos.Api.Services;

public record ItemReq(int VariacaoId, int Quantidade, string? Observacao);
public record PedidoReq(List<ItemReq> Itens, string Nome, string Whatsapp, TipoPedido Tipo, int? BairroId, string? Endereco,
    Pagamento Pagamento, decimal? TrocoPara, string? Observacao);

public static partial class Regras
{
    public const int MaxItens = 30;
    public const int MaxQtd = 20;
    public const int PreparoMin = 25;

    [GeneratedRegex(@"\D")] private static partial Regex NaoDigito();

    public static string? Whats(string? s)
    {
        var d = NaoDigito().Replace(s ?? "", "");
        if (d.StartsWith("55") && d.Length > 11) d = d[2..];
        if (d.Length is < 10 or > 11) return null;
        return d.Length == 11 ? $"{d[..2]} {d[2..7]}-{d[7..]}" : $"{d[..2]} {d[2..6]}-{d[6..]}";
    }

    /// <summary>Próximo status no fluxo normal. Retirada passa por Pronto; entrega, por Saiu para entrega.</summary>
    public static StatusPedido? Proximo(Pedido p) => p.Status switch
    {
        StatusPedido.Recebido => StatusPedido.EmPreparo,
        StatusPedido.EmPreparo => p.Tipo == TipoPedido.Retirada ? StatusPedido.Pronto : StatusPedido.SaiuParaEntrega,
        StatusPedido.Pronto or StatusPedido.SaiuParaEntrega => StatusPedido.Entregue,
        _ => null,
    };

    public static void Aplicar(Pedido p, StatusPedido s, DateTime agora)
    {
        p.Status = s;
        switch (s)
        {
            case StatusPedido.EmPreparo: p.PreparoEm ??= agora; break;
            case StatusPedido.Pronto: case StatusPedido.SaiuParaEntrega: p.ProntoEm ??= agora; break;
            case StatusPedido.Entregue: p.EntregueEm ??= agora; break;
            case StatusPedido.Cancelado: p.CanceladoEm ??= agora; break;
        }
    }
}

public class PedidoService(LojaDb db, Relogio relogio)
{
    /// <summary>Monta o pedido com os preços do servidor (o carrinho do navegador só manda ids e quantidades).</summary>
    public async Task<(Pedido? pedido, Dictionary<string, string[]>? erros)> CriarAsync(PedidoReq r, bool automatico)
    {
        var erros = new Dictionary<string, string[]>();
        var nome = (r.Nome ?? "").Trim();
        if (nome.Length is < 2 or > 60) erros["nome"] = ["Informe seu nome (2 a 60 letras)."];
        var whats = Regras.Whats(r.Whatsapp);
        if (whats is null) erros["whatsapp"] = ["Informe o WhatsApp com DDD."];
        if (!Enum.IsDefined(r.Tipo)) erros["tipo"] = ["Escolha entrega ou retirada."];
        if (!Enum.IsDefined(r.Pagamento)) erros["pagamento"] = ["Escolha a forma de pagamento."];
        var itens = r.Itens ?? [];
        if (itens.Count == 0) erros["itens"] = ["O carrinho está vazio."];
        if (itens.Count > Regras.MaxItens || itens.Any(i => i.Quantidade is < 1 or > Regras.MaxQtd))
            erros["itens"] = [$"Quantidade inválida (de 1 a {Regras.MaxQtd} por item)."];

        Bairro? bairro = null;
        var endereco = (r.Endereco ?? "").Trim();
        if (r.Tipo == TipoPedido.Entrega)
        {
            bairro = r.BairroId is int bid ? await db.Bairros.FindAsync(bid) : null;
            if (bairro is null) erros["bairro"] = ["Escolha um bairro atendido."];
            if (endereco.Length is < 5 or > 160) erros["endereco"] = ["Informe rua, número e complemento."];
        }
        else endereco = "";

        var ids = itens.Select(i => i.VariacaoId).Distinct().ToList();
        var vars = await db.Variacoes.Include(v => v.Produto).Where(v => ids.Contains(v.Id)).ToDictionaryAsync(v => v.Id);
        foreach (var i in itens)
        {
            if (!vars.TryGetValue(i.VariacaoId, out var v)) { erros["itens"] = ["Um item do carrinho não existe mais. Atualize a página."]; break; }
            if (!v.Produto!.Disponivel) { erros["itens"] = [$"{v.Produto.Nome} acabou de esgotar. Tire do carrinho para continuar."]; break; }
        }
        if (erros.Count > 0) return (null, erros);

        var agora = relogio.Agora();
        var p = new Pedido
        {
            Codigo = await NovoCodigoAsync(),
            Numero = await ProximoNumeroAsync(agora),
            ClienteNome = nome, ClienteWhatsapp = whats!, Tipo = r.Tipo, BairroId = bairro?.Id, Endereco = endereco,
            Pagamento = r.Pagamento, Observacao = (r.Observacao ?? "").Trim(), CriadoEm = agora, Automatico = automatico,
            Itens = itens.Select(i => { var v = vars[i.VariacaoId]; return new ItemPedido {
                ProdutoId = v.ProdutoId, Produto = v.Produto!.Nome, Variacao = v.Nome, Quantidade = i.Quantidade,
                PrecoUnitario = v.Preco, Observacao = (i.Observacao ?? "").Trim() }; }).ToList(),
        };
        if (p.Observacao.Length > 200) p.Observacao = p.Observacao[..200];
        foreach (var it in p.Itens) if (it.Observacao.Length > 120) it.Observacao = it.Observacao[..120];
        p.Subtotal = p.Itens.Sum(i => i.PrecoUnitario * i.Quantidade);
        p.TaxaEntrega = bairro?.Taxa ?? 0;
        p.Total = p.Subtotal + p.TaxaEntrega;
        if (r.Pagamento == Pagamento.Dinheiro && r.TrocoPara is decimal troco)
        {
            if (troco < p.Total) return (null, new() { ["troco"] = ["O troco precisa ser para um valor maior que o total."] });
            p.TrocoPara = troco;
        }
        db.Pedidos.Add(p);
        await db.SaveChangesAsync();
        return (p, null);
    }

    private async Task<string> NovoCodigoAsync()
    {
        var c = Codigos.Novo();
        while (await db.Pedidos.AnyAsync(p => p.Codigo == c)) c = Codigos.Novo();
        return c;
    }

    private async Task<int> ProximoNumeroAsync(DateTime agora)
    {
        var ini = agora.Date;
        var max = await db.Pedidos.Where(p => p.CriadoEm >= ini).MaxAsync(p => (int?)p.Numero);
        return (max ?? 100) + 1;
    }

    public static int PrevisaoMin(Pedido p) => Regras.PreparoMin + (p.Tipo == TipoPedido.Entrega ? 15 + (p.Bairro?.MinutosExtra ?? 0) : 0);
}

public static class Codigos
{
    private const string Letras = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    public static string Novo(Random? rnd = null)
    {
        rnd ??= Random.Shared;
        return string.Concat(Enumerable.Range(0, 6).Select(_ => Letras[rnd.Next(Letras.Length)]));
    }
}
