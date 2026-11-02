import { useEffect, useState } from 'react';
import { errorText } from '../api/client';
import { IconAlert, IconCheck } from './icons';

/** Итог проверки для плашки под кнопкой. */
export interface CheckOutcome {
  ok: boolean;
  text: string;
  elapsedMs: number;
}

interface CheckButtonProps {
  label: string;
  run: () => Promise<CheckOutcome>;
  /** Смена значения сбрасывает результат — например, адрес из формы. */
  resetKey: string;
}

/** Кнопка разовой проверки и её результат: зелёная или красная плашка. */
export function CheckButton({ label, run, resetKey }: CheckButtonProps) {
  const [busy, setBusy] = useState(false);
  const [result, setResult] = useState<CheckOutcome | null>(null);

  useEffect(() => setResult(null), [resetKey]);

  async function check() {
    setBusy(true);
    setResult(null);
    try {
      setResult(await run());
    } catch (e) {
      setResult({ ok: false, text: errorText(e), elapsedMs: 0 });
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="conn-check">
      <button type="button" className="btn" onClick={check} disabled={busy}>
        {busy ? 'Подключение…' : label}
      </button>
      {result && (
        <div className={`conn-check-result ${result.ok ? 'ok' : 'fail'}`} role="status">
          {result.ok ? <IconCheck size={16} /> : <IconAlert size={16} />}
          <span>
            {result.text}
            {result.elapsedMs > 0 && <span className="conn-check-time"> {result.elapsedMs} мс</span>}
          </span>
        </div>
      )}
    </div>
  );
}
