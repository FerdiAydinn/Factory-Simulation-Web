import { Construction } from 'lucide-react';
import { useT } from '../store/useAuthStore';

interface Props {
  title: string;
  phase: number;
}

export function ModulePlaceholderPage({ title, phase }: Props) {
  const t = useT();

  return (
    <div className="flex h-full flex-col items-center justify-center rounded-xl border border-dashed border-slate-800 bg-slate-900/40 p-12 text-center">
      <div className="flex h-14 w-14 items-center justify-center rounded-full bg-cyan-500/10 text-cyan-400 ring-1 ring-cyan-500/30">
        <Construction className="h-7 w-7" />
      </div>
      <h1 className="mt-4 text-xl font-bold text-slate-100">{title}</h1>
      <p className="mt-2 max-w-md text-sm text-slate-400">{t.common.phasePlanned}.</p>
      <span className="mt-4 rounded-full border border-slate-700 bg-slate-800 px-3 py-1 text-xs font-mono text-cyan-300">
        {t.common.phaseLabel}: Faz {phase}
      </span>
    </div>
  );
}
