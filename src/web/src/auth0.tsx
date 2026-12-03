import { Auth0Provider, useAuth0 } from "@auth0/auth0-react";
import { ReactNode, useEffect, useState } from "react";
import { Navigate, useNavigate } from "react-router-dom";
import { api, setAccessTokenProvider } from "./api";
import AdminPage from "./pages/AdminPage";
import type { PublisherAccount } from "./types";

const domain = import.meta.env.VITE_AUTH0_DOMAIN;
const clientId = import.meta.env.VITE_AUTH0_CLIENT_ID;
const audience = import.meta.env.VITE_AUTH0_AUDIENCE;

export const auth0Configured = Boolean(domain && clientId && audience);
export const auth0ConfigurationPresent = Boolean(domain || clientId || audience);

export function AuthenticationProvider({ children }: { children: ReactNode }) {
  const navigate = useNavigate();

  if (!auth0Configured) {
    return children;
  }

  return (
    <Auth0Provider
      domain={domain}
      clientId={clientId}
      authorizationParams={{
        audience,
        scope: "openid profile email",
        ui_locales: "fr-FR"
      }}
      onRedirectCallback={(appState) =>
        navigate(appState?.returnTo ?? window.location.pathname)
      }
    >
      {children}
    </Auth0Provider>
  );
}

export function Auth0LoginPage() {
  const { isAuthenticated, isLoading, loginWithRedirect } = useAuth0();

  if (isAuthenticated) {
    return <Navigate to="/admin" replace />;
  }

  return (
    <section className="stack card" style={{ maxWidth: 420 }}>
      <h1>Connexion au panneau</h1>
      <p className="meta">Authentification sécurisée</p>
      {isLoading ? (
        <p>Chargement…</p>
      ) : (
        <button
          className="primary"
          onClick={() =>
            loginWithRedirect({
              appState: { returnTo: "/admin" },
              authorizationParams: {
                redirect_uri: window.location.origin
              }
            })
          }
        >
          Se connecter
        </button>
      )}
    </section>
  );
}

export function Auth0AdminGuard({ children }: { children: ReactNode }) {
  const { isAuthenticated, isLoading } = useAuth0();

  if (isLoading) {
    return <p>Vérification de la session…</p>;
  }

  return isAuthenticated ? children : <Navigate to="/admin/connexion" replace />;
}

export function Auth0AdminPage() {
  const { getAccessTokenSilently, logout, user } = useAuth0();
  const [account, setAccount] = useState<PublisherAccount | null>(null);
  const [accessError, setAccessError] = useState("");

  useEffect(() => {
    let active = true;
    setAccessTokenProvider(async () => (await getAccessTokenSilently()) ?? null);
    api<PublisherAccount>("/api/publisher-accounts/me", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({
        email: user?.email ?? null,
        displayName: user?.name ?? null
      })
    })
      .then((result) => {
        if (active) setAccount(result);
      })
      .catch((error: unknown) => {
        if (active) {
          setAccessError(error instanceof Error ? error.message : "Impossible de vérifier les accès.");
        }
      });

    return () => {
      active = false;
      setAccessTokenProvider(null);
    };
  }, [getAccessTokenSilently, user?.email, user?.name]);

  const onLogout = () =>
    logout({ logoutParams: { returnTo: window.location.origin } });

  if (accessError) {
    return (
      <section className="stack card">
        <h1>Vérification des accès impossible</h1>
        <p>{accessError}</p>
        <button type="button" onClick={onLogout}>Se déconnecter</button>
      </section>
    );
  }

  if (!account) {
    return <p>Vérification des autorisations…</p>;
  }

  if (account.status !== "Active") {
    return (
      <section className="stack card">
        <h1>{account.status === "Pending" ? "Compte en attente d’approbation" : "Compte suspendu"}</h1>
        <p>Un superutilisateur doit approuver ce compte et lui attribuer ses paroisses.</p>
        <button type="button" onClick={onLogout}>Se déconnecter</button>
      </section>
    );
  }

  return (
    <AdminPage
      onLogout={onLogout}
      access={account}
    />
  );
}
