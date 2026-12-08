// Tipos espelhados nos DTOs da API (.NET). Manter sincronizado com
// backend/src/MeiFinanceiro.Api/Dtos/Dtos.cs.

export type TipoTransacao = 'Receita' | 'Despesa';

export interface Transacao {
  id: number;
  descricao: string;
  valor: number;
  tipo: TipoTransacao;
  data: string; // "2026-12-01"
  categoriaId: number;
  categoriaNome: string;
  criadoEm: string;
}

export interface TransacaoCreate {
  descricao: string;
  valor: number;
  tipo: TipoTransacao;
  data: string;
  categoriaId: number;
}

export interface Categoria {
  id: number;
  nome: string;
  tipo: TipoTransacao;
}

export interface CategoriaCreate {
  nome: string;
  tipo: TipoTransacao;
}

export interface DashboardResumo {
  saldo: number;
  totalReceitas: number;
  totalDespesas: number;
  despesasPorCategoria: Record<string, number>;
  quantidadeTransacoes: number;
}

export type StatusImportacao = 'Importar' | 'Duplicada' | 'Erro';

export interface ImportacaoPreviewLinha {
  numero: number;
  descricao: string;
  valor: number;
  tipo: TipoTransacao;
  data: string; // "2026-11-05"
  categoriaNome: string;
  categoriaId: number | null;
  status: StatusImportacao;
  motivo: string | null;
}

export interface ImportacaoPreview {
  totalLinhas: number;
  paraImportar: number;
  duplicadas: number;
  comErro: number;
  linhas: ImportacaoPreviewLinha[];
}

export interface ImportacaoLinhaConfirmar {
  descricao: string;
  valor: number;
  tipo: TipoTransacao;
  data: string;
  categoriaId: number;
}

export interface ImportacaoResultado {
  importadas: number;
  duplicadas: number;
  erros: { descricao: string; motivo: string }[];
}
