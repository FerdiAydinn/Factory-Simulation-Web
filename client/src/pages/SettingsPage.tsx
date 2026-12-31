import { FormEvent, useEffect, useState } from 'react';
import { Plus, Trash2, Save, ShieldAlert, CheckCircle2, AlertCircle } from 'lucide-react';
import { api, ApiError, OrganizationDto, UserDto, UserRole } from '../api/client';
import { useAuthStore, useT } from '../store/useAuthStore';

export function SettingsPage() {
  const { user } = useAuthStore();
  const t = useT();
  const isAdmin = user?.role === 'Admin';

  const [tab, setTab] = useState<'org' | 'users'>('org');
  const [org, setOrg] = useState<OrganizationDto | null>(null);
  const [orgName, setOrgName] = useState('');
  const [industry, setIndustry] = useState('');
  const [defaultLang, setDefaultLang] = useState('tr');

  const [users, setUsers] = useState<UserDto[]>([]);
  const [showAdd, setShowAdd] = useState(false);
  const [newEmail, setNewEmail] = useState('');
  const [newName, setNewName] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [newRole, setNewRole] = useState<UserRole>('Engineer');

  const [feedback, setFeedback] = useState<{ type: 'ok' | 'err'; text: string } | null>(null);

  useEffect(() => {
    api.organizations.getCurrent().then((o) => {
      setOrg(o);
      setOrgName(o.name);
      setIndustry(o.industry ?? '');
      setDefaultLang(o.defaultLanguage);
    });
    if (isAdmin) {
      loadUsers();
    }
  }, [isAdmin]);

  async function loadUsers() {
    try {
      setUsers(await api.users.list());
    } catch {
      // handled by role guard
    }
  }

  async function handleSaveOrg(e: FormEvent) {
    e.preventDefault();
    setFeedback(null);
    try {
      const updated = await api.organizations.updateCurrent({
        name: orgName,
        industry,
        defaultLanguage: defaultLang,
      });
      setOrg(updated);
      setFeedback({ type: 'ok', text: t.settings.saved });
    } catch (err) {
      setFeedback({ type: 'err', text: err instanceof ApiError ? err.message : t.common.error });
    }
  }

  async function handleCreateUser(e: FormEvent) {
    e.preventDefault();
    setFeedback(null);
    try {
      await api.users.create({
        email: newEmail,
        fullName: newName,
        password: newPassword,
        role: newRole,
      });
      setShowAdd(false);
      setNewEmail('');
      setNewName('');
      setNewPassword('');
      await loadUsers();
      setFeedback({ type: 'ok', text: t.settings.saved });
    } catch (err) {
      setFeedback({ type: 'err', text: err instanceof ApiError ? err.message : t.common.error });
    }
  }

  async function handleRoleChange(u: UserDto, role: UserRole) {
    setFeedback(null);
    try {
      await api.users.update(u.id, {
        fullName: u.fullName,
        role,
        preferredLanguage: u.preferredLanguage,
        isActive: u.isActive,
      });
      await loadUsers();
    } catch (err) {
      setFeedback({ type: 'err', text: err instanceof ApiError ? err.message : t.common.error });
    }
  }

  async function handleToggleActive(u: UserDto) {
    setFeedback(null);
    try {
      await api.users.update(u.id, {
        fullName: u.fullName,
        role: u.role,
        preferredLanguage: u.preferredLanguage,
        isActive: !u.isActive,
      });
      await loadUsers();
    } catch (err) {
      setFeedback({ type: 'err', text: err instanceof ApiError ? err.message : t.common.error });
    }
  }

  async function handleDeleteUser(id: string) {
    setFeedback(null);
    try {
      await api.users.delete(id);
      await loadUsers();
    } catch (err) {
      setFeedback({ type: 'err', text: err instanceof ApiError ? err.message : t.common.error });
    }
  }

  return (
    <div className="space-y-6">
      <h1 className="text-2xl font-bold text-slate-100">{t.settings.title}</h1>

      {!isAdmin && (
        <div className="flex items-center gap-2 rounded-lg border border-amber-500/30 bg-amber-500/10 p-3 text-sm text-amber-200">
          <ShieldAlert className="h-4 w-4 shrink-0" />
          <span>{t.settings.adminOnlyNotice}</span>
        </div>
      )}

      {feedback && (
        <div
          className={`flex items-center gap-2 rounded-lg border p-3 text-sm ${
            feedback.type === 'ok'
              ? 'border-emerald-500/30 bg-emerald-500/10 text-emerald-200'
              : 'border-red-500/30 bg-red-500/10 text-red-200'
          }`}
        >
          {feedback.type === 'ok' ? (
            <CheckCircle2 className="h-4 w-4 shrink-0" />
          ) : (
            <AlertCircle className="h-4 w-4 shrink-0" />
          )}
          <span>{feedback.text}</span>
        </div>
      )}

      {/* Tabs */}
      <div className="flex gap-2 border-b border-slate-800 pb-2">
        <button
          onClick={() => setTab('org')}
          className={`rounded-md px-4 py-2 text-sm font-medium ${
            tab === 'org'
              ? 'bg-cyan-500/15 text-cyan-300 ring-1 ring-cyan-500/30'
              : 'text-slate-400 hover:text-slate-200'
          }`}
        >
          {t.settings.orgTab}
        </button>
        {isAdmin && (
          <button
            onClick={() => setTab('users')}
            className={`rounded-md px-4 py-2 text-sm font-medium ${
              tab === 'users'
                ? 'bg-cyan-500/15 text-cyan-300 ring-1 ring-cyan-500/30'
                : 'text-slate-400 hover:text-slate-200'
            }`}
          >
            {t.settings.usersTab} ({users.length})
          </button>
        )}
      </div>

      {tab === 'org' && (
        <form
          onSubmit={handleSaveOrg}
          className="max-w-xl space-y-4 rounded-xl border border-slate-800 bg-slate-900/80 p-6"
        >
          <div>
            <label className="mb-1 block text-xs font-medium text-slate-400">
              {t.settings.orgCode}
            </label>
            <input
              type="text"
              disabled
              value={org?.code ?? ''}
              className="w-full rounded-lg border border-slate-800 bg-slate-950 px-3 py-2 text-sm font-mono text-slate-500"
            />
          </div>
          <div>
            <label className="mb-1 block text-xs font-medium text-slate-300">
              {t.settings.orgName}
            </label>
            <input
              type="text"
              disabled={!isAdmin}
              required
              value={orgName}
              onChange={(e) => setOrgName(e.target.value)}
              className="w-full rounded-lg border border-slate-700 bg-slate-950 px-3 py-2 text-sm text-slate-100 disabled:opacity-60"
            />
          </div>
          <div>
            <label className="mb-1 block text-xs font-medium text-slate-300">
              {t.settings.industry}
            </label>
            <input
              type="text"
              disabled={!isAdmin}
              value={industry}
              onChange={(e) => setIndustry(e.target.value)}
              className="w-full rounded-lg border border-slate-700 bg-slate-950 px-3 py-2 text-sm text-slate-100 disabled:opacity-60"
            />
          </div>
          <div>
            <label className="mb-1 block text-xs font-medium text-slate-300">
              {t.settings.defaultLang}
            </label>
            <select
              disabled={!isAdmin}
              value={defaultLang}
              onChange={(e) => setDefaultLang(e.target.value)}
              className="w-full rounded-lg border border-slate-700 bg-slate-950 px-3 py-2 text-sm text-slate-100 disabled:opacity-60"
            >
              <option value="tr">Türkçe (TR)</option>
              <option value="en">English (EN)</option>
            </select>
          </div>
          {isAdmin && (
            <button
              type="submit"
              className="inline-flex items-center gap-2 rounded-lg bg-cyan-600 px-4 py-2 text-sm font-medium text-white hover:bg-cyan-500"
            >
              <Save className="h-4 w-4" />
              {t.settings.save}
            </button>
          )}
        </form>
      )}

      {tab === 'users' && isAdmin && (
        <div className="space-y-4">
          <div className="flex justify-end">
            <button
              onClick={() => setShowAdd(!showAdd)}
              className="inline-flex items-center gap-2 rounded-lg bg-cyan-600 px-4 py-2 text-sm font-medium text-white hover:bg-cyan-500"
            >
              <Plus className="h-4 w-4" />
              {t.settings.addUser}
            </button>
          </div>

          {showAdd && (
            <form
              onSubmit={handleCreateUser}
              className="grid grid-cols-1 gap-4 rounded-xl border border-slate-800 bg-slate-900/90 p-5 md:grid-cols-5"
            >
              <input
                type="text"
                required
                placeholder={t.auth.fullName}
                value={newName}
                onChange={(e) => setNewName(e.target.value)}
                className="rounded-lg border border-slate-700 bg-slate-950 px-3 py-2 text-sm text-slate-100"
              />
              <input
                type="email"
                required
                placeholder={t.auth.email}
                value={newEmail}
                onChange={(e) => setNewEmail(e.target.value)}
                className="rounded-lg border border-slate-700 bg-slate-950 px-3 py-2 text-sm text-slate-100"
              />
              <input
                type="password"
                required
                minLength={6}
                placeholder={t.auth.password}
                value={newPassword}
                onChange={(e) => setNewPassword(e.target.value)}
                className="rounded-lg border border-slate-700 bg-slate-950 px-3 py-2 text-sm text-slate-100"
              />
              <select
                value={newRole}
                onChange={(e) => setNewRole(e.target.value as UserRole)}
                className="rounded-lg border border-slate-700 bg-slate-950 px-3 py-2 text-sm text-slate-100"
              >
                <option value="Admin">{t.roles.Admin}</option>
                <option value="Engineer">{t.roles.Engineer}</option>
                <option value="Operator">{t.roles.Operator}</option>
                <option value="Viewer">{t.roles.Viewer}</option>
              </select>
              <div className="flex gap-2">
                <button
                  type="submit"
                  className="flex-1 rounded-lg bg-emerald-600 px-3 py-2 text-sm font-medium text-white hover:bg-emerald-500"
                >
                  {t.settings.create}
                </button>
                <button
                  type="button"
                  onClick={() => setShowAdd(false)}
                  className="rounded-lg border border-slate-700 px-3 py-2 text-sm text-slate-300 hover:bg-slate-800"
                >
                  {t.settings.cancel}
                </button>
              </div>
            </form>
          )}

          <div className="overflow-hidden rounded-xl border border-slate-800 bg-slate-900/80">
            <table className="w-full text-left text-sm">
              <thead className="border-b border-slate-800 bg-slate-900 text-xs uppercase text-slate-400">
                <tr>
                  <th className="px-4 py-3">{t.auth.fullName}</th>
                  <th className="px-4 py-3">{t.auth.email}</th>
                  <th className="px-4 py-3">{t.settings.role}</th>
                  <th className="px-4 py-3">{t.settings.status}</th>
                  <th className="px-4 py-3 text-right">{t.settings.actions}</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-800">
                {users.map((u) => (
                  <tr key={u.id} className="hover:bg-slate-800/40">
                    <td className="px-4 py-3 font-medium text-slate-200">{u.fullName}</td>
                    <td className="px-4 py-3 font-mono text-xs text-slate-400">{u.email}</td>
                    <td className="px-4 py-3">
                      <select
                        value={u.role}
                        onChange={(e) => handleRoleChange(u, e.target.value as UserRole)}
                        className="rounded border border-slate-700 bg-slate-950 px-2 py-1 text-xs text-slate-200"
                      >
                        <option value="Admin">{t.roles.Admin}</option>
                        <option value="Engineer">{t.roles.Engineer}</option>
                        <option value="Operator">{t.roles.Operator}</option>
                        <option value="Viewer">{t.roles.Viewer}</option>
                      </select>
                    </td>
                    <td className="px-4 py-3">
                      <button
                        onClick={() => handleToggleActive(u)}
                        className={`rounded-full px-2.5 py-0.5 text-xs font-medium ${
                          u.isActive
                            ? 'bg-emerald-500/15 text-emerald-300'
                            : 'bg-slate-700 text-slate-400'
                        }`}
                      >
                        {u.isActive ? t.settings.active : t.settings.inactive}
                      </button>
                    </td>
                    <td className="px-4 py-3 text-right">
                      {u.id !== user?.id && (
                        <button
                          onClick={() => handleDeleteUser(u.id)}
                          className="rounded p-1.5 text-slate-400 hover:bg-red-500/10 hover:text-red-400"
                          title={t.settings.delete}
                        >
                          <Trash2 className="h-4 w-4" />
                        </button>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}
    </div>
  );
}
