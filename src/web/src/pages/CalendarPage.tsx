import { useEffect, useMemo, useState } from "react";
import { api, assetUrl } from "../api";
import { sortParishes } from "../parishSorting";
import type { CalendarItem, Parish } from "../types";

const weekDays = ["L", "M", "M", "J", "V", "S", "D"];

export default function CalendarPage() {
  const [parishes, setParishes] = useState<Parish[]>([]);
  const [parishId, setParishId] = useState<number | "all">("all");
  const [events, setEvents] = useState<CalendarItem[]>([]);
  const [cursor, setCursor] = useState(() => new Date());
  const [selectedEvent, setSelectedEvent] = useState<CalendarItem | null>(null);

  useEffect(() => {
    api<Parish[]>("/api/parishes").then((items) => {
      setParishes(sortParishes(items));
    });
  }, []);

  useEffect(() => {
    const year = cursor.getFullYear();
    const month = cursor.getMonth();
    const monthStart = new Date(year, month, 1);
    const startOffset = (monthStart.getDay() + 6) % 7;
    const lastDay = new Date(year, month + 1, 0);
    const endOffset = 6 - ((lastDay.getDay() + 6) % 7);
    const rangeStart = new Date(year, month, 1 - startOffset);
    const rangeEndDay = new Date(year, month, lastDay.getDate() + endOffset);
    const rangeEnd = new Date(
      rangeEndDay.getFullYear(),
      rangeEndDay.getMonth(),
      rangeEndDay.getDate(),
      23,
      59,
      59,
      999
    );
    const params = new URLSearchParams({
      from: rangeStart.toISOString(),
      to: rangeEnd.toISOString()
    });
    if (parishId !== "all") {
      params.set("parishId", String(parishId));
    }

    api<CalendarItem[]>(`/api/calendar?${params}`).then(setEvents);
  }, [parishId, cursor]);

  const cells = useMemo(() => {
    const year = cursor.getFullYear();
    const month = cursor.getMonth();
    const first = new Date(year, month, 1);
    const startOffset = (first.getDay() + 6) % 7;
    const daysInMonth = new Date(year, month + 1, 0).getDate();
    const items: { date: Date; current: boolean }[] = [];
    for (let i = 0; i < startOffset; i += 1) {
      items.push({ date: new Date(year, month, i - startOffset + 1), current: false });
    }
    for (let day = 1; day <= daysInMonth; day += 1) {
      items.push({ date: new Date(year, month, day), current: true });
    }
    while (items.length % 7 !== 0) {
      const last = items[items.length - 1].date;
      items.push({ date: new Date(last.getFullYear(), last.getMonth(), last.getDate() + 1), current: false });
    }
    return items;
  }, [cursor]);

  const title = cursor.toLocaleDateString("fr", { month: "long", year: "numeric" });

  return (
    <>
      <h1>Calendrier par paroisse</h1>
      <div className="filters">
        <button className={parishId === "all" ? "active" : ""} onClick={() => setParishId("all")}>
          Toutes
        </button>
        {parishes.map((parish) => (
          <button
            key={parish.id}
            className={parishId === parish.id ? "active" : ""}
            onClick={() => setParishId(parish.id)}
          >
            {parish.name}
          </button>
        ))}
      </div>
      <p>
        <button onClick={() => setCursor(new Date(cursor.getFullYear(), cursor.getMonth() - 1, 1))}>←</button>{" "}
        <strong style={{ textTransform: "capitalize" }}>{title}</strong>{" "}
        <button onClick={() => setCursor(new Date(cursor.getFullYear(), cursor.getMonth() + 1, 1))}>→</button>
      </p>
      <div className="calendar">
        {weekDays.map((day) => (
          <div key={day} className="dow">
            {day}
          </div>
        ))}
        {cells.map((cell) => {
          const key = [
            cell.date.getFullYear(),
            String(cell.date.getMonth() + 1).padStart(2, "0"),
            String(cell.date.getDate()).padStart(2, "0")
          ].join("-");
          const dayEvents = events.filter((event) => {
            const startsAt = new Date(event.startsAt);
            const eventKey = [
              startsAt.getFullYear(),
              String(startsAt.getMonth() + 1).padStart(2, "0"),
              String(startsAt.getDate()).padStart(2, "0")
            ].join("-");
            return eventKey === key;
          });
          return (
            <div key={`${key}-${cell.current}`} className={`day${cell.current ? "" : " muted"}`}>
              <strong>{cell.date.getDate()}</strong>
              {dayEvents.map((event) => (
                <button
                  key={`${event.id}-${event.startsAt}`}
                  type="button"
                  className="event-chip"
                  title={`${event.title} · ${event.location || "Lieu non précisé"}`}
                  onClick={() => setSelectedEvent(event)}
                >
                  <span className="event-chip-content">
                    {event.coverImagePath && (
                      <img className="event-chip-image" src={assetUrl(event.coverImagePath)} alt="" />
                    )}
                    <span className="event-chip-copy">
                      <strong>{event.allDay ? "Toute la journée" : new Date(event.startsAt).toLocaleTimeString("fr-FR", { hour: "2-digit", minute: "2-digit" })}</strong>
                      <span className="event-chip-title">{event.title}</span>
                      {event.location && <span className="event-chip-location">{event.location}</span>}
                    </span>
                  </span>
                </button>
              ))}
            </div>
          );
        })}
      </div>

      {selectedEvent && (
        <div className="event-modal-backdrop" onClick={() => setSelectedEvent(null)}>
          <section
            className={`event-modal${selectedEvent.coverImagePath ? " has-image" : ""}`}
            role="dialog"
            aria-modal="true"
            aria-labelledby="event-modal-title"
            onClick={(event) => event.stopPropagation()}
          >
            <button
              type="button"
              className="close-button event-modal-close"
              aria-label="Fermer les détails de l’événement"
              onClick={() => setSelectedEvent(null)}
            >
              ×
            </button>
            <p className="kicker">{selectedEvent.parish?.name ?? "Unité pastorale"}</p>
            <h2 id="event-modal-title">{selectedEvent.title}</h2>
            <div className={`event-modal-content${selectedEvent.coverImagePath ? " has-image" : ""}`}>
              <dl className="event-details">
                <div>
                  <dt>Date</dt>
                  <dd>{new Date(selectedEvent.startsAt).toLocaleDateString("fr-FR", { weekday: "long", day: "numeric", month: "long", year: "numeric" })}</dd>
                </div>
                <div>
                  <dt>Horaire</dt>
                  <dd>
                    {selectedEvent.allDay
                      ? "Toute la journée"
                      : `${new Date(selectedEvent.startsAt).toLocaleTimeString("fr-FR", { hour: "2-digit", minute: "2-digit" })}${selectedEvent.endsAt ? ` – ${new Date(selectedEvent.endsAt).toLocaleTimeString("fr-FR", { hour: "2-digit", minute: "2-digit" })}` : ""}`}
                  </dd>
                </div>
                <div>
                  <dt>Lieu</dt>
                  <dd>{selectedEvent.location || "Lieu non précisé"}</dd>
                </div>
                {selectedEvent.description && (
                  <div>
                    <dt>Description</dt>
                    <dd>{selectedEvent.description}</dd>
                  </div>
                )}
              </dl>
              {selectedEvent.coverImagePath && (
                <img className="event-modal-image" src={assetUrl(selectedEvent.coverImagePath)} alt="" />
              )}
            </div>
          </section>
        </div>
      )}
    </>
  );
}
