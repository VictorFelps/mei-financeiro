import { useRef, useState } from 'react';
import { api } from '../services/api';
import type { ImportacaoPreview } from '../types';
import { formatarBRL, formatarData } from '../utils/formatar';

const MODELO_CSV =
  'descricao;valor;tipo;data;categoria\n' +
  'Venda de bolo;150,00;Receita;05/11/2026;Vendas\n' +
  'Aluguel da loja;800,00;Despesa;01/11/2026;Aluguel\n';

interface Props {
  /** Chamado após uma importação confirmada, para recarregar a lista. */
  onImportado: () => Promise<void>;
}

export default function ImportacaoCsv({ onImportado }: Props) {
  const [arquivo, setArquivo] = useState<File | null>(null);
  const [preview, setPreview] = useState<ImportacaoPreview | null>(null);
  const [erro, setErro] = useState('');
  const [mensagem, setMensagem] = useState('');
  const [analisando, setAnalisando] = useState(false);
  const [confirmando, setConfirmando] = useState(false);
  const inputRef = useRef<HTMLInputElement>(null);

  function baixarModelo() {
    const url = URL.createObjectURL(new Blob([MODELO_CSV], { type: 'text/csv' }));
    const a = document.createElement('a');
    a.href = url;
    a.download = 'modelo-extrato.csv';
    a.click();
    URL.revokeObjectURL(url);
  }

  function escolherArquivo(evento: React.ChangeEvent<HTMLInputElement>) {
    const selecionado = evento.target.files?.[0] ?? null;
    setArquivo(selecionado);
    setPreview(null);
    setErro('');
    setMensagem('');
  }

  async function analisar() {
    if (!arquivo) {
      setErro('Escolha um arquivo .csv para analisar.');
      return;
    }
    setErro('');
    setMensagem('');
    setAnalisando(true);
    try {
      setPreview(await api.preVisualizarImportacao(arquivo));
    } catch (e) {
      setErro(e instanceof Error ? e.message : 'Não foi possível analisar o CSV.');
    } finally {
      setAnalisando(false);
    }
  }

  async function confirmar() {
    if (!preview) return;
    setErro('');
    setConfirmando(true);
    try {
      const linhas = preview.linhas
        .filter((l) => l.status === 'Importar' && l.categoriaId !== null)
        .map((l) => ({
          descricao: l.descricao,
          valor: l.valor,
          tipo: l.tipo,
          data: l.data,
          categoriaId: l.categoriaId as number,
        }));
      const resultado = await api.confirmarImportacao(linhas);
      const partes = [`${resultado.importadas} importada(s)`];
      if (resultado.duplicadas > 0) partes.push(`${resultado.duplicadas} duplicada(s) ignorada(s)`);
      if (resultado.erros.length > 0) {
        partes.push(`${resultado.erros.length} com erro: ${resultado.erros.map((e) => e.descricao).join(', ')}`);
      }
      setMensagem(`Importação concluída: ${partes.join(' · ')}.`);
      setPreview(null);
      setArquivo(null);
      if (inputRef.current) inputRef.current.value = '';
      await onImportado();
    } catch (e) {
      setErro(e instanceof Error ? e.message : 'Não foi possível confirmar a importação.');
    } finally {
      setConfirmando(false);
    }
  }

  return (
    <section className="card bloco-importacao">
      <h3>Importar extrato (CSV)</h3>
      <p className="texto-mudo">
        Envie o extrato do banco em CSV. Primeiro você vê a pré-visualização — o que vai
        ser importado, o que já existe (duplicado) e o que tem erro — e só depois confirma.
        Formato: <code>descricao;valor;tipo;data;categoria</code> — tipo é Receita ou
        Despesa, data é DD/MM/AAAA e a categoria em branco usa a padrão do tipo.
      </p>
      <div className="linha-importacao">
        <input
          ref={inputRef}
          type="file"
          accept=".csv,text/csv"
          onChange={escolherArquivo}
          aria-label="Arquivo CSV do extrato"
        />
        <button type="button" onClick={() => void analisar()} disabled={!arquivo || analisando}>
          {analisando ? 'Analisando...' : 'Analisar arquivo'}
        </button>
        <button type="button" className="secundario" onClick={baixarModelo}>
          Baixar modelo CSV
        </button>
      </div>
      {erro && <p className="erro">{erro}</p>}
      {mensagem && <p className="sucesso">{mensagem}</p>}

      {preview && (
        <div>
          <p className="resumo-importacao">
            <span className="badge badge-importar">{preview.paraImportar} para importar</span>{' '}
            <span className="badge badge-duplicada">{preview.duplicadas} duplicada(s)</span>{' '}
            <span className="badge badge-erro">{preview.comErro} com erro</span>{' '}
            <span className="texto-mudo">de {preview.totalLinhas} linha(s) no arquivo.</span>
          </p>
          <div className="tabela-responsiva">
            <table>
              <thead>
                <tr>
                  <th>Descrição</th>
                  <th>Valor</th>
                  <th>Tipo</th>
                  <th>Data</th>
                  <th>Categoria</th>
                  <th>Status</th>
                  <th>Motivo</th>
                </tr>
              </thead>
              <tbody>
                {preview.linhas.map((l) => (
                  <tr key={l.numero}>
                    <td>{l.descricao || '—'}</td>
                    <td className={l.tipo === 'Receita' ? 'positivo' : 'negativo'}>
                      {l.descricao ? formatarBRL(l.valor) : '—'}
                    </td>
                    <td>
                      {l.descricao && (
                        <span className={`badge ${l.tipo === 'Receita' ? 'badge-receita' : 'badge-despesa'}`}>
                          {l.tipo}
                        </span>
                      )}
                    </td>
                    <td>{l.descricao ? formatarData(l.data) : '—'}</td>
                    <td>{l.categoriaNome || '—'}</td>
                    <td>
                      <span
                        className={`badge ${
                          l.status === 'Importar'
                            ? 'badge-importar'
                            : l.status === 'Duplicada'
                              ? 'badge-duplicada'
                              : 'badge-erro'
                        }`}
                      >
                        {l.status === 'Importar'
                          ? 'Vai importar'
                          : l.status === 'Duplicada'
                            ? 'Duplicada'
                            : 'Erro'}
                      </span>
                    </td>
                    <td className="texto-mudo">{l.motivo ?? '—'}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <div className="acoes-importacao">
            <button
              type="button"
              onClick={() => void confirmar()}
              disabled={preview.paraImportar === 0 || confirmando}
            >
              {confirmando ? 'Importando...' : `Confirmar importação (${preview.paraImportar})`}
            </button>
            <button
              type="button"
              className="secundario"
              onClick={() => {
                setPreview(null);
                setArquivo(null);
                if (inputRef.current) inputRef.current.value = '';
              }}
            >
              Cancelar
            </button>
          </div>
        </div>
      )}
    </section>
  );
}
