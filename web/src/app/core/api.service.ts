import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Bairro, Categoria, Loja, Pagamento, Pedido, Resumo, Status, Tipo } from './modelos';

export interface NovoPedido {
  itens: { variacaoId: number; quantidade: number; observacao: string }[];
  nome: string; whatsapp: string; tipo: Tipo; bairroId: number | null; endereco: string;
  pagamento: Pagamento; trocoPara: number | null; observacao: string;
}

@Injectable({ providedIn: 'root' })
export class ApiService {
  private http = inject(HttpClient);

  loja() { return this.http.get<Loja>('/api/loja'); }
  cardapio() { return this.http.get<Categoria[]>('/api/cardapio'); }
  bairros() { return this.http.get<Bairro[]>('/api/bairros'); }
  pedir(p: NovoPedido) { return this.http.post<{ codigo: string; numero: number; total: number }>('/api/pedidos', p); }
  pedido(codigo: string) { return this.http.get<Pedido>(`/api/pedidos/${encodeURIComponent(codigo)}`); }

  login(email: string, senha: string) { return this.http.post<{ token: string }>('/api/auth/login', { email, senha }); }
  pedidosHoje() { return this.http.get<{ agora: string; pedidos: Pedido[] }>('/api/admin/pedidos'); }
  mudarStatus(id: number, status: Status) { return this.http.patch(`/api/admin/pedidos/${id}/status`, { status }); }
  resumo() { return this.http.get<Resumo>('/api/admin/resumo'); }
  produtosAdmin() { return this.http.get<Categoria[]>('/api/admin/produtos'); }
  salvarProduto(id: number, disponivel: boolean, precos: { id: number; preco: number }[]) {
    return this.http.put(`/api/admin/produtos/${id}`, { disponivel, precos });
  }
  simular() { return this.http.post<{ codigo: string; numero: number }>('/api/admin/simular', {}); }
  reiniciarDemo() { return this.http.post<void>('/api/admin/demo/reiniciar', {}); }
}

export function mensagemDeErro(e: any): string {
  if (e?.status === 0) return 'Sem conexão com o servidor. Tente de novo em instantes.';
  if (e?.status === 429) return 'Muitas tentativas seguidas. Aguarde alguns minutos.';
  const corpo = e?.error;
  if (corpo?.erro) return corpo.erro;
  if (corpo?.errors) return Object.values(corpo.errors).flat().join(' ');
  return 'Algo deu errado. Tente de novo.';
}
