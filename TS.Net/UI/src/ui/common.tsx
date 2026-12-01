/** Заглушка таблицы на время загрузки. */
export function Skeleton() {
  return (
    <div style={{ display: 'grid', gap: 18, padding: 20 }}>
      {[70, 90, 60, 80].map((w, i) => (
        <div key={i} className="skeleton" style={{ width: `${w}%` }} />
      ))}
    </div>
  );
}

/** «1 запись», «3 записи», «5 записей». */
export function pluralRecords(n: number) {
  const mod10 = n % 10;
  const mod100 = n % 100;
  const word =
    mod10 === 1 && mod100 !== 11
      ? 'запись'
      : mod10 >= 2 && mod10 <= 4 && (mod100 < 12 || mod100 > 14)
        ? 'записи'
        : 'записей';
  return `${n} ${word}`;
}

/** Фильтр списка по подстроке в любом из полей. */
export function matches(query: string, ...values: (string | number | null | undefined)[]) {
  const q = query.trim().toLowerCase();
  return !q || values.some((v) => v != null && String(v).toLowerCase().includes(q));
}
