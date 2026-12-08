import { useEffect, useState } from 'react';
import { api } from '../services/api';
import type { DashboardResumo } from '../types';
import ResumoCards from '../components/ResumoCards';
import GraficoPorCategoria from '../components/GraficoPorCategoria';

function mesAtual(): { inicio: string; fim: string } {
  const hoje = new Date();
  const ano = hoje.getFullYear();
  const mes = String(hoje.getMonth() + 1).padStart(2, '0');
  const ultimoDia = new Date(ano, hoje.getMonth() + 1, 0).getDate();
  return { inicio: `${ano}-${mes}-01`, fim: `${ano}-${mes}-${ultimoDia}` };
}

export default function Relatorios() {
  const [inicio, setInicio] = useState(() => mesAtual().inicio);
  const [fim, setFim] = useState(() => mesAtual().fim);
  const [resumo, setResumo] = useState<DashboardResumo | null>(null);
  const [erro, setErro] = useState('');

  useEffect(() => {
    api
      .resumoDashboard(inicio, fim)
      .then(setResumo)
      .catch((e: unknown) => setErro(e instanceof Error ? e.message : 'Erro ao carregar o relatório.'));
  }, [inicio, fim]);

  return (
    <div>
      <h2>Relatórios por período</h2>
      <p>Relatório mensal por categoria — escolha o período para ver receitas, despesas e saldo.</p>
      <form
        onSubmit={(e) => e.preventDefault()}
      >
        <label>
          De{' '}
          <input type="date" value={inicio} onChange={(e) => setInicio(e.target.value)} />
        </label>
        <label>
          Até{' '}
          <input type="date" value={fim} onChange={(e) => setFim(e.target.value)} />
        </label>
      </form>
      {erro && <p className="erro">{erro}</p>}
      {resumo && (
        <>
          <ResumoCards resumo={resumo} />
          <h3>Despesas por categoria</h3>
          <GraficoPorCategoria dados={resumo.despesasPorCategoria} />
        </>
      )}
      <p>
        Para importar um extrato em CSV, use a seção de importação na página{' '}
        <strong>Transações</strong>: lá você vê a pré-visualização antes de confirmar.
      </p>
    </div>
  );
}
