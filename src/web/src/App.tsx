import { useEffect, useState, type ReactNode } from "react";
import { Link, Navigate, Route, Routes } from "react-router-dom";
import { getToken, setToken } from "./api";
import {
  Auth0AdminGuard,
  Auth0AdminPage,
  auth0ConfigurationPresent,
  auth0Configured
} from "./auth0";
import AdminPage from "./pages/AdminPage";
import CalendarPage from "./pages/CalendarPage";
import FeedPage from "./pages/FeedPage";
import GalleryPage from "./pages/GalleryPage";
import HomePage from "./pages/HomePage";
import LoginPage from "./pages/LoginPage";
import ParishPage from "./pages/ParishPage";
import ParishesPage from "./pages/ParishesPage";
import PastoralePage from "./pages/PastoralePage";
import PostPage from "./pages/PostPage";

function Layout({ children }: { children: ReactNode }) {
  const [theme, setTheme] = useState<"forest" | "blue" | "terracotta">("forest");

  useEffect(() => {
    if (!import.meta.env.DEV) {
      return;
    }

    document.documentElement.dataset.theme = theme;
    return () => {
      delete document.documentElement.dataset.theme;
    };
  }, [theme]);

  return (
    <div className="shell">
      <header className="top">
        <Link className="brand" to="/">
          Unité pastorale
        </Link>
        <nav>
          <Link to="/">Accueil</Link>
          <Link to="/actualites">Actualités</Link>
          <Link to="/evenements">Événements</Link>
          <Link to="/documents">Documents</Link>
          <Link to="/photos">Photos</Link>
          <Link to="/calendrier">Calendrier</Link>
          <Link to="/paroisses">Paroisses</Link>
          <Link to="/pastorale">Pastorale</Link>
          <Link to="/admin">Publier</Link>
        </nav>
        {import.meta.env.DEV && (
          <details className="theme-picker">
            <summary>Thèmes</summary>
            <div className="theme-picker-menu" role="group" aria-label="Choisir un thème">
              <button type="button" aria-pressed={theme === "forest"} onClick={() => setTheme("forest")}>
                Vert forêt
              </button>
              <button type="button" aria-pressed={theme === "blue"} onClick={() => setTheme("blue")}>
                Bleu nuit
              </button>
              <button type="button" aria-pressed={theme === "terracotta"} onClick={() => setTheme("terracotta")}>
                Terre &amp; sauge
              </button>
            </div>
          </details>
        )}
      </header>
      {children}
      <footer>
        <div className="footer-grid">
          <div>
            <strong>Unité pastorale</strong>
            <p>
              Contact :{" "}
              <a href="mailto:uniteparoissiale.sn.sh@gmail.com">
                uniteparoissiale.sn.sh@gmail.com
              </a>
            </p>
            <p>Responsable : Monsieur l’Abbé Philippe Delaume</p>
            <p>Tél. : 04 226 45 68</p>
          </div>
          <div>
            <strong>Paroisses</strong>
            <p>Notre-Dame des Pauvres · Saint-François de Sales · Saint-Gilles</p>
            <p>Saint-Hubert · Saint-Nicolas</p>
          </div>
          <div>
            <strong>Contacts paroissiaux</strong>
            <p>Philippe Delaume : 04-226.45.68</p>
            <p>Pierre Verger : 0470-955.725</p>
            <p>Pierre-Yves Delfanne : 0456-951.716</p>
          </div>
        </div>
      </footer>
    </div>
  );
}

function RequireAdmin({ children }: { children: ReactNode }) {
  if (auth0Configured) {
    return <Auth0AdminGuard>{children}</Auth0AdminGuard>;
  }

  if (auth0ConfigurationPresent) {
    return <Navigate to="/admin/connexion" replace />;
  }

  if (!import.meta.env.DEV) {
    return <Navigate to="/admin/connexion" replace />;
  }

  if (!getToken()) {
    return <Navigate to="/admin/connexion" replace />;
  }
  return children;
}

function AdminPageRoute() {
  if (auth0Configured) {
    return <Auth0AdminPage />;
  }

  return (
    <AdminPage
      onLogout={() => {
        setToken(null);
        window.location.href = "/";
      }}
    />
  );
}

export default function App() {
  return (
    <Layout>
      <Routes>
        <Route path="/" element={<HomePage />} />
        <Route path="/paroisses" element={<ParishesPage />} />
        <Route path="/pastorale" element={<PastoralePage />} />
        <Route path="/parroquias/:slug" element={<ParishPage />} />
        <Route
          path="/actualites"
          element={<FeedPage type="News" title="Actualités" />}
        />
        <Route
          path="/evenements"
          element={<FeedPage type="Event" title="Événements" />}
        />
        <Route
          path="/documents"
          element={<FeedPage type="Document" title="Documents" />}
        />
        <Route path="/aviso/:slug" element={<PostPage />} />
        <Route path="/photos" element={<GalleryPage />} />
        <Route path="/calendrier" element={<CalendarPage />} />
        <Route path="/admin/connexion" element={<LoginPage />} />
        <Route
          path="/admin"
          element={
            <RequireAdmin>
              <AdminPageRoute />
            </RequireAdmin>
          }
        />
      </Routes>
    </Layout>
  );
}
