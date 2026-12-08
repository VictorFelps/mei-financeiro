import { NavLink, Route, Routes } from 'react-router-dom';
import Dashboard from './pages/Dashboard';
import Transacoes from './pages/Transacoes';
import Categorias from './pages/Categorias';
import Relatorios from './pages/Relatorios';

export default function App() {
  return (
    <div className="app">
      <header className="header">
        <div className="marca">
          <span className="marca-simbolo">R$</span>
          <div>
            <h1>MEI Financeiro</h1>
            <span className="marca-subtitulo">O financeiro do seu negócio, sem complicação</span>
          </div>
        </div>
        <nav>
          <NavLink to="/" end>
            Dashboard
          </NavLink>
          <NavLink to="/transacoes">Transações</NavLink>
          <NavLink to="/categorias">Categorias</NavLink>
          <NavLink to="/relatorios">Relatórios</NavLink>
        </nav>
      </header>
      <main className="conteudo">
        <Routes>
          <Route path="/" element={<Dashboard />} />
          <Route path="/transacoes" element={<Transacoes />} />
          <Route path="/categorias" element={<Categorias />} />
          <Route path="/relatorios" element={<Relatorios />} />
        </Routes>
      </main>
      <footer className="rodape">
        MEI Financeiro · .NET 8 + React + PostgreSQL
      </footer>
    </div>
  );
}
