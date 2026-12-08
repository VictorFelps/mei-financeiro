import { useCallback, useEffect, useState } from 'react';
import { api } from '../services/api';
import type { Categoria, Transacao, TransacaoCreate } from '../types';
import TransacaoForm from '../components/TransacaoForm';
import TransacaoTable from '../components/TransacaoTable';
import ImportacaoCsv from '../components/ImportacaoCsv';

function mesAtual(): { inicio: string; fim: string } {
  const hoje = new Date();
  const ano = hoje.getFullYear();
  const mes = String(hoje.getMonth() + 1).padStart(2, '0');
  const ultimoDia = new Date(ano, hoje.getMonth() + 1, 0).getDate();
  return { inicio: `${ano}-${mes}-01`, fim: `${ano}-${mes}-${ultimoDia}` };
}

export default function Transacoes() {
  const [transacoes, setTransacoes] = useState<Transacao[]>([]);
  const [categorias, setCategorias] = useState<Categoria[]>([]);
  const [erro, setErro] = useState('');
  const [editando, setEditando] = useState<Transacao | null>(null);

  // Filtros (começam no mês atual).
  const [inicio, setInicio] = useState(() => mesAtual().inicio);
  const [fim, setFim] = useState(() => mesAtual().fim);
  const [tipo, setTipo] = useState('');
  const [categoriaId, setCategoriaId] = useState('');

  const carregar = useCallback(async () => {
    try {
      const [listaTransacoes, listaCategorias] = await Promise.all([
        api.listarTransacoes({
          inicio: inicio || undefined,
          fim: fim || undefined,
          tipo: tipo || undefined,
          categoriaId: categoriaId ? Number(categoriaId) : undefined,
        }),
        api.listarCategorias(),
      ]);
      setTransacoes(listaTransacoes);
      setCategorias(listaCategorias);
    } catch (e) {
      setErro(e instanceof Error ? e.message : 'Erro ao carregar as transações.');
    }
  }, [inicio, fim, tipo, categoriaId]);

  useEffect(() => {
    void carregar();
  }, [carregar]);

  async function salvar(dados: TransacaoCreate) {
    if (editando) {
      await api.atualizarTransacao(editando.id, dados);
      setEditando(null);
    } else {
      await api.criarTransacao(dados);
    }
    await carregar();
  }

  async function excluir(id: number) {
    await api.excluirTransacao(id);
    if (editando?.id === id) setEditando(null);
    await carregar();
  }

  function limparFiltros() {
    const mes = mesAtual();
    setInicio(mes.inicio);
    setFim(mes.fim);
    setTipo('');
    setCategoriaId('');
  }

  return (
    <div>
      <div className="titulo-pagina">
        <h2>Transações</h2>
        <p className="texto-mudo">Receitas e despesas, com filtros, edição e importação de extrato.</p>
      </div>
      {erro && <p className="erro">{erro}</p>}

      <TransacaoForm
        categorias={categorias}
        onSalvar={salvar}
        editando={editando}
        onCancelarEdicao={() => setEditando(null)}
      />

      <section className="card filtros">
        <h3>Filtros</h3>
        <div className="grade-filtros">
          <label>
            De
            <input type="date" value={inicio} onChange={(e) => setInicio(e.target.value)} />
          </label>
          <label>
            Até
            <input type="date" value={fim} onChange={(e) => setFim(e.target.value)} />
          </label>
          <label>
            Tipo
            <select value={tipo} onChange={(e) => setTipo(e.target.value)}>
              <option value="">Todos</option>
              <option value="Receita">Receita</option>
              <option value="Despesa">Despesa</option>
            </select>
          </label>
          <label>
            Categoria
            <select value={categoriaId} onChange={(e) => setCategoriaId(e.target.value)}>
              <option value="">Todas</option>
              {categorias.map((c) => (
                <option key={c.id} value={c.id}>
                  {c.nome} ({c.tipo})
                </option>
              ))}
            </select>
          </label>
          <button type="button" className="secundario" onClick={limparFiltros}>
            Limpar filtros
          </button>
        </div>
      </section>

      <TransacaoTable transacoes={transacoes} onExcluir={excluir} onEditar={setEditando} />

      <ImportacaoCsv onImportado={carregar} />
    </div>
  );
}
