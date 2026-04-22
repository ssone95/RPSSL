import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useNavigate } from 'react-router-dom'
import { useMeContext } from '../contexts/MeContext'
import { useToast } from '../contexts/ToastContext'
import { updateDisplayName, deactivateMyProfile, reactivateMyProfile } from '../api/v2/players'
import { deactivateMe, reactivateMe } from '../api/v2/users'
import { ConfirmModal } from '../components/ConfirmModal'

export default function ProfilePage() {
  const { t } = useTranslation()
  const { me, refresh } = useMeContext()
  const { showToast } = useToast()
  const navigate = useNavigate()

  const [displayName, setDisplayName] = useState(me?.player?.displayName ?? '')
  const [dnError, setDnError] = useState<string | null>(null)
  const [dnSaving, setDnSaving] = useState(false)

  const [modal, setModal] = useState<
    'deactivateProfile' | 'reactivateProfile' | 'deactivateAccount' | 'reactivateAccount' | null
  >(null)

  const saveDisplayName = async () => {
    setDnSaving(true)
    setDnError(null)
    try {
      await updateDisplayName(displayName || null)
      await refresh()
      showToast(t('profile.saveSuccess'), 'success')
    } catch (err: unknown) {
      setDnError(err instanceof Error ? err.message : t('errors.unknown'))
    } finally {
      setDnSaving(false)
    }
  }

  const handleDeactivateProfile = async () => {
    setModal(null)
    await deactivateMyProfile()
    await refresh()
    showToast(t('profile.deactivateProfileSuccess'), 'success')
  }

  const handleReactivateProfile = async () => {
    setModal(null)
    await reactivateMyProfile()
    await refresh()
    showToast(t('profile.reactivateProfileSuccess'), 'success')
  }

  const handleDeactivateAccount = async () => {
    setModal(null)
    await deactivateMe()
    showToast(t('profile.deactivateAccountSuccess'), 'success')
    navigate('/')
  }

  const handleReactivateAccount = async () => {
    setModal(null)
    await reactivateMe()
    await refresh()
    showToast(t('profile.reactivateAccountSuccess'), 'success')
  }

  if (!me) return null

  const playerIsInactive = me.player !== null && me.player.isSuspended
  const showReactivateProfile = playerIsInactive

  return (
    <main className="container mx-auto max-w-xl px-4 py-12">
      <h1 className="mb-8 text-3xl font-semibold tracking-tight">{t('profile.title')}</h1>

      <section className="mb-8 flex flex-col gap-4 rounded-xl border border-slate-200 bg-white p-6 shadow-sm dark:border-slate-800 dark:bg-slate-900">
        <div>
          <label className="mb-1 block text-sm font-medium text-slate-700 dark:text-slate-300">
            {t('profile.username')}
          </label>
          <p className="rounded-md bg-slate-50 px-3 py-2 text-sm text-slate-900 dark:bg-slate-800 dark:text-slate-100">
            {me.user.username}
          </p>
        </div>
        <div>
          <label className="mb-1 block text-sm font-medium text-slate-700 dark:text-slate-300">
            {t('profile.email')}
          </label>
          <p className="rounded-md bg-slate-50 px-3 py-2 text-sm text-slate-900 dark:bg-slate-800 dark:text-slate-100">
            {me.user.email}
          </p>
        </div>
        <div>
          <label className="mb-1 block text-sm font-medium text-slate-700 dark:text-slate-300">
            {t('profile.displayName')}
          </label>
          <div className="flex gap-2">
            <input
              type="text"
              value={displayName}
              onChange={(e) => setDisplayName(e.target.value)}
              className="flex-1 rounded-md border border-slate-300 bg-white px-3 py-2 text-sm text-slate-900 focus:border-indigo-500 focus:outline-none focus:ring-1 focus:ring-indigo-500 dark:border-slate-700 dark:bg-slate-800 dark:text-slate-100"
            />
            <button
              type="button"
              onClick={() => void saveDisplayName()}
              disabled={dnSaving}
              className="rounded-md bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-500 disabled:opacity-60"
            >
              {t('common.save')}
            </button>
          </div>
          {dnError && (
            <p className="mt-1 text-sm text-red-600 dark:text-red-400">{dnError}</p>
          )}
        </div>
      </section>

      <section className="flex flex-col gap-3">
        <h2 className="text-sm font-semibold uppercase tracking-wide text-slate-500 dark:text-slate-400">
          {t('profile.deactivateProfile')}
        </h2>
        <button
          type="button"
          onClick={() => setModal('deactivateProfile')}
          className="rounded-md border border-red-300 px-4 py-2 text-sm font-medium text-red-600 hover:bg-red-50 dark:border-red-700 dark:text-red-400 dark:hover:bg-red-500/10"
        >
          {t('profile.deactivateProfile')}
        </button>

        {showReactivateProfile && (
          <button
            type="button"
            onClick={() => setModal('reactivateProfile')}
            className="rounded-md border border-green-300 px-4 py-2 text-sm font-medium text-green-600 hover:bg-green-50 dark:border-green-700 dark:text-green-400 dark:hover:bg-green-500/10"
          >
            {t('profile.reactivateProfile')}
          </button>
        )}

        <h2 className="mt-4 text-sm font-semibold uppercase tracking-wide text-slate-500 dark:text-slate-400">
          {t('profile.deactivateAccount')}
        </h2>
        <button
          type="button"
          onClick={() => setModal('deactivateAccount')}
          className="rounded-md border border-red-300 px-4 py-2 text-sm font-medium text-red-600 hover:bg-red-50 dark:border-red-700 dark:text-red-400 dark:hover:bg-red-500/10"
        >
          {t('profile.deactivateAccount')}
        </button>
      </section>

      <ConfirmModal
        open={modal === 'deactivateProfile'}
        title={t('profile.deactivateProfile')}
        message={t('profile.confirmDeactivateProfile')}
        confirmLabel={t('profile.deactivateProfile')}
        onConfirm={() => void handleDeactivateProfile()}
        onCancel={() => setModal(null)}
      />
      <ConfirmModal
        open={modal === 'reactivateProfile'}
        title={t('profile.reactivateProfile')}
        message={t('profile.reactivateProfile')}
        confirmLabel={t('profile.reactivateProfile')}
        onConfirm={() => void handleReactivateProfile()}
        onCancel={() => setModal(null)}
      />
      <ConfirmModal
        open={modal === 'deactivateAccount'}
        title={t('profile.deactivateAccount')}
        message={t('profile.confirmDeactivateAccount')}
        confirmLabel={t('profile.deactivateAccount')}
        onConfirm={() => void handleDeactivateAccount()}
        onCancel={() => setModal(null)}
      />
      <ConfirmModal
        open={modal === 'reactivateAccount'}
        title={t('profile.reactivateAccount')}
        message={t('profile.reactivateAccount')}
        confirmLabel={t('profile.reactivateAccount')}
        onConfirm={() => void handleReactivateAccount()}
        onCancel={() => setModal(null)}
      />
    </main>
  )
}
