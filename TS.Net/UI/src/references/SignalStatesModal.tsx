import { useState } from 'react';
import { errorText } from '../api/client';
import { signalApi, type Signal, type SignalStateMapping } from '../api/signal';
import { Modal } from '../ui/Modal';

interface SignalStatesModalProps {
  signal: Signal;
  onClose: () => void;
  onSaved: (states: SignalStateMapping[]) => void;
}

export function SignalStatesModal({ signal, onClose, onSaved }: SignalStatesModalProps) {
  const [states, setStates] = useState(signal.StateMappings ?? []);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  function updateState(index: number, patch: Partial<SignalStateMapping>) {
    setStates((current) => current.map((state, i) => i === index ? { ...state, ...patch } : state));
  }

  async function save() {
    setBusy(true);
    setError(null);
    try {
      const result = await signalApi.saveStates(signal.UId, states);
      if (result.IsSuccess) onSaved(states);
      else setError(result.ValidationErrors?.StateMappings ?? result.Message ?? 'Не удалось сохранить состояния');
    } catch (e) {
      setError(errorText(e));
    } finally {
      setBusy(false);
    }
  }

  return (
    <Modal title="Состояния сигнала" subtitle={signal.MnemoCode}
      onClose={() => { if (!busy) onClose(); }} onSubmit={save} submitText="Сохранить состояния" busy={busy}>
      <p>Изменения применятся ко всем наборам, где этот сигнал используется в ленте состояний или показателе.</p>
      <fieldset disabled={busy}>

        {states.length > 0 && (
          <table className="table">
            <thead><tr><th>Код</th><th>Подпись</th><th>Цвет</th><th /></tr></thead>
            <tbody>{states.map((state, i) => (
              <tr key={i}>
                <td><input aria-label="Код состояния" className="input" type="number" step="1"
                  min="-2147483648" max="2147483647" required value={state.Code ?? ''}
                  onChange={e => updateState(i, { Code: e.target.value === '' ? null : Number(e.target.value) })} /></td>
                <td><input aria-label="Подпись состояния" className="input" required value={state.Label}
                  onChange={e => updateState(i, { Label: e.target.value })} /></td>
                <td><input aria-label="Цвет состояния" type="color" value={state.Color}
                  onChange={e => updateState(i, { Color: e.target.value })} /></td>
                <td><button type="button" className="btn" aria-label="Удалить состояние"
                  onClick={() => setStates(states.filter((_, n) => n !== i))}>×</button></td>
              </tr>
            ))}</tbody>
          </table>
        )}
        {error && <p role="alert">{error}</p>}
        <button type="button" className="btn" onClick={() => setStates(
          [...states, { Code: null, Label: '', Color: '#5794f2' }])}>Добавить состояние</button>
      </fieldset>
    </Modal>
  );
}
