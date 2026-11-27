import { useState } from 'react';

export type Theme = 'light' | 'dark';

// Ключ дублируется в index.html: там тема ставится до отрисовки, без мигания.
const THEME_KEY = 'dca.theme';

function readTheme(): Theme {
  return document.documentElement.dataset.theme === 'dark' ? 'dark' : 'light';
}

/** Тема UI: явный выбор пользователя в localStorage; без выбора — по системной. */
export function useTheme() {
  const [theme, setTheme] = useState<Theme>(readTheme);

  function toggle() {
    const next: Theme = theme === 'dark' ? 'light' : 'dark';
    document.documentElement.dataset.theme = next;
    try {
      localStorage.setItem(THEME_KEY, next);
    } catch {
      // без хранилища выбор живёт до перезагрузки
    }
    setTheme(next);
  }

  return { theme, toggle };
}
