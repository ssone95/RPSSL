import { useCallback, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { getApiErrorCode } from '../api/v2/errors'
import { ConflictError } from '../api/v2/http'
import { useMeContext } from '../contexts/MeContext'
import { useToast } from '../contexts/ToastContext'

type Status = 'idle' | 'creating' | 'conflict'

type UseCreateGameResult = {
  trigger: () => Promise<void>
  status: Status
  activeGameGuid?: string
}

export function useCreateGame(
  create: () => Promise<{ gameGuid: string }>,
): UseCreateGameResult {
  const navigate = useNavigate()
  const { me } = useMeContext()
  const { showToast } = useToast()
  const { t } = useTranslation()
  const [status, setStatus] = useState<Status>('idle')
  const [activeGameGuid, setActiveGameGuid] = useState<string | undefined>()

  const trigger = useCallback(async () => {
    setStatus('creating')
    try {
      const result = await create()
      navigate(`/play/room/${result.gameGuid}`)
    } catch (error) {
      if (error instanceof ConflictError && error.code === 'active_game_exists') {
        setStatus('conflict')
        setActiveGameGuid(error.activeGame?.gameGuid ?? me?.activeGame?.gameGuid)
      } else {
        const code = getApiErrorCode(error)
        showToast(
          code ? t(`errors.${code}`, { defaultValue: t('errors.unknown') }) : t('errors.unknown'),
          'error',
        )
        setStatus('idle')
      }
    }
  }, [create, navigate, me?.activeGame?.gameGuid, showToast, t])

  return { trigger, status, activeGameGuid }
}
