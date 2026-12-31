import { FormEvent, useEffect, useState } from 'react';
import {
  Factory as FactoryIcon,
  Plus,
  Trash2,
  Edit3,
  Lock,
  CheckCircle2,
  GitBranch,
  MapPin,
  Ruler,
  AlertCircle,
  X,
} from 'lucide-react';
import { api, ApiError, FactoryDto, FactoryVersionDto } from '../api/client';
import { useAuthStore, useT } from '../store/useAuthStore';
import { useFactoryStore } from '../store/useFactoryStore';

export function FactoriesPage() {
  const { user } = useAuthStore();
  const { factories, selectedFactoryId, loadFactories, selectFactory } = useFactoryStore();
  const t = useT();
  const canEdit = user?.role === 'Admin' || user?.role === 'Engineer';

  const [versions, setVersions] = useState<FactoryVersionDto[]>([]);
  const [showForm, setShowForm] = useState(false);
  const [editing, setEditing] = useState<FactoryDto | null>(null);
  const [error, setError] = useState<string | null>(null);

  // Factory form fields
  const [code, setCode] = useState('');
  const [name, setName] = useState('');
  const [location, setLocation] = useState('');
  const [industry, setIndustry] = useState('Genel İmalat');
  const [widthMeters, setWidthMeters] = useState(120);
  const [lengthMeters, setLengthMeters] = useState(80);
  const [description, setDescription] = useState('');

  // Version form fields
  const [showVersionForm, setShowVersionForm] = useState(false);
  const [versionTag, setVersionTag] = useState('');
  const [versionNotes, setVersionNotes] = useState('');
  const [lockImmediately, setLockImmediately] = useState(false);

  const selectedFactory = factories.find((f) => f.id === selectedFactoryId) ?? null;

  useEffect(() => {
    loadFactories();
  }, [loadFactories]);

  useEffect(() => {
    if (selectedFactoryId) {
      api.factories.listVersions(selectedFactoryId).then(setVersions).catch(() => setVersions([]));
    } else {
      setVersions([]);
    }
  }, [selectedFactoryId]);

  function openCreate() {
    setEditing(null);
    setCode('');
    setName('');
    setLocation('');
    setIndustry('Genel İmalat');
    setWidthMeters(120);
    setLengthMeters(80);
    setDescription('');
    setError(null);
    setShowForm(true);
  }

  function openEdit(f: FactoryDto) {
    setEditing(f);
    setCode(f.code);
    setName(f.name);
    setLocation(f.location ?? '');
    setIndustry(f.industry);
    setWidthMeters(f.widthMeters);
    setLengthMeters(f.lengthMeters);
    setDescription(f.description ?? '');
    setError(null);
    setShowForm(true);
  }

  async function handleSaveFactory(e: FormEvent) {
    e.preventDefault();
    setError(null);
    try {
      if (editing) {
        await api.factories.update(editing.id, {
          name,
          location,
          industry,
          widthMeters,
          lengthMeters,
          description,
          timeZoneId: editing.timeZoneId,
          currency: editing.currency,
          isActive: editing.isActive,
        });
      } else {
        const created = await api.factories.create({
          code,
          name,
          location,
          industry,
          widthMeters,
          lengthMeters,
          description,
        });
        selectFactory(created.id);
      }
      setShowForm(false);
      await loadFactories();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : t.common.error);
    }
  }

  async function handleDeleteFactory(id: string) {
    setError(null);
    try {
      await api.factories.delete(id);
      await loadFactories();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : t.common.error);
    }
  }

  async function handleCreateVersion(e: FormEvent) {
    e.preventDefault();
    if (!selectedFactory) return;
    setError(null);
    try {
      await api.factories.createVersion(selectedFactory.id, {
        versionTag: versionTag || undefined,
        notes: versionNotes || undefined,
        lockImmediately,
      });
      setShowVersionForm(false);
      setVersionTag('');
      setVersionNotes('');
      setLockImmediately(false);
      await loadFactories();
      setVersions(await api.factories.listVersions(selectedFactory.id));
    } catch (err) {
      setError(err instanceof ApiError ? err.message : t.common.error);
    }
  }

  async function handleLockVersion(versionId: string) {
    if (!selectedFactory) return;
    setError(null);
    try {
      await api.factories.lockVersion(selectedFactory.id, versionId);
      setVersions(await api.factories.listVersions(selectedFactory.id));
    } catch (err) {
      setError(err instanceof ApiError ? err.message : t.common.error);
    }
  }

  async function handleActivateVersion(versionId: string) {
    if (!selectedFactory) return;
    setError(null);
    try {
      await api.factories.activateVersion(selectedFactory.id, versionId);
      await loadFactories();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : t.common.error);
    }
  }

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-100">{t.factories.title}</h1>
          <p className="mt-1 text-sm text-slate-400">{t.factories.subtitle}</p>
        </div>
        {canEdit && (
          <button
            onClick={openCreate}
            className="inline-flex items-center gap-2 rounded-lg bg-cyan-600 px-4 py-2 text-sm font-medium text-white hover:bg-cyan-500"
          >
            <Plus className="h-4 w-4" />
            {t.factories.newFactory}
          </button>
        )}
      </div>

      {error && (
        <div className="flex items-center gap-2 rounded-lg border border-red-500/30 bg-red-500/10 p-3 text-sm text-red-200">
          <AlertCircle className="h-4 w-4 shrink-0" />
          <span>{error}</span>
        </div>
      )}

      {showForm && (
        <form
          onSubmit={handleSaveFactory}
          className="rounded-xl border border-slate-800 bg-slate-900/95 p-6 space-y-4"
        >
          <div className="flex items-center justify-between">
            <h2 className="text-base font-semibold text-slate-100">
              {editing ? t.factories.editFactory : t.factories.newFactory}
            </h2>
            <button
              type="button"
              onClick={() => setShowForm(false)}
              className="rounded p-1 text-slate-400 hover:bg-slate-800 hover:text-white"
            >
              <X className="h-4 w-4" />
            </button>
          </div>
          <div className="grid grid-cols-1 gap-4 md:grid-cols-3">
            <div>
              <label className="mb-1 block text-xs text-slate-400">{t.factories.code}</label>
              <input
                type="text"
                required
                disabled={!!editing}
                value={code}
                onChange={(e) => setCode(e.target.value.toUpperCase())}
                placeholder="FAB-03"
                className="w-full rounded-lg border border-slate-700 bg-slate-950 px-3 py-2 text-sm font-mono text-slate-100 disabled:opacity-50"
              />
            </div>
            <div>
              <label className="mb-1 block text-xs text-slate-400">{t.factories.name}</label>
              <input
                type="text"
                required
                value={name}
                onChange={(e) => setName(e.target.value)}
                className="w-full rounded-lg border border-slate-700 bg-slate-950 px-3 py-2 text-sm text-slate-100"
              />
            </div>
            <div>
              <label className="mb-1 block text-xs text-slate-400">{t.factories.location}</label>
              <input
                type="text"
                value={location}
                onChange={(e) => setLocation(e.target.value)}
                placeholder="Bursa OSB"
                className="w-full rounded-lg border border-slate-700 bg-slate-950 px-3 py-2 text-sm text-slate-100"
              />
            </div>
            <div>
              <label className="mb-1 block text-xs text-slate-400">{t.factories.industry}</label>
              <input
                type="text"
                required
                value={industry}
                onChange={(e) => setIndustry(e.target.value)}
                className="w-full rounded-lg border border-slate-700 bg-slate-950 px-3 py-2 text-sm text-slate-100"
              />
            </div>
            <div>
              <label className="mb-1 block text-xs text-slate-400">{t.factories.width}</label>
              <input
                type="number"
                min={10}
                required
                value={widthMeters}
                onChange={(e) => setWidthMeters(Number(e.target.value))}
                className="w-full rounded-lg border border-slate-700 bg-slate-950 px-3 py-2 text-sm text-slate-100"
              />
            </div>
            <div>
              <label className="mb-1 block text-xs text-slate-400">{t.factories.length}</label>
              <input
                type="number"
                min={10}
                required
                value={lengthMeters}
                onChange={(e) => setLengthMeters(Number(e.target.value))}
                className="w-full rounded-lg border border-slate-700 bg-slate-950 px-3 py-2 text-sm text-slate-100"
              />
            </div>
          </div>
          <div>
            <label className="mb-1 block text-xs text-slate-400">{t.factories.description}</label>
            <input
              type="text"
              value={description}
              onChange={(e) => setDescription(e.target.value)}
              className="w-full rounded-lg border border-slate-700 bg-slate-950 px-3 py-2 text-sm text-slate-100"
            />
          </div>
          <div className="flex justify-end gap-2">
            <button
              type="button"
              onClick={() => setShowForm(false)}
              className="rounded-lg border border-slate-700 px-4 py-2 text-sm text-slate-300 hover:bg-slate-800"
            >
              {t.settings.cancel}
            </button>
            <button
              type="submit"
              className="rounded-lg bg-cyan-600 px-4 py-2 text-sm font-medium text-white hover:bg-cyan-500"
            >
              {t.settings.save}
            </button>
          </div>
        </form>
      )}

      <div className="grid grid-cols-1 gap-6 lg:grid-cols-3">
        {/* Factory List */}
        <div className="lg:col-span-2 space-y-3">
          {factories.length === 0 ? (
            <div className="rounded-xl border border-dashed border-slate-800 p-10 text-center text-sm text-slate-400">
              {t.factories.noFactories}
            </div>
          ) : (
            factories.map((f) => {
              const isSelected = f.id === selectedFactoryId;
              return (
                <div
                  key={f.id}
                  onClick={() => selectFactory(f.id)}
                  className={`cursor-pointer rounded-xl border p-5 transition ${
                    isSelected
                      ? 'border-cyan-500/60 bg-slate-900 ring-1 ring-cyan-500/20'
                      : 'border-slate-800 bg-slate-900/60 hover:border-slate-700'
                  }`}
                >
                  <div className="flex items-start justify-between gap-4">
                    <div className="flex items-start gap-3">
                      <div
                        className={`mt-0.5 flex h-10 w-10 shrink-0 items-center justify-center rounded-lg ${
                          isSelected
                            ? 'bg-cyan-500/15 text-cyan-400'
                            : 'bg-slate-800 text-slate-400'
                        }`}
                      >
                        <FactoryIcon className="h-5 w-5" />
                      </div>
                      <div>
                        <div className="flex items-center gap-2">
                          <span className="rounded bg-slate-800 px-2 py-0.5 font-mono text-xs text-cyan-300">
                            {f.code}
                          </span>
                          <h3 className="font-semibold text-slate-100">{f.name}</h3>
                          {f.activeVersionTag && (
                            <span className="rounded-full bg-emerald-500/15 px-2 py-0.5 text-[11px] font-mono text-emerald-300">
                              {f.activeVersionTag}
                            </span>
                          )}
                        </div>
                        {f.description && (
                          <p className="mt-1 text-xs text-slate-400">{f.description}</p>
                        )}
                        <div className="mt-2.5 flex flex-wrap items-center gap-4 text-xs text-slate-400">
                          {f.location && (
                            <span className="inline-flex items-center gap-1">
                              <MapPin className="h-3.5 w-3.5 text-slate-500" />
                              {f.location}
                            </span>
                          )}
                          <span className="inline-flex items-center gap-1">
                            <Ruler className="h-3.5 w-3.5 text-slate-500" />
                            {f.widthMeters}m × {f.lengthMeters}m
                          </span>
                          <span className="inline-flex items-center gap-1">
                            <GitBranch className="h-3.5 w-3.5 text-slate-500" />
                            {f.versionCount} versiyon
                          </span>
                        </div>
                      </div>
                    </div>

                    {canEdit && (
                      <div
                        className="flex items-center gap-1"
                        onClick={(e) => e.stopPropagation()}
                      >
                        <button
                          onClick={() => openEdit(f)}
                          className="rounded p-1.5 text-slate-400 hover:bg-slate-800 hover:text-slate-100"
                          title={t.factories.editFactory}
                        >
                          <Edit3 className="h-4 w-4" />
                        </button>
                        <button
                          onClick={() => handleDeleteFactory(f.id)}
                          className="rounded p-1.5 text-slate-400 hover:bg-red-500/10 hover:text-red-400"
                          title={t.settings.delete}
                        >
                          <Trash2 className="h-4 w-4" />
                        </button>
                      </div>
                    )}
                  </div>
                </div>
              );
            })
          )}
        </div>

        {/* Versions Panel */}
        <div className="rounded-xl border border-slate-800 bg-slate-900/80 p-5 space-y-4">
          <div className="flex items-center justify-between">
            <h2 className="text-sm font-semibold uppercase tracking-wider text-slate-300">
              {t.factories.versionsTitle}
            </h2>
            {canEdit && selectedFactory && (
              <button
                onClick={() => setShowVersionForm(!showVersionForm)}
                className="inline-flex items-center gap-1 rounded-md bg-slate-800 px-2.5 py-1 text-xs font-medium text-cyan-300 hover:bg-slate-700"
              >
                <Plus className="h-3.5 w-3.5" />
                {t.factories.newVersion}
              </button>
            )}
          </div>

          {!selectedFactory ? (
            <p className="text-xs text-slate-500">{t.factories.selectFactory}</p>
          ) : (
            <>
              {showVersionForm && (
                <form
                  onSubmit={handleCreateVersion}
                  className="space-y-3 rounded-lg border border-slate-700 bg-slate-950 p-3.5"
                >
                  <input
                    type="text"
                    placeholder={`${t.factories.versionTag} (ör. v2.0)`}
                    value={versionTag}
                    onChange={(e) => setVersionTag(e.target.value)}
                    className="w-full rounded border border-slate-700 bg-slate-900 px-2.5 py-1.5 text-xs text-slate-100"
                  />
                  <input
                    type="text"
                    placeholder={t.factories.versionNotes}
                    value={versionNotes}
                    onChange={(e) => setVersionNotes(e.target.value)}
                    className="w-full rounded border border-slate-700 bg-slate-900 px-2.5 py-1.5 text-xs text-slate-100"
                  />
                  <label className="flex items-center gap-2 text-xs text-slate-300">
                    <input
                      type="checkbox"
                      checked={lockImmediately}
                      onChange={(e) => setLockImmediately(e.target.checked)}
                    />
                    {t.factories.lockImmediately}
                  </label>
                  <button
                    type="submit"
                    className="w-full rounded bg-cyan-600 py-1.5 text-xs font-medium text-white hover:bg-cyan-500"
                  >
                    {t.settings.create}
                  </button>
                </form>
              )}

              <div className="space-y-2.5">
                {versions.map((v) => {
                  const isActive = v.id === selectedFactory.activeVersionId;
                  return (
                    <div
                      key={v.id}
                      className={`rounded-lg border p-3 text-xs ${
                        isActive
                          ? 'border-cyan-500/40 bg-cyan-500/5'
                          : 'border-slate-800 bg-slate-950/60'
                      }`}
                    >
                      <div className="flex items-center justify-between">
                        <div className="flex items-center gap-2">
                          <span className="font-mono font-semibold text-slate-100">
                            {v.versionTag}
                          </span>
                          {isActive && (
                            <span className="inline-flex items-center gap-1 rounded bg-cyan-500/20 px-1.5 py-0.5 text-[10px] text-cyan-300">
                              <CheckCircle2 className="h-3 w-3" />
                              {t.factories.activeVersion}
                            </span>
                          )}
                        </div>
                        <span
                          className={`inline-flex items-center gap-1 rounded px-1.5 py-0.5 text-[10px] ${
                            v.isLocked
                              ? 'bg-amber-500/15 text-amber-300'
                              : 'bg-slate-800 text-slate-400'
                          }`}
                        >
                          {v.isLocked && <Lock className="h-2.5 w-2.5" />}
                          {v.isLocked ? t.factories.locked : t.factories.draft}
                        </span>
                      </div>
                      {v.notes && <p className="mt-1.5 text-slate-400">{v.notes}</p>}

                      {canEdit && (
                        <div className="mt-2.5 flex gap-2">
                          {!isActive && (
                            <button
                              onClick={() => handleActivateVersion(v.id)}
                              className="rounded border border-slate-700 px-2 py-1 text-[11px] text-slate-300 hover:border-cyan-500/50 hover:text-cyan-300"
                            >
                              {t.factories.activateBtn}
                            </button>
                          )}
                          {!v.isLocked && (
                            <button
                              onClick={() => handleLockVersion(v.id)}
                              className="inline-flex items-center gap-1 rounded border border-amber-500/30 bg-amber-500/10 px-2 py-1 text-[11px] text-amber-300 hover:bg-amber-500/20"
                            >
                              <Lock className="h-3 w-3" />
                              {t.factories.lockBtn}
                            </button>
                          )}
                        </div>
                      )}
                    </div>
                  );
                })}
              </div>
            </>
          )}
        </div>
      </div>
    </div>
  );
}
