export interface Variacao { id: number; nome: string; preco: number; }
export interface Produto { id: number; nome: string; descricao: string; disponivel: boolean; destaque: boolean; variacoes: Variacao[]; }
export interface Categoria { id: number; nome: string; produtos: Produto[]; }
export interface Bairro { id: number; nome: string; taxa: number; minutosExtra: number; }
export interface Loja { nome: string; horario: string; bairro: string; preparoMin: number; }

export type Tipo = 'Entrega' | 'Retirada';
export type Pagamento = 'Pix' | 'Cartao' | 'Dinheiro';
export type Status = 'Recebido' | 'EmPreparo' | 'Pronto' | 'SaiuParaEntrega' | 'Entregue' | 'Cancelado';

export interface ItemCarrinho {
  chave: string; // produto + variação + observação
  produtoId: number; variacaoId: number; produto: string; variacao: string;
  preco: number; quantidade: number; observacao: string;
}

export interface Pedido {
  id: number; codigo: string; numero: number; cliente: string; whatsapp: string | null;
  tipo: Tipo; bairro: string | null; endereco: string | null; pagamento: Pagamento; trocoPara: number | null;
  observacao: string; subtotal: number; taxaEntrega: number; total: number;
  status: Status; statusRotulo: string;
  criadoEm: string; preparoEm: string | null; prontoEm: string | null; entregueEm: string | null; canceladoEm: string | null;
  previsaoMin: number;
  itens: { produto: string; variacao: string; quantidade: number; precoUnitario: number; observacao: string }[];
}

export interface Resumo {
  pedidos: number; emAndamento: number; faturamento: number; ticketMedio: number;
  maisVendidos: { produto: string; quantidade: number }[];
  semana: { data: string; pedidos: number; faturamento: number }[];
}
