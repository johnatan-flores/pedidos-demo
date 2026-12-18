export const reais = (v: number) =>
  v.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL', minimumFractionDigits: v % 1 ? 2 : 0, maximumFractionDigits: 2 });

/** "2026-12-17T22:33:41" (horário da loja) em Date local, sem efeito de fuso. */
export function paraData(iso: string): Date {
  const [d, h] = iso.split('T');
  const [a, m, dia] = d.split('-').map(Number);
  const [hh, mm, ss] = (h ?? '00:00:00').split(':').map(Number);
  return new Date(a, m - 1, dia, hh, mm, ss || 0);
}
export const hora = (iso: string | null) => (iso ? iso.slice(11, 16) : '');
export function somarMin(iso: string, min: number) {
  const d = paraData(iso); d.setMinutes(d.getMinutes() + min);
  return `${String(d.getHours()).padStart(2, '0')}:${String(d.getMinutes()).padStart(2, '0')}`;
}
/** Minutos entre dois horários da loja. */
export const minutosEntre = (a: string, b: string) => Math.round((paraData(b).getTime() - paraData(a).getTime()) / 60000);

const SEMANA = ['dom', 'seg', 'ter', 'qua', 'qui', 'sex', 'sáb'];
export const semanaCurta = (iso: string) => SEMANA[paraData(iso).getDay()];

export const rotuloPagamento = (p: string) => ({ Pix: 'Pix', Cartao: 'Cartão na entrega', Dinheiro: 'Dinheiro' } as Record<string, string>)[p] ?? p;
