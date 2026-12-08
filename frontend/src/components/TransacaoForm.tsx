import { useEffect, useState } from 'react';
import type { Categoria, Transacao, TransacaoCreate } from '../types';

interface Props {
  categorias: Categoria[];
  onSalvar: (dados: TransacaoCreate) => Promise<void>;
  /** Quando definida, o formulário vira edição dessa transação. */
  editando?: Transacao | null;
  onCancelarEdicao?: () => void;
}

export default function TransacaoForm({ categorias, onSalvar, editando, onCancelarEdicao }: Props) {
  const [descricao, setDescricao] = useState('');
  const [valor, setValor] = useState('');
  const [tipo, setTipo] = useState<'Receita' | 'Despesa'>('Despesa');
  const [data, setData] = useState(() => new Date().toISOString().slice(0, 10));
  const [categoriaId, setCategoriaId] = useState('');
  const [erro, setErro] = useState('');

  // Ao entrar em modo de edição, preenche o formulário com a transação.
  useEffect(() => {
    if (editando) {
      setDescricao(editando.descricao);
      setValor(String(editando.valor).replace('.', ','));
      setTipo(editando.tipo);
      setData(editando.data);
      setCategoriaId(String(editando.categoriaId));
    } else {
      setDescricao('');
      setValor('');
      setCategoriaId('');
      setData(new Date().toISOString().slice(0, 10));
    }
    setErro('');
  }, [editando]);

  const categoriasDoTipo = categorias.filter((c) => c.tipo === tipo);

  async function enviar(evento: React.FormEvent) {
    evento.preventDefault();
    setErro('');

    const valorNumerico = Number(valor.replace(',', '.'));
    if (!descricao.trim() || !valorNumerico || valorNumerico <= 0 || !categoriaId) {
      setErro('Preencha descrição, um valor maior que zero e uma categoria.');
      return;
    }

    try {
      await onSalvar({
        descricao: descricao.trim(),
        valor: valorNumerico,
        tipo,
        data,
        categoriaId: Number(categoriaId),
      });
      setDescricao('');
      setValor('');
      setCategoriaId('');
    } catch (e) {
      setErro(e instanceof Error ? e.message : 'Não foi possível salvar a transação.');
    }
  }

  return (
    <form className="form-transacao" onSubmit={enviar}>
      <h3>{editando ? 'Editar transação' : 'Nova transação'}</h3>
      <div className="grade-form">
        <label>
          Descrição
          <input
            placeholder="Descrição (ex.: Aluguel da loja)"
            value={descricao}
            onChange={(e) => setDescricao(e.target.value)}
          />
        </label>
        <label>
          Valor (R$)
          <input
            placeholder="850,00"
            inputMode="decimal"
            value={valor}
            onChange={(e) => setValor(e.target.value)}
          />
        </label>
        <label>
          Tipo
          <select value={tipo} onChange={(e) => { setTipo(e.target.value as 'Receita' | 'Despesa'); setCategoriaId(''); }}>
            <option value="Despesa">Despesa</option>
            <option value="Receita">Receita</option>
          </select>
        </label>
        <label>
          Data
          <input type="date" value={data} onChange={(e) => setData(e.target.value)} />
        </label>
        <label>
          Categoria
          <select value={categoriaId} onChange={(e) => setCategoriaId(e.target.value)}>
            <option value="">Categoria...</option>
            {categoriasDoTipo.map((c) => (
              <option key={c.id} value={c.id}>{c.nome}</option>
            ))}
          </select>
        </label>
      </div>
      <div className="acoes-form">
        <button type="submit">{editando ? 'Salvar alterações' : 'Adicionar'}</button>
        {editando && onCancelarEdicao && (
          <button type="button" className="secundario" onClick={onCancelarEdicao}>
            Cancelar edição
          </button>
        )}
      </div>
      {erro && <p className="erro">{erro}</p>}
    </form>
  );
}
