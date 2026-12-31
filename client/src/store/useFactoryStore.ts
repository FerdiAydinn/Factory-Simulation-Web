import { create } from 'zustand';
import { api, FactoryDto } from '../api/client';

interface FactoryState {
  factories: FactoryDto[];
  selectedFactoryId: string | null;
  loading: boolean;
  loadFactories: () => Promise<void>;
  selectFactory: (id: string) => void;
  clearFactories: () => void;
}

const STORAGE_KEY = 'dfs_selected_factory_id';

export const useFactoryStore = create<FactoryState>((set, get) => ({
  factories: [],
  selectedFactoryId: localStorage.getItem(STORAGE_KEY),
  loading: false,
  loadFactories: async () => {
    set({ loading: true });
    try {
      const list = await api.factories.list();
      const currentSelected = get().selectedFactoryId;
      const validSelected =
        list.find((f) => f.id === currentSelected)?.id ?? list[0]?.id ?? null;

      if (validSelected) {
        localStorage.setItem(STORAGE_KEY, validSelected);
      } else {
        localStorage.removeItem(STORAGE_KEY);
      }

      set({ factories: list, selectedFactoryId: validSelected, loading: false });
    } catch {
      set({ loading: false });
    }
  },
  selectFactory: (id) => {
    localStorage.setItem(STORAGE_KEY, id);
    set({ selectedFactoryId: id });
  },
  clearFactories: () => {
    localStorage.removeItem(STORAGE_KEY);
    set({ factories: [], selectedFactoryId: null });
  },
}));
