import { useEffect, useMemo, useState } from "react";
import { api } from "../api";
import { sortParishes } from "../parishSorting";
import type { Parish, PastoraleActivity } from "../types";

export default function PastoralePage() {
  const [activities, setActivities] = useState<PastoraleActivity[]>([]);
  const [parishes, setParishes] = useState<Parish[]>([]);
  const [parishId, setParishId] = useState<number | "all">("all");
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  useEffect(() => {
    let cancelled = false;

    Promise.all([api<PastoraleActivity[]>("/api/pastorale"), api<Parish[]>("/api/parishes")])
      .then(([activityList, parishList]) => {
        if (cancelled) return;
        setActivities(activityList);
        setParishes(sortParishes(parishList));
      })
      .catch((loadError: unknown) => {
        if (!cancelled) {
          setError(loadError instanceof Error ? loadError.message : "Erreur inconnue.");
        }
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });

    return () => {
      cancelled = true;
    };
  }, []);

  const visibleActivities = useMemo(
    () =>
      parishId === "all"
        ? activities
        : activities.filter((activity) => activity.parishId === parishId),
    [activities, parishId]
  );
  const parishById = useMemo(() => new Map(parishes.map((parish) => [parish.id, parish])), [parishes]);

  return (
    <div className="pastorale-page">
      <p className="kicker">Unité pastorale</p>
      <h1>Pastorale</h1>
      <p className="pastorale-intro">
        Des propositions pour grandir dans la foi et accompagner les moments importants de la vie,
        au cœur de chacune de nos paroisses.
      </p>

      {loading ? (
        <p className="meta">Chargement des activités…</p>
      ) : error ? (
        <p className="error pastorale-error">Impossible de charger les activités pastorales : {error}</p>
      ) : (
        <>
          {activities.length > 0 && (
            <section aria-label="Filtrer les activités pastorales">
              <div className="filters pastorale-filters">
                <button
                  type="button"
                  className={parishId === "all" ? "active" : ""}
                  aria-pressed={parishId === "all"}
                  onClick={() => setParishId("all")}
                >
                  Toutes
                </button>
                {parishes.map((parish) => (
                  <button
                    type="button"
                    key={parish.id}
                    className={parishId === parish.id ? "active" : ""}
                    aria-pressed={parishId === parish.id}
                    onClick={() => setParishId(parish.id)}
                  >
                    {parish.name}
                  </button>
                ))}
              </div>
            </section>
          )}

          {visibleActivities.length ? (
            <div className="grid pastorale-grid">
              {visibleActivities.map((activity) => {
                const parish = parishById.get(activity.parishId);
                return (
                  <article
                    className="card pastorale-card"
                    key={activity.id}
                    style={parish ? { borderTopColor: parish.accentColor } : undefined}
                  >
                    <p className="pastorale-parish">
                      <span
                        className="parish-dot"
                        style={parish ? { background: parish.accentColor } : undefined}
                      />
                      {activity.parishName}
                    </p>
                    <h2>{activity.name}</h2>
                    <p className="pastorale-description">{activity.description}</p>
                  </article>
                );
              })}
            </div>
          ) : activities.length ? (
            <div className="pastorale-empty">
              <p>Aucune activité n’est publiée pour cette paroisse.</p>
              <button type="button" onClick={() => setParishId("all")}>
                Voir toutes les paroisses
              </button>
            </div>
          ) : (
            <p className="pastorale-empty">
              Aucune activité pastorale n’a encore été publiée.
            </p>
          )}
        </>
      )}
    </div>
  );
}