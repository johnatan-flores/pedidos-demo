import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService, mensagemDeErro } from '../core/api.service';
import { AuthService } from '../core/auth';
import { Categoria, Pedido, Resumo, Status } from '../core/modelos';
import { hora, minutosEntre, reais, rotuloPagamento, semanaCurta } from '../core/formato';

interface Coluna { id: string; titulo: string; status: Status[]; vazio: string; }

@Component({
  selector: 'app-painel',
  imports: [FormsModule, RouterLink],
  templateUrl: './painel.component.html',
  styleUrl: './painel.component.css',
})
export class PainelComponent {
  private api = inject(ApiService);
  readonly auth = inject(AuthService);
  readonly reais = reais;
  readonly hora = hora;
  readonly rotuloPagamento = rotuloPagamento;
  readonly semanaCurta = semanaCurta;

  aba = signal<'pedidos' | 'cardapio' | 'resumo'>('pedidos');
  pedidos = signal<Pedido[]>([]);
  agora = signal<string>('');
  resumo = signal<Resumo | null>(null);
  produtos = signal<Categoria[]>([]);
  erro = signal<string | null>(null);
  aviso = signal<string | null>(null);
  ocupado = signal<number | null>(null);
  cancelando = signal<number | null>(null);
  verConcluidos = signal(false);
  private vistos = new Set<number>();
  novos = signal<Set<number>>(new Set());

  readonly colunas: Coluna[] = [
    { id: 'novos', titulo: 'Novos', status: ['Recebido'], vazio: 'Nenhum pedido esperando.' },
    { id: 'forno', titulo: 'No forno', status: ['EmPreparo'], vazio: 'Forno livre.' },
    { id: 'saida', titulo: 'Prontos e em rota', status: ['Pronto', 'SaiuParaEntrega'], vazio: 'Nada saindo agora.' },
    { id: 'fim', titulo: 'Concluídos', status: ['Entregue', 'Cancelado'], vazio: 'Nenhum pedido concluído ainda.' },
  ];

  porColuna = computed(() => {
    const ps = this.pedidos();
    return this.colunas.map(c => {
      let l = ps.filter(p => c.status.includes(p.status));
      if (c.id !== 'fim') l = [...l].sort((a, b) => a.criadoEm.localeCompare(b.criadoEm));
      return { ...c, pedidos: c.id === 'fim' && !this.verConcluidos() ? l.slice(0, 6) : l, total: l.length };
    });
  });

  constructor() {
    this.carregar(true);
    const id = setInterval(() => { if (this.aba() === 'pedidos') this.carregar(false); }, 8000);
    inject(DestroyRef).onDestroy(() => clearInterval(id));
  }

  carregar(primeira: boolean) {
    this.api.pedidosHoje().subscribe({
      next: r => {
        const chegaram = r.pedidos.filter(p => !this.vistos.has(p.id) && p.status === 'Recebido').map(p => p.id);
        r.pedidos.forEach(p => this.vistos.add(p.id));
        if (!primeira && chegaram.length) {
          this.novos.set(new Set([...this.novos(), ...chegaram]));
          this.avisar(chegaram.length === 1 ? 'Chegou um pedido novo.' : `Chegaram ${chegaram.length} pedidos novos.`);
          setTimeout(() => { const s = new Set(this.novos()); chegaram.forEach(i => s.delete(i)); this.novos.set(s); }, 12000);
        }
        this.pedidos.set(r.pedidos);
        this.agora.set(r.agora);
      },
      error: e => this.mostrarErro(mensagemDeErro(e)),
    });
    if (primeira || this.aba() === 'resumo') this.api.resumo().subscribe({ next: r => this.resumo.set(r) });
  }

  // ---------- pedidos ----------
  idade(p: Pedido) { return this.agora() ? Math.max(0, minutosEntre(p.criadoEm, this.agora())) : 0; }
  atrasado(p: Pedido) { return !['Entregue', 'Cancelado'].includes(p.status) && this.idade(p) > p.previsaoMin; }

  proximo(p: Pedido): { status: Status; rotulo: string } | null {
    switch (p.status) {
      case 'Recebido': return { status: 'EmPreparo', rotulo: 'Aceitar e pôr no forno' };
      case 'EmPreparo': return p.tipo === 'Entrega' ? { status: 'SaiuParaEntrega', rotulo: 'Saiu para entrega' } : { status: 'Pronto', rotulo: 'Pronto para retirar' };
      case 'Pronto': return { status: 'Entregue', rotulo: 'Cliente retirou' };
      case 'SaiuParaEntrega': return { status: 'Entregue', rotulo: 'Marcar entregue' };
      default: return null;
    }
  }

  mover(p: Pedido, status: Status) {
    this.ocupado.set(p.id);
    this.cancelando.set(null);
    this.api.mudarStatus(p.id, status).subscribe({
      next: () => {
        this.ocupado.set(null);
        this.avisar(status === 'Cancelado' ? `Pedido #${p.numero} cancelado.` : `Pedido #${p.numero}: ${this.rotuloStatus(status).toLowerCase()}.`);
        this.carregar(false);
        this.api.resumo().subscribe(r => this.resumo.set(r));
      },
      error: e => {
        this.ocupado.set(null);
        // 409: o pedido mudou enquanto a tela estava aberta (outra aba ou o modo demonstração). Só atualiza.
        if (e?.status === 409) this.avisar(`O pedido #${p.numero} já tinha mudado. Atualizei a lista.`);
        else this.mostrarErro(mensagemDeErro(e));
        this.carregar(false);
      },
    });
  }

  private mostrarErro(t: string) {
    this.erro.set(t);
    setTimeout(() => { if (this.erro() === t) this.erro.set(null); }, 6000);
  }

  rotuloStatus(s: Status) {
    return { Recebido: 'Recebido', EmPreparo: 'No forno', Pronto: 'Pronto para retirar', SaiuParaEntrega: 'Saiu para entrega', Entregue: 'Entregue', Cancelado: 'Cancelado' }[s];
  }

  whatsCliente(p: Pedido) {
    const n = '55' + (p.whatsapp ?? '').replace(/\D/g, '');
    const txt = `Olá, ${p.cliente.split(' ')[0]}! Aqui é da Alecrim & Brasa. Seu pedido #${p.numero} está: ${this.rotuloStatus(p.status).toLowerCase()}.`;
    return `https://wa.me/${n}?text=${encodeURIComponent(txt)}`;
  }

  simular() {
    this.api.simular().subscribe({
      next: r => { this.avisar(`Pedido #${r.numero} simulado. Ele aparece em Novos.`); this.carregar(false); },
      error: e => this.mostrarErro(mensagemDeErro(e)),
    });
  }

  reiniciar() {
    this.api.reiniciarDemo().subscribe({
      next: () => { this.vistos.clear(); this.avisar('Demonstração reiniciada com dados novos.'); this.carregar(true); if (this.aba() === 'cardapio') this.carregarProdutos(); },
      error: e => this.mostrarErro(mensagemDeErro(e)),
    });
  }

  private avisar(t: string) {
    this.aviso.set(t);
    setTimeout(() => { if (this.aviso() === t) this.aviso.set(null); }, 3500);
  }

  // ---------- abas ----------
  trocarAba(a: 'pedidos' | 'cardapio' | 'resumo') {
    this.aba.set(a);
    this.erro.set(null);
    if (a === 'cardapio') this.carregarProdutos();
    if (a === 'resumo') this.api.resumo().subscribe(r => this.resumo.set(r));
    if (a === 'pedidos') this.carregar(false);
  }

  // ---------- cardápio ----------
  carregarProdutos() { this.api.produtosAdmin().subscribe({ next: c => this.produtos.set(c), error: e => this.mostrarErro(mensagemDeErro(e)) }); }
  salvarProduto(p: { id: number; nome: string; disponivel: boolean; variacoes: { id: number; preco: number }[] }, disponivel = p.disponivel) {
    this.api.salvarProduto(p.id, disponivel, p.variacoes.map(v => ({ id: v.id, preco: +v.preco }))).subscribe({
      next: () => { this.avisar(disponivel ? `${p.nome}: salvo.` : `${p.nome} marcado como esgotado.`); this.carregarProdutos(); },
      error: e => this.mostrarErro(mensagemDeErro(e)),
    });
  }

  // ---------- resumo ----------
  maxSemana = computed(() => Math.max(1, ...(this.resumo()?.semana ?? []).map(d => d.faturamento)));
}
