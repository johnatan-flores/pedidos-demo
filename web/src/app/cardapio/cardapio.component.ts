import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ApiService, mensagemDeErro } from '../core/api.service';
import { CarrinhoService } from '../core/carrinho.service';
import { Bairro, Categoria, Loja, Pagamento, Produto, Tipo, Variacao } from '../core/modelos';
import { reais } from '../core/formato';

@Component({
  selector: 'app-cardapio',
  imports: [FormsModule, RouterLink],
  templateUrl: './cardapio.component.html',
  styleUrl: './cardapio.component.css',
})
export class CardapioComponent {
  private api = inject(ApiService);
  private router = inject(Router);
  readonly carrinho = inject(CarrinhoService);
  readonly reais = reais;

  loja = signal<Loja | null>(null);
  categorias = signal<Categoria[]>([]);
  bairros = signal<Bairro[]>([]);
  erro = signal<string | null>(null);
  carregando = signal(true);
  etapa = signal<'menu' | 'checkout'>('menu');

  destaques = computed(() => this.categorias().flatMap(c => c.produtos).filter(p => p.destaque && p.disponivel));

  // folha de adicionar item
  aberto = signal<Produto | null>(null);
  variacao = signal<Variacao | null>(null);
  qtd = signal(1);
  obsItem = '';

  // checkout
  tipo = signal<Tipo>('Entrega');
  bairroId = signal<number | null>(null);
  endereco = '';
  pagamento = signal<Pagamento>('Pix');
  troco: number | null = null;
  obs = '';
  nome = '';
  whatsapp = '';
  enviando = signal(false);

  bairro = computed(() => this.bairros().find(b => b.id === this.bairroId()) ?? null);
  taxa = computed(() => (this.tipo() === 'Entrega' ? this.bairro()?.taxa ?? 0 : 0));
  total = computed(() => this.carrinho.subtotal() + this.taxa());
  previsao = computed(() => {
    const base = this.loja()?.preparoMin ?? 25;
    return this.tipo() === 'Entrega' ? `${base + 15 + (this.bairro()?.minutosExtra ?? 0)}–${base + 30 + (this.bairro()?.minutosExtra ?? 0)} min` : `${base}–${base + 10} min`;
  });

  constructor() {
    this.api.loja().subscribe(l => this.loja.set(l));
    this.api.bairros().subscribe(b => this.bairros.set(b));
    this.api.cardapio().subscribe({
      next: c => { this.categorias.set(c); this.carrinho.sincronizar(c.flatMap(x => x.produtos)); this.carregando.set(false); },
      error: e => { this.erro.set(mensagemDeErro(e)); this.carregando.set(false); },
    });
  }

  aPartirDe(p: Produto) { return Math.min(...p.variacoes.map(v => v.preco)); }
  irPara(id: number) { document.getElementById('cat-' + id)?.scrollIntoView({ behavior: 'smooth', block: 'start' }); }

  abrir(p: Produto) {
    if (!p.disponivel) return;
    this.aberto.set(p);
    this.variacao.set(p.variacoes[p.variacoes.length - 1]);
    this.qtd.set(1);
    this.obsItem = '';
  }
  fechar() { this.aberto.set(null); }
  adicionar() {
    const p = this.aberto(), v = this.variacao();
    if (!p || !v) return;
    this.carrinho.adicionar(p, v, this.qtd(), this.obsItem);
    this.fechar();
  }

  irCheckout() {
    this.erro.set(null);
    this.etapa.set('checkout');
    window.scrollTo({ top: 0 });
  }
  voltarMenu() { this.etapa.set('menu'); }

  formatarWhats() {
    const d = this.whatsapp.replace(/\D/g, '').slice(0, 11);
    if (d.length <= 2) this.whatsapp = d;
    else if (d.length <= 6) this.whatsapp = `(${d.slice(0, 2)}) ${d.slice(2)}`;
    else if (d.length <= 10) this.whatsapp = `(${d.slice(0, 2)}) ${d.slice(2, 6)}-${d.slice(6)}`;
    else this.whatsapp = `(${d.slice(0, 2)}) ${d.slice(2, 7)}-${d.slice(7)}`;
  }

  get faltando(): string | null {
    if (!this.carrinho.quantidade()) return 'Seu carrinho está vazio.';
    if (this.nome.trim().length < 2) return 'Informe seu nome.';
    const n = this.whatsapp.replace(/\D/g, '').length;
    if (n < 10 || n > 11) return 'Informe o WhatsApp com DDD.';
    if (this.tipo() === 'Entrega' && !this.bairroId()) return 'Escolha o bairro.';
    if (this.tipo() === 'Entrega' && this.endereco.trim().length < 5) return 'Informe o endereço.';
    if (this.pagamento() === 'Dinheiro' && this.troco != null && this.troco < this.total()) return 'O troco precisa ser maior que o total.';
    return null;
  }

  pedir() {
    if (this.faltando || this.enviando()) return;
    this.enviando.set(true);
    this.erro.set(null);
    this.api.pedir({
      itens: this.carrinho.itens().map(i => ({ variacaoId: i.variacaoId, quantidade: i.quantidade, observacao: i.observacao })),
      nome: this.nome.trim(), whatsapp: this.whatsapp, tipo: this.tipo(),
      bairroId: this.tipo() === 'Entrega' ? this.bairroId() : null, endereco: this.tipo() === 'Entrega' ? this.endereco : '',
      pagamento: this.pagamento(), trocoPara: this.pagamento() === 'Dinheiro' ? this.troco : null, observacao: this.obs,
    }).subscribe({
      next: r => { this.carrinho.limpar(); this.router.navigate(['/pedido', r.codigo]); },
      error: e => {
        this.enviando.set(false);
        this.erro.set(mensagemDeErro(e));
        this.api.cardapio().subscribe(c => { this.categorias.set(c); this.carrinho.sincronizar(c.flatMap(x => x.produtos)); });
      },
    });
  }
}
