namespace Pedidos.Api.Domain;

public enum StatusPedido { Recebido = 0, EmPreparo = 1, Pronto = 2, SaiuParaEntrega = 3, Entregue = 4, Cancelado = 5 }
public enum TipoPedido { Entrega = 0, Retirada = 1 }
public enum Pagamento { Pix = 0, Cartao = 1, Dinheiro = 2 }

public class Categoria
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    public int Ordem { get; set; }
    public List<Produto> Produtos { get; set; } = [];
}

public class Produto
{
    public int Id { get; set; }
    public int CategoriaId { get; set; }
    public Categoria? Categoria { get; set; }
    public string Nome { get; set; } = "";
    public string Descricao { get; set; } = "";
    public bool Disponivel { get; set; } = true;
    public bool Destaque { get; set; }
    public int Ordem { get; set; }
    public List<Variacao> Variacoes { get; set; } = [];
}

/// <summary>Tamanho ou versão de um produto com seu preço (ex.: Broto, Grande). Todo produto tem pelo menos uma.</summary>
public class Variacao
{
    public int Id { get; set; }
    public int ProdutoId { get; set; }
    public Produto? Produto { get; set; }
    public string Nome { get; set; } = "";
    public decimal Preco { get; set; }
    public int Ordem { get; set; }
}

public class Bairro
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    public decimal Taxa { get; set; }
    public int MinutosExtra { get; set; }
}

public class Pedido
{
    public int Id { get; set; }
    public string Codigo { get; set; } = "";
    public int Numero { get; set; }
    public string ClienteNome { get; set; } = "";
    public string ClienteWhatsapp { get; set; } = "";
    public TipoPedido Tipo { get; set; }
    public int? BairroId { get; set; }
    public Bairro? Bairro { get; set; }
    public string Endereco { get; set; } = "";
    public Pagamento Pagamento { get; set; }
    public decimal? TrocoPara { get; set; }
    public string Observacao { get; set; } = "";
    public decimal Subtotal { get; set; }
    public decimal TaxaEntrega { get; set; }
    public decimal Total { get; set; }
    public StatusPedido Status { get; set; }
    public DateTime CriadoEm { get; set; }
    public DateTime? PreparoEm { get; set; }
    public DateTime? ProntoEm { get; set; }
    public DateTime? EntregueEm { get; set; }
    public DateTime? CanceladoEm { get; set; }
    /// <summary>Modo demonstra00e700e3o: o pedido anda sozinho at00e9 algu00e9m do painel mexer nele.</summary>
    public bool Automatico { get; set; }
    public List<ItemPedido> Itens { get; set; } = [];
}

public class ItemPedido
{
    public int Id { get; set; }
    public int PedidoId { get; set; }
    public int? ProdutoId { get; set; }
    public string Produto { get; set; } = "";
    public string Variacao { get; set; } = "";
    public int Quantidade { get; set; }
    public decimal PrecoUnitario { get; set; }
    public string Observacao { get; set; } = "";
}

public class Configuracao
{
    public string Chave { get; set; } = "";
    public string Valor { get; set; } = "";
}
