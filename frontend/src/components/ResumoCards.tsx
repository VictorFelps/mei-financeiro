import type { DashboardResumo } from '../types';
import { formatarBRL } from '../utils/formatar';

export default function ResumoCards({ resumo }: { resumo: DashboardResumo }) {
  return (
    <section className="cards">
      <div className="card card-destaque">
        <h3>Saldo do período</h3>
        <strong className={resumo.saldo >= 0 ? 'positivo' : 'negativo'}>{formatarBRL(resumo.saldo)}</strong>
      </div>
      <div className="card">
        <h3>Receitas</h3>
        <strong className="positivo">{formatarBRL(resumo.totalReceitas)}</strong>
      </div>
      <div className="card">
        <h3>Despesas</h3>
        <strong className="negativo">{formatarBRL(resumo.totalDespesas)}</strong>
      </div>
      <div className="card">
        <h3>Transações</h3>
        <strong>{resumo.quantidadeTransacoes}</strong>
      </div>
    </section>
  );
}
