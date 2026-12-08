import { useCallback, useEffect, useState } from 'react';
import { api } from '../services/api';
import type { Categoria, CategoriaCreate } from '../types';

export default function Categorias() {
  const [categorias, setCategorias] = useState<Categoria[]>([]);
  const [nome, setNome] = useState('');
  const [tipo, setTipo] = useState<'Receita' | 'Despesa'>('Despesa');
  const [erro, setErro] = useState('');

  const carregar = useCallback(async () => {
    try {
      setCategorias(await api.listarCategorias());
    } catch (e) {
      setErro(e instanceof Error ? e.message : 'Erro ao carregar as categorias.');
    }
  }, []);

  useEffect(() => {
    void carregar();
  }, [carregar]);

  async function criar(evento: React.FormEvent) {
    evento.preventDefault();
    setErro('');
    if (!nome.trim()) {
      setErro('Informe o nome da categoria.');
      return;
    }
    try {
      const dados: CategoriaCreate = { nome: nome.trim(), tipo };
      await api.criarCategoria(dados);
      setNome('');
      await carregar();
    } catch (e) {
      setErro(e instanceof Error ? e.message : 'Não foi possível criar a categoria.');
    }
  }

  async function excluir(id: number) {
    try {
      await api.excluirCategoria(id);
      await carregar();
    } catch (e) {
      setErro(e instanceof Error ? e.message : 'Não foi possível excluir a categoria.');
    }
  }

  return (
    <div>
      <h2>Categorias</h2>
      {erro && <p className="erro">{erro}</p>}
      <form onSubmit={criar}>
        <input placeholder="Nome da categoria" value={nome} onChange={(e) => setNome(e.target.value)} />
        <select value={tipo} onChange={(e) => setTipo(e.target.value as 'Receita' | 'Despesa')}>
          <option value="Despesa">Despesa</option>
          <option value="Receita">Receita</option>
        </select>
        <button type="submit">Criar categoria</button>
      </form>
      <div className="tabela-responsiva">
        <table>
          <thead>
            <tr>
              <th>Nome</th>
              <th>Tipo</th>
              <th></th>
            </tr>
          </thead>
          <tbody>
            {categorias.map((c) => (
              <tr key={c.id}>
                <td>{c.nome}</td>
                <td>
                  <span className={`badge ${c.tipo === 'Receita' ? 'badge-receita' : 'badge-despesa'}`}>
                    {c.tipo}
                  </span>
                </td>
                <td className="acoes-linha">
                  <button className="perigo" type="button" onClick={() => void excluir(c.id)}>
                    Excluir
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      {categorias.length === 0 && (
        <div className="vazio">
          <strong>Nenhuma categoria ainda.</strong>
          <span>Crie a primeira no formulário acima.</span>
        </div>
      )}
    </div>
  );
}
