/** Convierte una fecha de calendario (yyyy-MM-dd) en el inicio del dia en Ecuador (UTC-5, sin horario de verano). */
export function inicioDiaEcuador(fecha: string | null | undefined): string | null {
  return fecha ? `${fecha}T00:00:00-05:00` : null;
}

/** Inicio del dia siguiente: los filtros `hasta` del backend son exclusivos. */
export function finDiaEcuador(fecha: string | null | undefined): string | null {
  if (!fecha) return null;
  const [a, m, d] = fecha.split('-').map(Number);
  const siguiente = new Date(Date.UTC(a, m - 1, d + 1));
  return `${siguiente.toISOString().slice(0, 10)}T00:00:00-05:00`;
}
