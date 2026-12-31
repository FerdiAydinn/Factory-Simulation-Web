import { create } from 'zustand';
import { CurrentUser } from '../api/client';
import { Language, translations } from '../i18n/translations';

interface AuthState {
  token: string | null;
  user: CurrentUser | null;
  language: Language;
  setAuth: (token: string, user: CurrentUser) => void;
  logout: () => void;
  setLanguage: (lang: Language) => void;
}

const savedToken = localStorage.getItem('dfs_token');
const savedUserRaw = localStorage.getItem('dfs_user');
const savedLang = (localStorage.getItem('dfs_lang') as Language) || 'tr';

export const useAuthStore = create<AuthState>((set) => ({
  token: savedToken,
  user: savedUserRaw ? (JSON.parse(savedUserRaw) as CurrentUser) : null,
  language: savedLang === 'en' ? 'en' : 'tr',
  setAuth: (token, user) => {
    localStorage.setItem('dfs_token', token);
    localStorage.setItem('dfs_user', JSON.stringify(user));
    set({ token, user });
  },
  logout: () => {
    localStorage.removeItem('dfs_token');
    localStorage.removeItem('dfs_user');
    set({ token: null, user: null });
  },
  setLanguage: (language) => {
    localStorage.setItem('dfs_lang', language);
    set({ language });
  },
}));

export function useT() {
  const language = useAuthStore((s) => s.language);
  return translations[language];
}
