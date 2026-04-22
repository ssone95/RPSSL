import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { banUser, unbanUser, suspendPlayer, unsuspendPlayer } from '../api/v2/admin'
import { reset } from '../api/v2/leaderboard'
import type { GameMode } from '../api/v2/types'
import { useToast } from '../contexts/ToastContext'
import { ConfirmModal } from '../components/ConfirmModal'

function FormField({ label, children }: { label: string; children: React.ReactNode }) {
  return (
    <div className="flex flex-col gap-1">
      <label className="text-sm font-medium text-slate-700 dark:text-slate-300">{label}</label>
      {children}
    </div>
  )
}

const inputClass =
  'rounded-md border border-slate-300 bg-white px-3 py-2 text-sm text-slate-900 focus:border-indigo-500 focus:outline-none focus:ring-1 focus:ring-indigo-500 dark:border-slate-700 dark:bg-slate-800 dark:text-slate-100'

const submitClass =
  'rounded-md bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-500 disabled:opacity-60'

export default function AdminPage() {
  const { t } = useTranslation()
  const { showToast } = useToast()

  const [banGuid, setBanGuid] = useState('')
  const [banReason, setBanReason] = useState('')
  const [banError, setBanError] = useState<string | null>(null)

  const [unbanGuid, setUnbanGuid] = useState('')
  const [unbanError, setUnbanError] = useState<string | null>(null)

  const [suspendGuid, setSuspendGuid] = useState('')
  const [suspendUntil, setSuspendUntil] = useState('')
  const [suspendReason, setSuspendReason] = useState('')
  const [suspendError, setSuspendError] = useState<string | null>(null)

  const [unsuspendGuid, setUnsuspendGuid] = useState('')
  const [unsuspendError, setUnsuspendError] = useState<string | null>(null)

  const [resetMode, setResetMode] = useState<GameMode>('Pve')
  const [resetReason, setResetReason] = useState('')
  const [resetModalOpen, setResetModalOpen] = useState(false)
  const [resetError, setResetError] = useState<string | null>(null)

  const handleBan = async () => {
    setBanError(null)
    try {
      await banUser(banGuid, banReason)
      showToast(t('admin.success'), 'success')
      setBanGuid('')
      setBanReason('')
    } catch (err: unknown) {
      setBanError(err instanceof Error ? err.message : t('errors.unknown'))
    }
  }

  const handleUnban = async () => {
    setUnbanError(null)
    try {
      await unbanUser(unbanGuid)
      showToast(t('admin.success'), 'success')
      setUnbanGuid('')
    } catch (err: unknown) {
      setUnbanError(err instanceof Error ? err.message : t('errors.unknown'))
    }
  }

  const handleSuspend = async () => {
    setSuspendError(null)
    try {
      await suspendPlayer(suspendGuid, suspendUntil, suspendReason)
      showToast(t('admin.success'), 'success')
      setSuspendGuid('')
      setSuspendUntil('')
      setSuspendReason('')
    } catch (err: unknown) {
      setSuspendError(err instanceof Error ? err.message : t('errors.unknown'))
    }
  }

  const handleUnsuspend = async () => {
    setUnsuspendError(null)
    try {
      await unsuspendPlayer(unsuspendGuid)
      showToast(t('admin.success'), 'success')
      setUnsuspendGuid('')
    } catch (err: unknown) {
      setUnsuspendError(err instanceof Error ? err.message : t('errors.unknown'))
    }
  }

  const handleReset = async () => {
    setResetModalOpen(false)
    setResetError(null)
    try {
      await reset(resetMode, resetReason || undefined)
      showToast(t('admin.resetSuccess', { mode: t(`leaderboard.${resetMode}`) }), 'success')
      setResetReason('')
    } catch (err: unknown) {
      setResetError(err instanceof Error ? err.message : t('errors.unknown'))
    }
  }

  return (
    <main className="container mx-auto max-w-2xl px-4 py-12">
      <h1 className="mb-8 text-3xl font-semibold tracking-tight">{t('admin.title')}</h1>

      <section className="mb-8 rounded-xl border border-slate-200 bg-white p-6 shadow-sm dark:border-slate-800 dark:bg-slate-900">
        <h2 className="mb-4 text-lg font-medium">{t('admin.banSection')}</h2>
        <div className="flex flex-col gap-4">
          <FormField label={t('admin.banUser')}>
            <div className="flex flex-col gap-3">
              <input
                type="text"
                value={banGuid}
                onChange={(e) => setBanGuid(e.target.value)}
                placeholder={t('admin.userGuid')}
                className={inputClass}
              />
              <input
                type="text"
                value={banReason}
                onChange={(e) => setBanReason(e.target.value)}
                placeholder={t('admin.reason')}
                className={inputClass}
              />
              {banError && (
                <p className="text-sm text-red-600 dark:text-red-400">{banError}</p>
              )}
              <button type="button" onClick={() => void handleBan()} className={submitClass}>
                {t('admin.ban')}
              </button>
            </div>
          </FormField>

          <hr className="border-slate-200 dark:border-slate-700" />

          <FormField label={t('admin.unbanUser')}>
            <div className="flex flex-col gap-3">
              <input
                type="text"
                value={unbanGuid}
                onChange={(e) => setUnbanGuid(e.target.value)}
                placeholder={t('admin.userGuid')}
                className={inputClass}
              />
              {unbanError && (
                <p className="text-sm text-red-600 dark:text-red-400">{unbanError}</p>
              )}
              <button type="button" onClick={() => void handleUnban()} className={submitClass}>
                {t('admin.unban')}
              </button>
            </div>
          </FormField>
        </div>
      </section>

      <section className="mb-8 rounded-xl border border-slate-200 bg-white p-6 shadow-sm dark:border-slate-800 dark:bg-slate-900">
        <h2 className="mb-4 text-lg font-medium">{t('admin.suspendSection')}</h2>
        <div className="flex flex-col gap-4">
          <FormField label={t('admin.suspendPlayer')}>
            <div className="flex flex-col gap-3">
              <input
                type="text"
                value={suspendGuid}
                onChange={(e) => setSuspendGuid(e.target.value)}
                placeholder={t('admin.playerGuid')}
                className={inputClass}
              />
              <input
                type="datetime-local"
                value={suspendUntil}
                onChange={(e) => setSuspendUntil(e.target.value)}
                className={inputClass}
              />
              <input
                type="text"
                value={suspendReason}
                onChange={(e) => setSuspendReason(e.target.value)}
                placeholder={t('admin.reason')}
                className={inputClass}
              />
              {suspendError && (
                <p className="text-sm text-red-600 dark:text-red-400">{suspendError}</p>
              )}
              <button type="button" onClick={() => void handleSuspend()} className={submitClass}>
                {t('admin.suspend')}
              </button>
            </div>
          </FormField>

          <hr className="border-slate-200 dark:border-slate-700" />

          <FormField label={t('admin.unsuspendPlayer')}>
            <div className="flex flex-col gap-3">
              <input
                type="text"
                value={unsuspendGuid}
                onChange={(e) => setUnsuspendGuid(e.target.value)}
                placeholder={t('admin.playerGuid')}
                className={inputClass}
              />
              {unsuspendError && (
                <p className="text-sm text-red-600 dark:text-red-400">{unsuspendError}</p>
              )}
              <button type="button" onClick={() => void handleUnsuspend()} className={submitClass}>
                {t('admin.unsuspend')}
              </button>
            </div>
          </FormField>
        </div>
      </section>

      <section className="rounded-xl border border-slate-200 bg-white p-6 shadow-sm dark:border-slate-800 dark:bg-slate-900">
        <h2 className="mb-4 text-lg font-medium">{t('admin.resetSection')}</h2>
        <div className="flex flex-col gap-3">
          <FormField label={t('admin.mode')}>
            <select
              value={resetMode}
              onChange={(e) => setResetMode(e.target.value as GameMode)}
              className={inputClass}
            >
              <option value="Pve">{t('leaderboard.Pve')}</option>
              <option value="Pvp">{t('leaderboard.Pvp')}</option>
              <option value="PvpMultiplayer">{t('leaderboard.PvpMultiplayer')}</option>
            </select>
          </FormField>
          <FormField label={t('admin.reason')}>
            <input
              type="text"
              value={resetReason}
              onChange={(e) => setResetReason(e.target.value)}
              placeholder={t('admin.reason')}
              className={inputClass}
            />
          </FormField>
          {resetError && (
            <p className="text-sm text-red-600 dark:text-red-400">{resetError}</p>
          )}
          <button
            type="button"
            onClick={() => setResetModalOpen(true)}
            className="rounded-md border border-red-300 px-4 py-2 text-sm font-medium text-red-600 hover:bg-red-50 dark:border-red-700 dark:text-red-400 dark:hover:bg-red-500/10"
          >
            {t('admin.resetLeaderboardAndScoreboard')}
          </button>
        </div>
      </section>

      <ConfirmModal
        open={resetModalOpen}
        title={t('admin.confirmReset')}
        message={t('admin.confirmResetMessage', { mode: t(`leaderboard.${resetMode}`) })}
        confirmLabel={t('admin.resetLeaderboardAndScoreboard')}
        onConfirm={() => void handleReset()}
        onCancel={() => setResetModalOpen(false)}
      />
    </main>
  )
}
