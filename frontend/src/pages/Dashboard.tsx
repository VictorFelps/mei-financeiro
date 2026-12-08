import { useEffect, useState } from 'react';
import { api } from '../services/api';
import type { DashboardResumo } from '../types';
import ResumoCards from '../components/ResumoCards';
import GraficoPorCategoria from '../components/GraficoPorCategoria';
import { nomeDoMes } from '../utils/formatar';

function limitesDoMes(ano: number, mes: number): { inicio: string; fim: string } {
  const ultimoDia = new Date(ano, mes, 0).getDate();
  const mm = String(mes).padStart(2, '0');
  return { inicio: `${ano}-${mm}-01`, fim: `${ano}-${mm}-${ultimoDia}` };
}

export default function Dashboard() {
  const hoje = new Date();
  const [ano, setAno] = useState(hoje.getFullYear());
  const [mes, setMes] = useState(hoje.getMonth() + 1);
  const [resumo, setResumo] = useState<DashboardResumo | null>(null);
  const [erro, setErro] = useState('');
  const [carregando, setCarregando] = useState(true);

  useEffect(() => {
    const { inicio, fim } = limitesDoMes(ano, mes);
    setCarregando(true);
    api
      .resumoDashboard(inicio, fim)
      .then(setResumo)
      .catch((e: unknown) => setErro(e instanceof Error ? e.message : 'Erro ao carregar o dashboard.'))
      .finally(() => setCarregando(false));
  }, [ano, mes]);

  function mudarMes(delta: number) {
    const data = new Date(ano, mes - 1 + delta, 1);
    setAno(data.getFullYear());
    setMes(data.getMonth() + 1);
  }

  function voltarAoMesAtual() {
    setAno(hoje.getFullYear());
    setMes(hoje.getMonth() + 1);
  }

  const ehMesAtual = ano === hoje.getFullYear() && mes === hoje.getMonth() + 1;

  if (erro) return <p className="erro">{erro}</p>;
  if (carregando || !resumo) return <p className="carregando">Carregando dashboard...</p>;

  return (
    <div>
      <div className="titulo-pagina">
        <h2>Dashboard</h2>
        <p className="texto-mudo">O dinheiro do seu MEI, mês a mês.</p>
      </div>

      <div className="navegacao-mes">
        <button type="button" className="secundario" onClick={() => mudarMes(-1)} aria-label="Mês anterior">
          ‹ Anterior
        </button>
        <strong>{nomeDoMes(ano, mes)}</strong>
        <button type="button" className="secundario" onClick={() => mudarMes(1)} aria-label="Próximo mês">
          Próximo ›
        </button>
        {!ehMesAtual && (
          <button type="button" className="secundario" onClick={voltarAoMesAtual}>
            Voltar ao mês atual
          </button>
        )}
      </div>

      <ResumoCards resumo={resumo} />
      <section className="card">
        <h3>Despesas por categoria — {nomeDoMes(ano, mes)}</h3>
        <GraficoPorCategoria dados={resumo.despesasPorCategoria} />
      </section>
    </div>
  );
}
