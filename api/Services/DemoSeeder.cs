using Pedidos.Api.Data;
using Pedidos.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Pedidos.Api.Services;

/// <summary>
/// Modo demonstração: monta a pizzaria fictícia e, uma vez por dia, apaga tudo e gera pedidos novos
/// (os de hoje em vários status e uma semana de histórico para o resumo).
/// </summary>
public class DemoSeeder(LojaDb db, Relogio relogio, ILogger<DemoSeeder> log)
{
    private static readonly string[] Nomes =
    [
        "Ana P.", "Bruno A.", "Camila R.", "Daniel S.", "Elisa T.", "Felipe M.", "Gabriela L.", "Heitor C.", "Isabela N.",
        "João V.", "Karina D.", "Leonardo F.", "Mariana O.", "Nicolas B.", "Olívia G.", "Pedro H.", "Rafaela Q.", "Samuel K.",
        "Tatiana E.", "Vitor Z."
    ];
    private static readonly string[] Ruas =
    [
        "Rua Harmonia", "Rua Aspicuelta", "Rua Fradique Coutinho", "Rua Mourato Coelho", "Rua Purpurina",
        "Rua Girassol", "Rua Wisard", "Rua Cardeal Arcoverde", "Rua Teodoro Sampaio", "Rua Original",
    ];

    public static List<Categoria> Cardapio() =>
    [
        Cat(1, "Pizzas",
            P("Alecrim & batata", "Batata em lâminas, alecrim, alho confitado e muçarela", true, ("Broto", 44), ("Grande", 76)),
            P("Margherita", "Molho de tomate pelado, muçarela de búfala e manjericão", true, ("Broto", 42), ("Grande", 72)),
            P("Calabresa artesanal", "Calabresa defumada, cebola roxa e azeitona preta", false, ("Broto", 40), ("Grande", 68)),
            P("Quatro queijos", "Muçarela, gorgonzola, parmesão e provolone", false, ("Broto", 46), ("Grande", 78)),
            P("Portuguesa da casa", "Presunto, ovo, cebola, ervilha e azeitona", false, ("Broto", 44), ("Grande", 74)),
            P("Frango com requeijão", "Frango desfiado, requeijão cremoso e milho", false, ("Broto", 42), ("Grande", 72)),
            P("Pepperoni", "Pepperoni fatiado, muçarela e orégano fresco", false, ("Broto", 46), ("Grande", 79))),
        Cat(2, "Massas",
            P("Lasanha à bolonhesa", "Massa fresca, ragu de carne e molho branco gratinado", true, ("Individual", 49)),
            P("Nhoque ao sugo", "Nhoque de batata com molho de tomate e parmesão", false, ("Individual", 44)),
            P("Talharim na sálvia", "Talharim fresco na manteiga de sálvia e limão-siciliano", false, ("Individual", 46))),
        Cat(3, "Entradas",
            P("Pão de alho da casa", "Fermentação natural, manteiga de alho e ervas", false, ("Porção", 22)),
            P("Bruschetta de tomate", "Três fatias com tomate, manjericão e azeite", false, ("Porção", 26)),
            P("Burrata com tomate assado", "Burrata, tomate-cereja assado e pesto", false, ("Porção", 48))),
        Cat(4, "Sobremesas",
            P("Pizza doce de chocolate", "Chocolate meio amargo e morango", false, ("Broto", 38)),
            P("Tiramisù", "Café, mascarpone e cacau", false, ("Pote", 24))),
        Cat(5, "Bebidas",
            P("Refrigerante lata", "350 ml, vários sabores", false, ("Lata", 7)),
            P("Suco natural", "Laranja ou limão, 500 ml", false, ("500 ml", 14)),
            P("Água sem gás", "500 ml", false, ("500 ml", 5)),
            P("Cerveja artesanal", "Pilsen, 500 ml", false, ("500 ml", 24))),
    ];

    private static Categoria Cat(int ordem, string nome, params Produto[] ps)
    {
        for (var i = 0; i < ps.Length; i++) ps[i].Ordem = i;
        return new Categoria { Nome = nome, Ordem = ordem, Produtos = ps.ToList() };
    }
    private static Produto P(string nome, string desc, bool destaque, params (string, decimal)[] vs) => new()
    {
        Nome = nome, Descricao = desc, Destaque = destaque,
        Variacoes = vs.Select((v, i) => new Variacao { Nome = v.Item1, Preco = v.Item2, Ordem = i }).ToList(),
    };

    public static List<Bairro> Bairros() =>
    [
        new() { Nome = "Vila Madalena", Taxa = 6, MinutosExtra = 0 },
        new() { Nome = "Pinheiros", Taxa = 7, MinutosExtra = 5 },
        new() { Nome = "Sumaré", Taxa = 8, MinutosExtra = 5 },
        new() { Nome = "Perdizes", Taxa = 8, MinutosExtra = 10 },
        new() { Nome = "Lapa", Taxa = 10, MinutosExtra = 10 },
        new() { Nome = "Butantã", Taxa = 12, MinutosExtra = 15 },
    ];

    public async Task GarantirAsync(bool forcar = false)
    {
        await db.Database.EnsureCreatedAsync();
        var hoje = relogio.Hoje().ToString("yyyy-MM-dd");
        var ultimo = await db.Configuracoes.FindAsync("demo:ultimo-reset");
        if (!forcar && ultimo?.Valor == hoje) return;

        log.LogInformation("Renovando os dados de demonstração ({Dia})", hoje);
        await using var tx = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlRawAsync(
            "TRUNCATE \"Itens\", \"Pedidos\", \"Variacoes\", \"Produtos\", \"Categorias\", \"Bairros\" RESTART IDENTITY CASCADE");
        var cats = Cardapio();
        var bairros = Bairros();
        db.Categorias.AddRange(cats);
        db.Bairros.AddRange(bairros);
        await db.SaveChangesAsync();

        var vars = cats.SelectMany(c => c.Produtos).SelectMany(p => p.Variacoes.Select(v => (p, v))).ToList();
        var pizzas = vars.Where(x => x.p.CategoriaId == cats[0].Id).ToList();
        var outros = vars.Where(x => x.p.CategoriaId != cats[0].Id).ToList();
        var agora = relogio.Agora();
        var rnd = new Random(relogio.Hoje().DayNumber);

        Pedido Novo(DateTime quando, int numero)
        {
            var entrega = rnd.NextDouble() < .7;
            var b = entrega ? bairros[rnd.Next(bairros.Count)] : null;
            var itens = new List<ItemPedido>();
            void Add((Produto p, Variacao v) x, int q) => itens.Add(new ItemPedido { ProdutoId = x.p.Id, Produto = x.p.Nome, Variacao = x.v.Nome, Quantidade = q, PrecoUnitario = x.v.Preco });
            var nPizzas = rnd.Next(1, 3);
            for (var i = 0; i < nPizzas; i++) Add(pizzas[rnd.Next(pizzas.Count)], 1);
            if (rnd.NextDouble() < .7) Add(outros[rnd.Next(outros.Count)], rnd.Next(1, 3));
            var p = new Pedido
            {
                Codigo = Codigos.Novo(rnd), Numero = numero, ClienteNome = Nomes[rnd.Next(Nomes.Length)],
                ClienteWhatsapp = $"11 9{rnd.Next(1000, 9999)}-{rnd.Next(1000, 9999)}",
                Tipo = entrega ? TipoPedido.Entrega : TipoPedido.Retirada, BairroId = b?.Id,
                Endereco = entrega ? $"{Ruas[rnd.Next(Ruas.Length)]}, {rnd.Next(20, 1400)}" : "",
                Pagamento = (Pagamento)rnd.Next(3), CriadoEm = quando, Itens = itens,
            };
            p.Subtotal = itens.Sum(i => i.PrecoUnitario * i.Quantidade);
            p.TaxaEntrega = b?.Taxa ?? 0;
            p.Total = p.Subtotal + p.TaxaEntrega;
            return p;
        }

        // semana anterior: só pedidos entregues, para o gráfico do resumo
        for (var d = 6; d >= 1; d--)
        {
            var dia = agora.Date.AddDays(-d);
            var n = 18 + rnd.Next(14) + (dia.DayOfWeek is DayOfWeek.Friday or DayOfWeek.Saturday ? 10 : 0);
            for (var i = 0; i < n; i++)
            {
                var q = dia.AddHours(18).AddMinutes(rnd.Next(0, 330));
                var p = Novo(q, 101 + i);
                p.Status = StatusPedido.Entregue; p.PreparoEm = q.AddMinutes(3); p.ProntoEm = q.AddMinutes(28); p.EntregueEm = q.AddMinutes(45);
                if (rnd.NextDouble() < .04) { p.Status = StatusPedido.Cancelado; p.CanceladoEm = q.AddMinutes(5); p.EntregueEm = null; }
                db.Pedidos.Add(p);
            }
        }
        // hoje: pedidos das últimas 3 horas, cada um no status que a idade dele pede
        var hojeN = 16;
        for (var i = 0; i < hojeN; i++)
        {
            var idade = 3 + (hojeN - 1 - i) * 11 + rnd.Next(0, 6); // minutos atrás
            var q = agora.AddMinutes(-idade);
            if (q.Date != agora.Date) continue;
            var p = Novo(q, 0);
            if (idade > 60) Regras.Aplicar(p, StatusPedido.Entregue, q.AddMinutes(45));
            else if (idade > 32) Regras.Aplicar(p, p.Tipo == TipoPedido.Retirada ? StatusPedido.Pronto : StatusPedido.SaiuParaEntrega, q.AddMinutes(28));
            else if (idade > 12) Regras.Aplicar(p, StatusPedido.EmPreparo, q.AddMinutes(4));
            if (p.Status != StatusPedido.Recebido) { p.PreparoEm ??= q.AddMinutes(4); if (p.Status is StatusPedido.Entregue) p.ProntoEm ??= q.AddMinutes(28); }
            db.Pedidos.Add(p);
        }
        await db.SaveChangesAsync();
        // numeração do dia em ordem de chegada
        var deHoje = await db.Pedidos.Where(p => p.CriadoEm >= agora.Date).OrderBy(p => p.CriadoEm).ToListAsync();
        for (var i = 0; i < deHoje.Count; i++) deHoje[i].Numero = 101 + i;
        // um item esgotado, para mostrar o recurso
        var esgotado = await db.Produtos.FirstAsync(p => p.Nome == "Burrata com tomate assado");
        esgotado.Disponivel = false;

        if (ultimo is null) db.Configuracoes.Add(new Configuracao { Chave = "demo:ultimo-reset", Valor = hoje });
        else ultimo.Valor = hoje;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    /// <summary>Cria um pedido aleatório agora, como se um cliente tivesse acabado de pedir pelo site.</summary>
    public async Task<Pedido> SimularAsync(PedidoService svc)
    {
        var rnd = new Random();
        var vars = await db.Variacoes.Include(v => v.Produto).ThenInclude(p => p!.Categoria).Where(v => v.Produto!.Disponivel).ToListAsync();
        var bairros = await db.Bairros.ToListAsync();
        var pizzas = vars.Where(v => v.Produto!.Categoria!.Ordem == 1).ToList();
        if (pizzas.Count == 0) pizzas = vars;
        var itens = new List<ItemReq> { new(pizzas[rnd.Next(pizzas.Count)].Id, 1, null) };
        if (rnd.NextDouble() < .6) itens.Add(new(vars[rnd.Next(vars.Count)].Id, rnd.Next(1, 3), null));
        var entrega = rnd.NextDouble() < .7;
        var req = new PedidoReq(itens, Nomes[rnd.Next(Nomes.Length)], $"119{rnd.Next(1000, 9999)}{rnd.Next(1000, 9999)}",
            entrega ? TipoPedido.Entrega : TipoPedido.Retirada, entrega ? bairros[rnd.Next(bairros.Count)].Id : null,
            entrega ? $"{Ruas[rnd.Next(Ruas.Length)]}, {rnd.Next(20, 1400)}" : null, (Pagamento)rnd.Next(3), null, null);
        var (p, _) = await svc.CriarAsync(req, automatico: false);
        return p!;
    }
}

/// <summary>Uma vez por hora renova a demo se o dia virou; a cada 20 s faz andar os pedidos feitos pelo site.</summary>
public class DemoService(IServiceScopeFactory scopes, ILogger<DemoService> log) : BackgroundService
{
    // minutos desde o pedido para cada passo, enquanto ninguém do painel mexer nele
    private static readonly (StatusPedido de, double min)[] Passos =
    [
        (StatusPedido.Recebido, 1), (StatusPedido.EmPreparo, 3), (StatusPedido.Pronto, 6), (StatusPedido.SaiuParaEntrega, 6),
    ];

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var proximaChecagem = DateTime.MinValue;
        while (!ct.IsCancellationRequested)
        {
            try
            {
                using var scope = scopes.CreateScope();
                var sp = scope.ServiceProvider;
                if (DateTime.UtcNow >= proximaChecagem)
                {
                    await sp.GetRequiredService<DemoSeeder>().GarantirAsync();
                    proximaChecagem = DateTime.UtcNow.AddHours(1);
                }
                var db = sp.GetRequiredService<LojaDb>();
                var agora = sp.GetRequiredService<Relogio>().Agora();
                var vivos = await db.Pedidos.Where(p => p.Automatico && p.Status != StatusPedido.Entregue && p.Status != StatusPedido.Cancelado).ToListAsync(ct);
                foreach (var p in vivos)
                {
                    var limite = Passos.FirstOrDefault(x => x.de == p.Status).min;
                    if (limite > 0 && (agora - p.CriadoEm).TotalMinutes >= limite && Regras.Proximo(p) is StatusPedido s) Regras.Aplicar(p, s, agora);
                }
                if (vivos.Count > 0) await db.SaveChangesAsync(ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException) { log.LogError(ex, "Falha na rotina da demonstração"); }
            try { await Task.Delay(TimeSpan.FromSeconds(20), ct); } catch (TaskCanceledException) { }
        }
    }
}
