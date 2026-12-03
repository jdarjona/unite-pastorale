import { useEffect, useMemo, useState } from "react";
import { api } from "../api";
import { sortParishes } from "../parishSorting";
import type {
  Parish,
  PublisherAccount,
  PublisherAccountStatus
} from "../types";

type AccountDraft = {
  status: PublisherAccountStatus;
  parishIds: number[];
};

const statusLabels: Record<PublisherAccountStatus, string> = {
  Pending: "En attente",
  Active: "Actif",
  Suspended: "Suspendu"
};

function getInitials(account: PublisherAccount) {
  const name = account.displayName || account.email || "Utilisateur";
  return name
    .split(/[\s@.]+/)
    .filter(Boolean)
    .slice(0, 2)
    .map((part) => part[0].toLocaleUpperCase())
    .join("");
}

export default function PublisherAccountsPanel() {
  const [accounts, setAccounts] = useState<PublisherAccount[]>([]);
  const [parishes, setParishes] = useState<Parish[]>([]);
  const [drafts, setDrafts] = useState<Record<number, AccountDraft>>({});
  const [search, setSearch] = useState("");
  const [error, setError] = useState("");
  const [modalError, setModalError] = useState("");
  const [editingAccountId, setEditingAccountId] = useState<number | null>(null);
  const [loading, setLoading] = useState(true);
  const [savingId, setSavingId] = useState<number | null>(null);

  async function load() {
    setLoading(true);
    setError("");
    try {
      const [accountList, parishList] = await Promise.all([
        api<PublisherAccount[]>("/api/publisher-accounts"),
        api<Parish[]>("/api/parishes")
      ]);
      setAccounts(accountList);
      setParishes(sortParishes(parishList));
      setDrafts(Object.fromEntries(accountList.map((account) => [
        account.id,
        {
          status: account.status,
          parishIds: account.parishes.map((parish) => parish.id)
        }
      ])));
    } catch (loadError) {
      setError(loadError instanceof Error ? loadError.message : "Impossible de charger les comptes.");
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    void load();
  }, []);

  const visibleAccounts = useMemo(() => {
    const query = search.trim().toLocaleLowerCase();
    return accounts
      .filter((account) =>
        !query ||
        [account.displayName, account.email]
          .some((value) => value.toLocaleLowerCase().includes(query)))
      .sort((left, right) => {
        const statusOrder: Record<PublisherAccountStatus, number> = {
          Pending: 0,
          Active: 1,
          Suspended: 2
        };
        return statusOrder[left.status] - statusOrder[right.status] ||
          (left.displayName || left.email).localeCompare(right.displayName || right.email);
      });
  }, [accounts, search]);

  const editingAccount = accounts.find((account) => account.id === editingAccountId);
  const editingDraft = editingAccountId === null ? undefined : drafts[editingAccountId];
  const pendingCount = accounts.filter((account) => account.status === "Pending").length;
  const activeCount = accounts.filter((account) => account.status === "Active").length;

  function updateDraft(id: number, patch: Partial<AccountDraft>) {
    setDrafts((current) => ({
      ...current,
      [id]: { ...current[id], ...patch }
    }));
  }

  function openEditor(account: PublisherAccount, message = "") {
    setEditingAccountId(account.id);
    setModalError(message);
  }

  async function save(account: PublisherAccount, submittedDraft = drafts[account.id]) {
    if (!submittedDraft) return;

    setSavingId(account.id);
    setError("");
    setModalError("");
    try {
      await api(`/api/publisher-accounts/${account.id}`, {
        method: "PUT",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(submittedDraft)
      });
      setEditingAccountId(null);
      await load();
    } catch (saveError) {
      const message = saveError instanceof Error ? saveError.message : "Impossible d’enregistrer les accès.";
      setError(message);
      setModalError(message);
    } finally {
      setSavingId(null);
    }
  }

  function toggleParish(accountId: number, parishId: number) {
    const draft = drafts[accountId];
    if (!draft) return;
    const parishIds = draft.parishIds.includes(parishId)
      ? draft.parishIds.filter((id) => id !== parishId)
      : [...draft.parishIds, parishId];
    updateDraft(accountId, { parishIds });
  }

  function toggleAccountStatus(account: PublisherAccount) {
    if (account.role === "SuperAdmin") return;
    const draft = drafts[account.id];
    if (!draft) return;

    const nextStatus: PublisherAccountStatus =
      account.status === "Active" ? "Suspended" : "Active";
    if (nextStatus === "Active" && draft.parishIds.length === 0) {
      updateDraft(account.id, { status: "Active" });
      openEditor(account, "Attribuez au moins une paroisse avant d’activer ce compte.");
      return;
    }

    void save(account, { ...draft, status: nextStatus });
  }

  function closeEditor() {
    if (savingId !== null) return;
    setEditingAccountId(null);
    setModalError("");
  }

  return (
    <section className="users-admin-panel stack">
      <header className="users-admin-header">
        <div>
          <span className="kicker">Administration</span>
          <h2>Gestion des utilisateurs</h2>
          <p>Activez les comptes et attribuez les paroisses que chaque gestionnaire peut administrer.</p>
        </div>
        <button type="button" onClick={() => void load()} disabled={loading}>
          {loading ? "Actualisation…" : "Actualiser"}
        </button>
      </header>

      <div className="users-admin-stats" aria-label="Résumé des comptes">
        <div className="user-stat">
          <span>Comptes</span>
          <strong>{accounts.length}</strong>
        </div>
        <div className="user-stat user-stat-pending">
          <span>En attente</span>
          <strong>{pendingCount}</strong>
        </div>
        <div className="user-stat user-stat-active">
          <span>Actifs</span>
          <strong>{activeCount}</strong>
        </div>
      </div>

      <div className="users-admin-toolbar">
        <label className="user-search">
          <span>Rechercher un utilisateur</span>
          <input
            type="search"
            value={search}
            onChange={(event) => setSearch(event.target.value)}
            placeholder="Nom ou e-mail"
          />
        </label>
        <span className="user-result-count">
          {visibleAccounts.length} {visibleAccounts.length > 1 ? "comptes" : "compte"}
        </span>
      </div>

      {error && editingAccountId === null && <p className="modal-error" role="alert">{error}</p>}

      {loading && accounts.length === 0 ? (
        <p className="users-empty-state">Chargement des comptes…</p>
      ) : visibleAccounts.length === 0 ? (
        <div className="users-empty-state">
          <strong>{accounts.length === 0 ? "Aucun utilisateur pour le moment" : "Aucun résultat"}</strong>
          <p>
            {accounts.length === 0
              ? "Les nouveaux comptes apparaîtront ici après leur première connexion."
              : "Essayez une autre recherche."}
          </p>
        </div>
      ) : (
        <div className="users-table-wrap">
          <table className="users-table">
            <thead>
              <tr>
                <th scope="col">Utilisateur</th>
                <th scope="col">État</th>
                <th scope="col">Accès</th>
                <th scope="col">Actions</th>
              </tr>
            </thead>
            <tbody>
              {visibleAccounts.map((account) => {
                const isGlobalSuperAdmin = account.role === "SuperAdmin";
                return (
                  <tr key={account.id}>
                    <td>
                      <div className="users-table-identity">
                        <div className="publisher-avatar" aria-hidden="true">{getInitials(account)}</div>
                        <div className="publisher-account-identity">
                          <strong>{account.displayName || account.email || "Utilisateur"}</strong>
                          {account.email && <span>{account.email}</span>}
                        </div>
                      </div>
                    </td>
                    <td>
                      <span className={`account-status account-status-${account.status.toLowerCase()}`}>
                        {statusLabels[account.status]}
                      </span>
                    </td>
                    <td>
                      {isGlobalSuperAdmin ? (
                        <span className="global-role-label">SuperAdmin · Accès global</span>
                      ) : account.parishes.length > 0 ? (
                        <div className="user-parish-list">
                          {sortParishes(account.parishes).map((parish) => (
                            <span className="user-parish-chip" key={parish.id}>{parish.name}</span>
                          ))}
                        </div>
                      ) : (
                        <span className="user-no-parishes">Aucune paroisse attribuée</span>
                      )}
                    </td>
                    <td>
                      <div className="user-row-actions">
                        {isGlobalSuperAdmin ? (
                          <span className="user-global-role-hint">Compte administrateur global</span>
                        ) : (
                          <>
                            <button type="button" onClick={() => openEditor(account)}>
                              Modifier
                            </button>
                            <button
                              type="button"
                              className={account.status === "Active" ? "user-deactivate-button" : "user-activate-button"}
                              onClick={() => toggleAccountStatus(account)}
                              disabled={savingId === account.id}
                            >
                              {savingId === account.id
                                ? "…"
                                : account.status === "Active"
                                  ? "Désactiver"
                                  : "Activer"}
                            </button>
                          </>
                        )}
                      </div>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      )}

      {editingAccount && editingDraft && (
        <div className="modal-backdrop" onClick={closeEditor}>
          <section
            className="modal-card user-edit-modal"
            role="dialog"
            aria-modal="true"
            aria-labelledby="edit-user-title"
            onClick={(event) => event.stopPropagation()}
          >
            <header className="modal-header">
              <div>
                <span className="kicker">Compte gestionnaire</span>
                <h2 id="edit-user-title">Modifier l’utilisateur</h2>
              </div>
              <button type="button" className="close-button" onClick={closeEditor} aria-label="Fermer">
                ×
              </button>
            </header>

            <div className="user-edit-identity">
              <div className="publisher-avatar" aria-hidden="true">{getInitials(editingAccount)}</div>
              <div className="publisher-account-identity">
                <strong>{editingAccount.displayName || editingAccount.email || "Utilisateur"}</strong>
                {editingAccount.email && <span>{editingAccount.email}</span>}
              </div>
            </div>

            {modalError && <p className="modal-error" role="alert">{modalError}</p>}

            <label>
              État du compte
              <select
                value={editingDraft.status}
                onChange={(event) =>
                  updateDraft(editingAccount.id, {
                    status: event.target.value as PublisherAccountStatus
                  })
                }
              >
                <option value="Pending">En attente</option>
                <option value="Active">Actif</option>
                <option value="Suspended">Suspendu</option>
              </select>
            </label>

            <fieldset className="parish-assignment-fieldset">
              <legend>Paroisses autorisées</legend>
              <p>Sélectionnez les paroisses que cet utilisateur pourra gérer.</p>
              <div className="parish-assignment-grid">
                {parishes.map((parish) => (
                  <label className="parish-assignment-option" key={parish.id}>
                    <input
                      type="checkbox"
                      checked={editingDraft.parishIds.includes(parish.id)}
                      onChange={() => toggleParish(editingAccount.id, parish.id)}
                    />
                    <span>{parish.name}</span>
                  </label>
                ))}
              </div>
            </fieldset>

            {editingDraft.status === "Active" && editingDraft.parishIds.length === 0 && (
              <p className="account-validation-hint">Un compte actif doit avoir au moins une paroisse.</p>
            )}

            <footer className="modal-actions">
              <button type="button" onClick={closeEditor} disabled={savingId === editingAccount.id}>
                Annuler
              </button>
              <button
                type="button"
                className="primary"
                onClick={() => void save(editingAccount, editingDraft)}
                disabled={
                  savingId === editingAccount.id ||
                  (editingDraft.status === "Active" && editingDraft.parishIds.length === 0)
                }
              >
                {savingId === editingAccount.id ? "Enregistrement…" : "Enregistrer"}
              </button>
            </footer>
          </section>
        </div>
      )}
    </section>
  );
}
