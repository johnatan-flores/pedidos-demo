import { Component, DestroyRef, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ApiService, mensagemDeErro } from '../core/api.service';
import { Pedido } from '../core/modelos';
import { hora, reais, rotuloPagamento, somarMin } from '../core/formato';

const WHATS_LOJA = '5511983739047'; // número da JF Studio: quem testar a demo fala com quem fez o site

@Component({
  selector: 'app-pedido',
  imports: [RouterLink],
  template: `
    <header class="topo"><div class="wrap topo-in">
      <a class="marca" routerLink="/">Alecrim <em>&amp;</em> Brasa</a>
      <a class="btn btn-sm" routerLink="/">Fazer outro pedido</a>
    </div></header>

    <main class="wrap corpo">
      @if (erro()) { <p class="erro" role="alert">{{ erro() }}</p> }
      @if (!p() && !erro()) { <p class="vazio">Carregando seu pedido…</p> }
      @if (p(); as p) {
        <section class="cab">
          <p class="sobre">Pedido #{{ p.numero }} · código {{ p.codigo }}</p>
          <h1>{{ titulo() }}</h1>
          @if (p.status !== 'Entregue' && p.status !== 'Cancelado') {
            <p class="lead">Previsão: <strong>{{ p.tipo === 'Entrega' ? 'chega' : 'pronto' }} por volta de {{ previsao() }}</strong>. Esta página se atualiza sozinha.</p>
          }
        </section>

        <ol class="trilha" aria-label="Andamento do pedido">
          @for (e of etapas(); track e.rotulo) {
            <li [class.feito]="e.feito" [class.atual]="e.atual">
              <span class="bola" aria-hidden="true">{{ e.feito && !e.atual ? '✓' : '' }}</span>
              <span class="tx"><strong>{{ e.rotulo }}</strong><small>{{ e.hora || (e.atual ? 'agora' : '') }}</small></span>
            </li>
          }
        </ol>

        <div class="grade">
          <section class="caixa">
            <h2>Itens</h2>
            @for (i of p.itens; track $index) {
              <div class="linha"><span><strong>{{ i.quantidade }}× {{ i.produto }}</strong><small>{{ i.variacao }}{{ i.observacao ? ' · ' + i.observacao : '' }}</small></span><span>{{ reais(i.precoUnitario * i.quantidade) }}</span></div>
            }
            <div class="linha fina"><span>Subtotal</span><span>{{ reais(p.subtotal) }}</span></div>
            <div class="linha fina"><span>Entrega</span><span>{{ p.tipo === 'Retirada' ? 'Retirada' : reais(p.taxaEntrega) }}</span></div>
            <div class="linha tot"><span>Total</span><strong>{{ reais(p.total) }}</strong></div>
          </section>
          <section class="caixa">
            <h2>{{ p.tipo === 'Entrega' ? 'Entrega' : 'Retirada' }}</h2>
            <p>{{ p.tipo === 'Entrega' ? 'Bairro ' + p.bairro : 'Rua dos Ipês, 214 · Vila Madalena (fictício)' }}</p>
            <p>Pagamento: {{ rotuloPagamento(p.pagamento) }}{{ p.trocoPara ? ' · troco para ' + reais(p.trocoPara) : '' }}</p>
            <a class="btn btn-zap" [href]="whats()" target="_blank" rel="noopener">Enviar resumo no WhatsApp</a>
            <p class="nota">Na demonstração o pedido anda sozinho a cada minuto. Quer ver o outro lado? Abra o <a routerLink="/painel/login">painel da cozinha</a>.</p>
          </section>
        </div>
      }
    </main>
  `,
  styles: `
    .wrap { width: min(880px, 100% - 32px); margin-inline: auto; }
    .topo { border-bottom: 1px solid var(--line); }
    .topo-in { display: flex; justify-content: space-between; align-items: center; padding: 14px 0; gap: 12px; }
    .marca { font-family: var(--display); font-size: 24px; font-weight: 700; color: var(--ink); text-decoration: none; }
    .marca em { color: var(--accent); }
    .corpo { padding: 32px 0 60px; display: grid; gap: 24px; }
    .sobre { color: var(--herb); font-weight: 800; letter-spacing: .08em; text-transform: uppercase; font-size: 13px; margin: 0 0 8px; }
    .cab h1 { font-size: clamp(32px, 5vw, 46px); }
    .lead { color: var(--muted); font-size: 17px; margin: 10px 0 0; }
    .trilha { list-style: none; margin: 0; padding: 20px; display: grid; grid-template-columns: repeat(4, 1fr); gap: 8px; background: var(--card); border: 1.5px solid var(--line); border-radius: var(--radius); }
    .trilha li { display: grid; gap: 10px; justify-items: start; position: relative; color: var(--muted); }
    .trilha li::before { content: ''; position: absolute; left: 34px; right: -8px; top: 13px; height: 3px; background: var(--line); }
    .trilha li:last-child::before { display: none; }
    .trilha li.feito::before { background: var(--herb); }
    .trilha li.atual::before { background: var(--line); }
    .bola { position: relative; z-index: 1; width: 28px; height: 28px; border-radius: 50%; border: 3px solid var(--line); background: var(--card); display: grid; place-items: center; font-size: 14px; font-weight: 800; color: #fff; }
    .feito .bola { background: var(--herb); border-color: var(--herb); }
    .atual .bola { background: var(--accent); border-color: var(--accent); box-shadow: 0 0 0 6px #fbe5de; }
    .tx { display: grid; }
    .tx strong { color: var(--ink); font-size: 15px; }
    .atual .tx strong { color: var(--accent); }
    .tx small { font-size: 13px; }
    .grade { display: grid; grid-template-columns: 1.2fr 1fr; gap: 16px; align-items: start; }
    .caixa { background: var(--card); border: 1.5px solid var(--line); border-radius: var(--radius); padding: 20px; display: grid; gap: 10px; }
    .caixa h2 { font-size: 22px; }
    .caixa p { margin: 0; }
    .linha { display: flex; justify-content: space-between; gap: 12px; }
    .linha > span:first-child { display: grid; }
    .linha small { color: var(--muted); }
    .fina { color: var(--muted); font-size: 15px; }
    .tot { font-size: 19px; border-top: 1.5px solid var(--line); padding-top: 10px; }
    .nota { color: var(--muted); font-size: 14px; }
    .btn-zap { justify-self: start; }
    @media (max-width: 700px) {
      .grade { grid-template-columns: 1fr; }
      .trilha { grid-template-columns: 1fr; gap: 0; }
      .trilha li { grid-template-columns: auto 1fr; align-items: center; padding: 8px 0; }
      .trilha li::before { left: 13px; right: auto; top: 36px; bottom: -8px; width: 3px; height: auto; }
    }
  `,
})
export class PedidoComponent {
  private api = inject(ApiService);
  readonly codigo = input.required<string>();
  readonly reais = reais;
  readonly rotuloPagamento = rotuloPagamento;
  p = signal<Pedido | null>(null);
  erro = signal<string | null>(null);

  constructor() {
    const carregar = () => this.api.pedido(this.codigo()).subscribe({
      next: p => { this.p.set(p); this.erro.set(null); },
      error: e => { if (!this.p()) this.erro.set(e?.status === 404 ? 'Não encontramos esse pedido. Confira o código.' : mensagemDeErro(e)); },
    });
    queueMicrotask(carregar);
    const id = setInterval(() => { const s = this.p()?.status; if (s !== 'Entregue' && s !== 'Cancelado') carregar(); }, 10000);
    inject(DestroyRef).onDestroy(() => clearInterval(id));
  }

  titulo = computed(() => {
    const p = this.p();
    if (!p) return '';
    return {
      Recebido: 'Recebemos seu pedido!', EmPreparo: 'Sua pizza está no forno.', Pronto: 'Pronto para retirar!',
      SaiuParaEntrega: 'Saiu para entrega!', Entregue: 'Pedido entregue. Bom apetite!', Cancelado: 'Pedido cancelado.',
    }[p.status];
  });
  previsao = computed(() => { const p = this.p(); return p ? somarMin(p.criadoEm, p.previsaoMin) : ''; });

  etapas = computed(() => {
    const p = this.p();
    if (!p) return [];
    const ordem = ['Recebido', 'EmPreparo', p.tipo === 'Entrega' ? 'SaiuParaEntrega' : 'Pronto', 'Entregue'];
    const idx = p.status === 'Cancelado' ? -1 : ordem.indexOf(p.status);
    const horas = [p.criadoEm, p.preparoEm, p.prontoEm, p.entregueEm];
    const rot = ['Recebido', 'No forno', p.tipo === 'Entrega' ? 'Saiu para entrega' : 'Pronto para retirar', p.tipo === 'Entrega' ? 'Entregue' : 'Retirado'];
    return ordem.map((_, i) => ({ rotulo: rot[i], hora: hora(horas[i]), feito: i <= idx, atual: i === idx && p.status !== 'Entregue' }));
  });

  whats = computed(() => {
    const p = this.p();
    if (!p) return '';
    const linhas = p.itens.map(i => `• ${i.quantidade}× ${i.produto} (${i.variacao})`).join('\n');
    const txt = `Olá! Fiz o pedido #${p.numero} (código ${p.codigo}) pelo site:\n${linhas}\nTotal: ${reais(p.total)} · ${rotuloPagamento(p.pagamento)}\nNome: ${p.cliente}`;
    return `https://wa.me/${WHATS_LOJA}?text=${encodeURIComponent(txt)}`;
  });
}
