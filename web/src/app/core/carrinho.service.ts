import { Injectable, computed, signal } from '@angular/core';
import { ItemCarrinho, Produto, Variacao } from './modelos';

const CHAVE = 'pedidos-demo:carrinho';

@Injectable({ providedIn: 'root' })
export class CarrinhoService {
  readonly itens = signal<ItemCarrinho[]>(this.ler());
  readonly quantidade = computed(() => this.itens().reduce((s, i) => s + i.quantidade, 0));
  readonly subtotal = computed(() => this.itens().reduce((s, i) => s + i.preco * i.quantidade, 0));

  private ler(): ItemCarrinho[] {
    try { return JSON.parse(sessionStorage.getItem(CHAVE) || '[]'); } catch { return []; }
  }
  private salvar(l: ItemCarrinho[]) {
    this.itens.set(l);
    try { sessionStorage.setItem(CHAVE, JSON.stringify(l)); } catch { /* navegação privada */ }
  }

  adicionar(p: Produto, v: Variacao, quantidade: number, observacao: string) {
    const obs = observacao.trim();
    const chave = `${v.id}|${obs}`;
    const l = [...this.itens()];
    const i = l.findIndex(x => x.chave === chave);
    if (i >= 0) l[i] = { ...l[i], quantidade: Math.min(20, l[i].quantidade + quantidade) };
    else l.push({ chave, produtoId: p.id, variacaoId: v.id, produto: p.nome, variacao: v.nome, preco: v.preco, quantidade, observacao: obs });
    this.salvar(l);
  }
  mudar(chave: string, delta: number) {
    const l = this.itens().map(x => x.chave === chave ? { ...x, quantidade: Math.min(20, x.quantidade + delta) } : x).filter(x => x.quantidade > 0);
    this.salvar(l);
  }
  remover(chave: string) { this.salvar(this.itens().filter(x => x.chave !== chave)); }
  limpar() { this.salvar([]); }
  /** Atualiza preços e tira itens que sumiram do cardápio. */
  sincronizar(produtos: Produto[]) {
    const vars = new Map(produtos.flatMap(p => p.variacoes.map(v => [v.id, { p, v }] as const)));
    this.salvar(this.itens().filter(i => vars.has(i.variacaoId)).map(i => ({ ...i, preco: vars.get(i.variacaoId)!.v.preco })));
  }
}
