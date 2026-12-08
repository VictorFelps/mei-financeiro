import type {
  Categoria,
  CategoriaCreate,
  DashboardResumo,
  ImportacaoLinhaConfirmar,
  ImportacaoPreview,
  ImportacaoResultado,
  Transacao,
  TransacaoCreate,
} from '../types';

// URL base da API: variável de ambiente (VITE_API_URL) ou string vazia,
// que usa o proxy do Vite em desenvolvimento (ver vite.config.ts).
const API_URL = import.meta.env.VITE_API_URL ?? '';

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const resposta = await fetch(`${API_URL}${path}`, {
    headers: { 'Content-Type': 'application/json', ...(init?.headers ?? {}) },
    ...init,
  });

  if (!resposta.ok) {
    const texto = await resposta.text();
    throw new Error(texto || `Erro ${resposta.status} ao chamar ${path}`);
  }

  if (resposta.status === 204) {
    return undefined as T;
  }

  return (await resposta.json()) as T;
}

export const api = {
  // --- Transações ---
  listarTransacoes: (params?: { inicio?: string; fim?: string; categoriaId?: number; tipo?: string }) => {
    const query = new URLSearchParams();
    if (params?.inicio) query.set('inicio', params.inicio);
    if (params?.fim) query.set('fim', params.fim);
    if (params?.categoriaId) query.set('categoriaId', String(params.categoriaId));
    if (params?.tipo) query.set('tipo', params.tipo);
    const sufixo = query.toString();
    return request<Transacao[]>(`/api/transacoes${sufixo ? `?${sufixo}` : ''}`);
  },

  criarTransacao: (dados: TransacaoCreate) =>
    request<Transacao>('/api/transacoes', {
      method: 'POST',
      body: JSON.stringify(dados),
    }),

  atualizarTransacao: (id: number, dados: TransacaoCreate) =>
    request<Transacao>(`/api/transacoes/${id}`, {
      method: 'PUT',
      body: JSON.stringify(dados),
    }),

  excluirTransacao: (id: number) =>
    request<void>(`/api/transacoes/${id}`, { method: 'DELETE' }),

  // --- Categorias ---
  listarCategorias: (tipo?: string) =>
    request<Categoria[]>(`/api/categorias${tipo ? `?tipo=${tipo}` : ''}`),

  criarCategoria: (dados: CategoriaCreate) =>
    request<Categoria>('/api/categorias', {
      method: 'POST',
      body: JSON.stringify(dados),
    }),

  excluirCategoria: (id: number) =>
    request<void>(`/api/categorias/${id}`, { method: 'DELETE' }),

  // --- Importação de CSV ---
  preVisualizarImportacao: async (arquivo: File) => {
    const form = new FormData();
    form.append('arquivo', arquivo);
    const resposta = await fetch('/api/transacoes/importar/preview', {
      method: 'POST',
      body: form,
    });
    if (!resposta.ok) {
      throw new Error((await resposta.text()) || `Erro ${resposta.status} ao analisar o CSV.`);
    }
    return (await resposta.json()) as ImportacaoPreview;
  },

  confirmarImportacao: (linhas: ImportacaoLinhaConfirmar[]) =>
    request<ImportacaoResultado>('/api/transacoes/importar/confirmar', {
      method: 'POST',
      body: JSON.stringify({ linhas }),
    }),

  // --- Dashboard ---
  resumoDashboard: (inicio?: string, fim?: string) => {
    const query = new URLSearchParams();
    if (inicio) query.set('inicio', inicio);
    if (fim) query.set('fim', fim);
    const sufixo = query.toString();
    return request<DashboardResumo>(`/api/dashboard/resumo${sufixo ? `?${sufixo}` : ''}`);
  },
};
