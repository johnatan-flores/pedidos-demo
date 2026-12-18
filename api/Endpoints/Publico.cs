using Pedidos.Api.Data;
using Pedidos.Api.Domain;
using Pedidos.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace Pedidos.Api.Endpoints;

public static class Publico
{
    public static readonly string[] Rotulos = ["Recebido", "Em preparo", "Pronto para retirar", "Saiu para entrega", "Entregue", "Cancelado"];

    public static void Mapear(WebApplication app)
    {
        var api = app.MapGroup("/api");
        api.MapGet("/saude", () => Results.Ok(new { ok = true }));

        api.MapGet("/loja", () => Results.Ok(new
        {
            nome = "Alecrim & Brasa", horario = "Ter a dom · 18h às 23h30", bairro = "Vila Madalena",
            preparoMin = Regras.PreparoMin,
        }));

        api.MapGet("/cardapio", async (LojaDb db) =>
        {
            var cats = await db.Categorias.OrderBy(c => c.Ordem)
                .Include(c => c.Produtos).ThenInclude(p => p.Variacoes).AsNoTracking().ToListAsync();
            return cats.Select(c => new
            {
                c.Id, c.Nome,
                produtos = c.Produtos.OrderBy(p => p.Ordem).Select(p => new
                {
                    p.Id, p.Nome, p.Descricao, p.Disponivel, p.Destaque,
                    variacoes = p.Variacoes.OrderBy(v => v.Ordem).Select(v => new { v.Id, v.Nome, v.Preco }),
                }),
            });
        });

        api.MapGet("/bairros", async (LojaDb db) =>
            await db.Bairros.OrderBy(b => b.Taxa).ThenBy(b => b.Nome).Select(b => new { b.Id, b.Nome, b.Taxa, b.MinutosExtra }).ToListAsync());

        api.MapPost("/pedidos", async (PedidoReq req, PedidoService svc) =>
        {
            var (p, erros) = await svc.CriarAsync(req, automatico: true);
            return erros is not null
                ? Results.ValidationProblem(erros, title: "Confira o pedido")
                : Results.Created($"/api/pedidos/{p!.Codigo}", new { p.Codigo, p.Numero, p.Total });
        }).RequireRateLimiting("publico");

        api.MapGet("/pedidos/{codigo}", async (string codigo, LojaDb db) =>
        {
            var p = await db.Pedidos.Include(x => x.Itens).Include(x => x.Bairro).AsNoTracking()
                .FirstOrDefaultAsync(x => x.Codigo == codigo.ToUpper());
            if (p is null) return Results.NotFound(new { erro = "Pedido não encontrado." });
            return Results.Ok(Resumo(p, comContato: false));
        });
    }

    public static object Resumo(Pedido p, bool comContato) => new
    {
        p.Id, p.Codigo, p.Numero, cliente = p.ClienteNome, whatsapp = comContato ? p.ClienteWhatsapp : null,
        tipo = p.Tipo.ToString(), bairro = p.Bairro?.Nome, endereco = comContato ? p.Endereco : null,
        pagamento = p.Pagamento.ToString(), p.TrocoPara, p.Observacao, p.Subtotal, p.TaxaEntrega, p.Total,
        status = p.Status.ToString(), statusRotulo = Rotulos[(int)p.Status],
        criadoEm = Hora(p.CriadoEm), preparoEm = Hora(p.PreparoEm), prontoEm = Hora(p.ProntoEm),
        entregueEm = Hora(p.EntregueEm), canceladoEm = Hora(p.CanceladoEm),
        previsaoMin = PedidoService.PrevisaoMin(p),
        itens = p.Itens.OrderBy(i => i.Id).Select(i => new { i.Produto, i.Variacao, i.Quantidade, i.PrecoUnitario, i.Observacao }),
    };

    public static string? Hora(DateTime? d) => d?.ToString("yyyy-MM-ddTHH:mm:ss");
}
