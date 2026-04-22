import { useBlocker, useNavigate, useParams, Link } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { useCallback, useEffect, useRef, useState } from 'react'
import { useMeContext } from '../contexts/MeContext'
import { useGameRoom } from '../hooks/useGameRoom'
import { ConfirmModal } from '../components/ConfirmModal'
import LobbyView from '../components/game/LobbyView'
import ActiveView from '../components/game/ActiveView'
import CompletedView from '../components/game/CompletedView'
import AbortedView from '../components/game/AbortedView'
import { useToast } from '../contexts/ToastContext'

export default function GameRoomPage() {
  const { gameGuid } = useParams<{ gameGuid: string }>()
  const { state, submitMove, leave, retry } = useGameRoom(gameGuid!)
  const { me } = useMeContext()
  const { t } = useTranslation()
  const navigate = useNavigate()
  const { showToast } = useToast()
  const myPlayerGuid = me?.player?.playerGuid ?? ''
  const leavingRef = useRef(false)
  const [leaveInProgress, setLeaveInProgress] = useState(false)
  const shouldConfirmLeave = !!state.gameGuid && (state.status === 'Pending' || state.status === 'Active')

  const blocker = useBlocker(
    useCallback(
      ({ currentLocation, nextLocation }) =>
        shouldConfirmLeave &&
        !leavingRef.current &&
        currentLocation.pathname !== nextLocation.pathname,
      [shouldConfirmLeave],
    ),
  )

  const [showCompleted, setShowCompleted] = useState(false)
  useEffect(() => {
    if (state.status !== 'Completed') return
    const timer = setTimeout(() => setShowCompleted(true), 10_000)
    return () => clearTimeout(timer)
  }, [state.status])

  const leaveAndContinue = useCallback(
    async (continueNavigation: () => void) => {
      setLeaveInProgress(true)
      try {
        await leave()
        leavingRef.current = true
        continueNavigation()
      } catch {
        leavingRef.current = false
        showToast(t('game.leaveFailed'), 'error')
      } finally {
        setLeaveInProgress(false)
      }
    },
    [leave, showToast, t],
  )

  const handleExplicitLeave = useCallback(() => {
    void leaveAndContinue(() => navigate('/leaderboards'))
  }, [leaveAndContinue, navigate])

  const handleConfirmNavigation = useCallback(() => {
    void leaveAndContinue(() => blocker.proceed?.())
  }, [blocker, leaveAndContinue])

  const handleCancelNavigation = useCallback(() => {
    blocker.reset?.()
  }, [blocker])

  const renderView = () => {
    if (!state.gameGuid) {
      return (
        <div className="flex items-center justify-center py-16 text-slate-500 dark:text-slate-400">
          {t('common.loading')}
        </div>
      )
    }
    switch (state.status) {
      case 'Pending':
        return <LobbyView state={state} myPlayerGuid={myPlayerGuid} onLeave={handleExplicitLeave} />
      case 'Active':
        return <ActiveView state={state} myPlayerGuid={myPlayerGuid} onSubmitMove={submitMove} />
      case 'Completed':
        if (!showCompleted) {
          return <ActiveView state={state} myPlayerGuid={myPlayerGuid} onSubmitMove={submitMove} />
        }
        return <CompletedView state={state} myPlayerGuid={myPlayerGuid} />
      case 'Aborted':
        return <AbortedView state={state} />
    }
  }

  return (
    <div className="flex flex-col gap-4 py-4">
      {state.connection === 'join_failed' && (
        <div className="flex items-center justify-between rounded-md bg-red-100 px-4 py-3 text-sm text-red-800 dark:bg-red-900 dark:text-red-200">
          <span>
            {state.errorCode
              ? t(`errors.${state.errorCode}`, { defaultValue: t('game.couldNotJoin') })
              : t('game.couldNotJoin')}
          </span>
          <Link
            to="/"
            className="rounded px-3 py-1 font-semibold underline hover:no-underline focus:outline-none"
          >
            {t('common.goHome')}
          </Link>
        </div>
      )}
      {state.connection === 'failed' && (
        <div className="flex items-center justify-between rounded-md bg-red-100 px-4 py-3 text-sm text-red-800 dark:bg-red-900 dark:text-red-200">
          <span>{t('game.connectionLost')}</span>
          <button
            type="button"
            onClick={() => void retry()}
            className="rounded px-3 py-1 font-semibold underline hover:no-underline focus:outline-none"
          >
            {t('game.retryConnection')}
          </button>
        </div>
      )}
      {renderView()}
      <ConfirmModal
        open={blocker.state === 'blocked'}
        title={t('game.leaveConfirmTitle')}
        message={t('game.leaveConfirmMessage')}
        confirmLabel={leaveInProgress ? t('game.leaving') : t('game.leaveGame')}
        onConfirm={handleConfirmNavigation}
        onCancel={handleCancelNavigation}
      />
    </div>
  )
}
