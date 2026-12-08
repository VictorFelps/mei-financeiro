import { Bar, BarChart, CartesianGrid, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts';
import { formatarBRL } from '../utils/formatar';

interface Props {
  dados: Record<string, number>;
}

/** Gráfico de barras com as despesas agrupadas por categoria. */
export default function GraficoPorCategoria({ dados }: Props) {
  const entradas = Object.entries(dados).map(([categoria, valor]) => ({ categoria, valor }));

  if (entradas.length === 0) {
    return <p>Sem despesas neste período para exibir no gráfico.</p>;
  }

  return (
    <div style={{ width: '100%', height: 300 }}>
      <ResponsiveContainer>
        <BarChart data={entradas}>
          <CartesianGrid strokeDasharray="3 3" stroke="#e2e8f0" />
          <XAxis dataKey="categoria" tick={{ fontSize: 12 }} />
          <YAxis tickFormatter={(v: number) => formatarBRL(v)} tick={{ fontSize: 12 }} width={110} />
          <Tooltip formatter={(v: number | string) => [formatarBRL(Number(v)), 'Despesas']} />
          <Bar dataKey="valor" fill="#16a34a" radius={[6, 6, 0, 0]} />
        </BarChart>
      </ResponsiveContainer>
    </div>
  );
}
