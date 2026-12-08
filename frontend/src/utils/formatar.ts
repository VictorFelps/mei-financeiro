/** Formatação pt-BR centralizada: todo valor em dinheiro passa por aqui. */
export function formatarBRL(valor: number): string {
  return valor.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' });
}

/** "2026-11-05" -> "05/11/2026" (sem o desvio de fuso do `new Date`). */
export function formatarData(dataIso: string): string {
  const [ano, mes, dia] = dataIso.split('-');
  if (!ano || !mes || !dia) return dataIso;
  return `${dia}/${mes}/${ano}`;
}

/** "dezembro de 2026" para um ano/mês. */
export function nomeDoMes(ano: number, mes: number): string {
  return new Date(ano, mes - 1, 1).toLocaleDateString('pt-BR', {
    month: 'long',
    year: 'numeric',
  });
}
