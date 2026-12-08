import type { Transacao } from '../types';
import { formatarBRL, formatarData } from '../utils/formatar';

interface Props {
  transacoes: Transacao[];
  onExcluir: (id: number) => Promise<void>;
  onEditar: (transacao: Transacao) => void;
}

export default function TransacaoTable({ transacoes, onExcluir, onEditar }: Props) {
  if (transacoes.length === 0) {
    return (
      <div className="vazio">
        <strong>Nenhuma transação por aqui.</strong>
        <span>Adicione a primeira no formulário acima ou importe um extrato em CSV.</span>
      </div>
    );
  }

  return (
    <div className="tabela-responsiva">
      <table>
        <thead>
          <tr>
            <th>Data</th>
            <th>Descrição</th>
            <th>Categoria</th>
            <th>Tipo</th>
            <th className="valor">Valor</th>
            <th aria-label="Ações"></th>
          </tr>
        </thead>
        <tbody>
          {transacoes.map((t) => (
            <tr key={t.id}>
              <td>{formatarData(t.data)}</td>
              <td>{t.descricao}</td>
              <td>{t.categoriaNome}</td>
              <td>
                <span className={`badge ${t.tipo === 'Receita' ? 'badge-receita' : 'badge-despesa'}`}>
                  {t.tipo}
                </span>
              </td>
              <td className={`valor ${t.tipo === 'Receita' ? 'positivo' : 'negativo'}`}>
                {t.tipo === 'Receita' ? '+' : '−'} {formatarBRL(t.valor)}
              </td>
              <td className="acoes-linha">
                <button className="secundario" type="button" onClick={() => onEditar(t)}>
                  Editar
                </button>{' '}
                <button className="perigo" type="button" onClick={() => void onExcluir(t.id)}>
                  Excluir
                </button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
