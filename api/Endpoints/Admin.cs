using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Pedidos.Api.Data;
using Pedidos.Api.Domain;
using Pedidos.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace Pedidos.Api.Endpoints;

public record Login(string Email, string Senha);
public record MudarStatus(StatusPedido Status);
public record DadosProduto(bool Disponivel, List<PrecoVariacao>? Precos);
public record PrecoVariacao(int Id, decimal Preco);

public static class Admin
{
    public static void Mapear(WebApplication app)
    {
        app.MapPost("/api/auth/login", (Login req, IConfiguration c) =>
        {
            var email = c["ADMIN_EMAIL"] ?? "";
            var senha = c["ADMIN_SENHA"] ?? "";
            if (!Igual(req.Email?.Trim().ToLowerInvariant() ?? "", email.ToLowerInvariant()) || !Igual(req.Senha ?? "", senha))
                return Results.Json(new { erro = "E-mail ou senha incorretos." }, statusCode: 401);
            var chave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(c["JWT_KEY"]!));
            var token = new JwtSecurityToken(issuer: "pedidos-demo", audience: "pedidos-demo",
                claims: [new Claim(ClaimTypes.Name, email), new Claim(ClaimTypes.Role, "admin")],
                expires: DateTime.UtcNow.AddHours(8), signingCredentials: new SigningCredentials(chave, SecurityAlgorithms.HmacSha256));
            return Results.Ok(new { token = new JwtSecurityTokenHandler().WriteToken(token) });
        }).RequireRateLimiting("login");

        var adm = app.MapGroup("/api/admin").RequireAuthorization();

        // pedidos do dia (o painel consulta a cada poucos segundos)
        adm.MapGet("/pedidos", async (LojaDb db, Relogio relogio) =>
        {
            var ini = relogio.Hoje().ToDateTime(TimeOnly.MinValue);
            var ps = await db.Pedidos.Include(p => p.Itens).Include(p => p.Bairro).AsNoTracking()
                .Where(p => p.CriadoEm >= ini).OrderByDescending(p => p.CriadoEm).ToListAsync();
            return new { agora = Publico.Hora(relogio.Agora()), pedidos = ps.Select(p => Publico.Resumo(p, comContato: true)) };
        });

        adm.MapPatch("/pedidos/{id:int}/status", async (int id, MudarStatus req, LojaDb db, Relogio relogio) =>
        {
            var p = await db.Pedidos.FindAsync(id);
            if (p is null) return Results.NotFound(new { erro = "Pedido não encontrado." });
            if (p.Status is StatusPedido.Entregue or StatusPedido.Cancelado)
                return Results.Conflict(new { erro = "Esse pedido já foi encerrado." });
            var ok = req.Status == StatusPedido.Cancelado || Regras.Proximo(p) == req.Status;
            if (!ok) return Results.BadRequest(new { erro = "Esse passo não segue o fluxo do pedido." });
            Regras.Aplicar(p, req.Status, relogio.Agora());
            p.Automatico = false;
            await db.SaveChangesAsync();
            return Results.Ok(new { p.Id, status = p.Status.ToString() });
        });

        adm.MapGet("/resumo", async (LojaDb db, Relogio relogio) =>
        {
            var hoje = relogio.Hoje().ToDateTime(TimeOnly.MinValue);
            var semana = await db.Pedidos.AsNoTracking().Where(p => p.CriadoEm >= hoje.AddDays(-6))
                .Select(p => new { p.CriadoEm, p.Status, p.Total, p.CriadoEm.Date }).ToListAsync();
            var validos = semana.Where(p => p.Status != StatusPedido.Cancelado).ToList();
            var deHoje = validos.Where(p => p.CriadoEm >= hoje).ToList();
            var itensHoje = await db.Itens.AsNoTracking()
                .Where(i => db.Pedidos.Any(p => p.Id == i.PedidoId && p.CriadoEm >= hoje && p.Status != StatusPedido.Cancelado))
                .GroupBy(i => i.Produto).Select(g => new { produto = g.Key, quantidade = g.Sum(i => i.Quantidade) })
                .OrderByDescending(g => g.quantidade).Take(5).ToListAsync();
            return new
            {
                pedidos = deHoje.Count,
                emAndamento = deHoje.Count(p => p.Status is not StatusPedido.Entregue),
                faturamento = deHoje.Sum(p => p.Total),
                ticketMedio = deHoje.Count == 0 ? 0 : Math.Round(deHoje.Average(p => p.Total), 2),
                maisVendidos = itensHoje,
                semana = Enumerable.Range(0, 7).Select(i => hoje.AddDays(i - 6)).Select(d => new
                {
                    data = d.ToString("yyyy-MM-dd"),
                    pedidos = validos.Count(p => p.Date == d),
                    faturamento = validos.Where(p => p.Date == d).Sum(p => p.Total),
                }),
            };
        });

        adm.MapGet("/produtos", async (LojaDb db) =>
        {
            var cats = await db.Categorias.OrderBy(c => c.Ordem).Include(c => c.Produtos).ThenInclude(p => p.Variacoes).AsNoTracking().ToListAsync();
            return cats.Select(c => new
            {
                c.Id, c.Nome,
                produtos = c.Produtos.OrderBy(p => p.Ordem).Select(p => new
                {
                    p.Id, p.Nome, p.Disponivel,
                    variacoes = p.Variacoes.OrderBy(v => v.Ordem).Select(v => new { v.Id, v.Nome, v.Preco }),
                }),
            });
        });

        adm.MapPut("/produtos/{id:int}", async (int id, DadosProduto req, LojaDb db) =>
        {
            var p = await db.Produtos.Include(x => x.Variacoes).FirstOrDefaultAsync(x => x.Id == id);
            if (p is null) return Results.NotFound(new { erro = "Produto não encontrado." });
            p.Disponivel = req.Disponivel;
            foreach (var pv in req.Precos ?? [])
            {
                var v = p.Variacoes.FirstOrDefault(x => x.Id == pv.Id);
                if (v is null) return Results.BadRequest(new { erro = "Tamanho inválido." });
                if (pv.Preco is <= 0 or > 1000) return Results.BadRequest(new { erro = "Preço entre R$ 0,01 e R$ 1.000." });
                v.Preco = Math.Round(pv.Preco, 2);
            }
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        adm.MapPost("/simular", async (DemoSeeder seeder, PedidoService svc) =>
        {
            var p = await seeder.SimularAsync(svc);
            return Results.Ok(new { p.Codigo, p.Numero });
        }).RequireRateLimiting("login");

        adm.MapPost("/demo/reiniciar", async (DemoSeeder seeder) =>
        {
            await seeder.GarantirAsync(forcar: true);
            return Results.NoContent();
        }).RequireRateLimiting("login");
    }

    private static bool Igual(string a, string b) =>
        b.Length > 0 && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(a), Encoding.UTF8.GetBytes(b));
}
