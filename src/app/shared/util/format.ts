const LOCALE = 'es-AR';

const dtFull = new Intl.DateTimeFormat(LOCALE, {
  day: '2-digit',
  month: 'short',
  hour: '2-digit',
  minute: '2-digit',
});
const dtDate = new Intl.DateTimeFormat(LOCALE, { day: '2-digit', month: 'short', year: 'numeric' });
const dtTime = new Intl.DateTimeFormat(LOCALE, { hour: '2-digit', minute: '2-digit' });

function toDate(v: string | Date | null | undefined): Date | null {
  if (!v) return null;
  const d = v instanceof Date ? v : new Date(v);
  return Number.isNaN(d.getTime()) ? null : d;
}

export function fmtDateTime(v: string | Date | null | undefined): string {
  const d = toDate(v);
  return d ? capFirst(dtFull.format(d)) : '—';
}
export function fmtDate(v: string | Date | null | undefined): string {
  const d = toDate(v);
  return d ? capFirst(dtDate.format(d)) : '—';
}
export function fmtTime(v: string | Date | null | undefined): string {
  const d = toDate(v);
  return d ? dtTime.format(d) : '—';
}

/** "22 min" / "1 h 05" — espera en lenguaje llano. */
export function fmtWait(minutes: number | null | undefined): string {
  if (typeof minutes !== 'number' || !Number.isFinite(minutes) || minutes < 0) return '—';
  const m = Math.round(minutes);
  if (m < 60) return `${m} min`;
  const h = Math.floor(m / 60);
  return `${h} h ${String(m % 60).padStart(2, '0')}`;
}

export function fmtMinutes(v: number | null | undefined): string {
  if (typeof v !== 'number' || !Number.isFinite(v)) return '—';
  return `${v.toFixed(1)} min`;
}

export function fmtPercent(v: number | null | undefined): string {
  if (typeof v !== 'number' || !Number.isFinite(v)) return '—';
  // El backend devuelve la tasa como fracción 0–1.
  return `${(v * 100).toFixed(1)} %`;
}

/** "hace 3 min" — antigüedad relativa corta. */
export function fmtAgo(v: string | Date | null | undefined): string {
  const d = toDate(v);
  if (!d) return '—';
  const secs = Math.floor((Date.now() - d.getTime()) / 1000);
  if (secs < 60) return 'recién';
  const mins = Math.floor(secs / 60);
  if (mins < 60) return `hace ${mins} min`;
  const hrs = Math.floor(mins / 60);
  if (hrs < 24) return `hace ${hrs} h`;
  return fmtDate(d);
}

export function capFirst(s: string): string {
  return s ? s.charAt(0).toUpperCase() + s.slice(1) : s;
}

/** Iniciales de dos letras, tolerante a acentos. */
export function initials(name: string): string {
  const parts = name.trim().split(/\s+/).filter(Boolean);
  if (!parts.length) return '—';
  if (parts.length === 1) return parts[0].slice(0, 2).toUpperCase();
  return (parts[0][0] + parts[parts.length - 1][0]).toUpperCase();
}

/** Fecha local -> string ISO sin zona, como espera el backend (`DateTime`). */
export function toLocalIso(dateLocal: string): string {
  // dateLocal viene de <input type="datetime-local">: "2026-08-28T14:30"
  return dateLocal.length === 16 ? `${dateLocal}:00` : dateLocal;
}
