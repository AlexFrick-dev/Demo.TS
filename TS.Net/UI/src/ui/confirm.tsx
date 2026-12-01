import { createContext, useCallback, useContext, useEffect, useRef, useState, type ReactNode } from 'react';
import { IconAlert } from './icons';

export interface ConfirmOptions {
  title: string;
  text?: ReactNode;
  confirmText?: string;
  danger?: boolean;
}

type ConfirmFn = (options: ConfirmOptions) => Promise<boolean>;

const ConfirmContext = createContext<ConfirmFn>(() => Promise.resolve(false));

/** Диалог подтверждения: `if (await confirm({...}))` вместо window.confirm. */
export function ConfirmProvider({ children }: { children: ReactNode }) {
  const [options, setOptions] = useState<ConfirmOptions | null>(null);
  const resolver = useRef<(value: boolean) => void>();

  const confirm = useCallback<ConfirmFn>((opts) => {
    setOptions(opts);
    return new Promise<boolean>((resolve) => {
      resolver.current = resolve;
    });
  }, []);

  const close = useCallback((value: boolean) => {
    resolver.current?.(value);
    resolver.current = undefined;
    setOptions(null);
  }, []);

  useEffect(() => {
    if (!options) return;
    const onKey = (e: KeyboardEvent) => e.key === 'Escape' && close(false);
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [options, close]);

  return (
    <ConfirmContext.Provider value={confirm}>
      {children}
      {options && (
        <div className="overlay" onMouseDown={(e) => e.target === e.currentTarget && close(false)}>
          <div className="modal confirm" role="alertdialog" aria-modal aria-label={options.title}>
            <div className="confirm-body">
              <div className={`confirm-icon${options.danger ? ' danger' : ''}`}>
                <IconAlert size={20} />
              </div>
              <div>
                <h2>{options.title}</h2>
                {options.text && <div className="confirm-text">{options.text}</div>}
              </div>
            </div>
            <footer className="modal-footer">
              <button className="btn" onClick={() => close(false)}>
                Отмена
              </button>
              <button
                className={`btn ${options.danger ? 'btn-danger' : 'btn-primary'}`}
                autoFocus
                onClick={() => close(true)}
              >
                {options.confirmText ?? 'Подтвердить'}
              </button>
            </footer>
          </div>
        </div>
      )}
    </ConfirmContext.Provider>
  );
}

export function useConfirm() {
  return useContext(ConfirmContext);
}
