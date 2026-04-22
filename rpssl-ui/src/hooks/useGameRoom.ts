import { useCallback, useEffect, useReducer, useRef } from 'react'
import { useTranslation } from 'react-i18next'
import type { Move } from '../api/v2/types'
import { getState, leave as leaveApi, submitMove as submitMoveApi } from '../api/v2/games'
import { ConflictError } from '../api/v2/http'
import { getApiErrorCode } from '../api/v2/errors'
import { useToast } from '../contexts/ToastContext'
import { gameClient } from '../signalr/gameClient'
import { initialRoomState, roomReducer } from '../game/roomReducer'
import type { RoomState } from '../game/roomReducer'

export function useGameRoom(gameGuid: string): {
  state: RoomState
  submitMove: (move: Move, roundNumber: number) => Promise<void>
  leave: () => Promise<void>
  retry: () => Promise<void>
  connectionStatus: RoomState['connection']
} {
  const [state, dispatch] = useReducer(roomReducer, initialRoomState)
  const { showToast } = useToast()
  const { t } = useTranslation()
  const unsubsRef = useRef<(() => void)[]>([])

  useEffect(() => {
    let active = true

    const setup = async () => {
      try {
        await gameClient.connect()
      } catch {
        if (active) {
          dispatch({ type: 'CONNECTION_STATUS_CHANGED', payload: 'failed' })
        }
        return
      }

      if (!active) return
      dispatch({ type: 'CONNECTION_STATUS_CHANGED', payload: 'connected' })

      const unsubs: (() => void)[] = []

      unsubs.push(
        gameClient.on('LobbyState', (payload) => {
          dispatch({ type: 'LOBBY_STATE', payload })
        }),
      )

      unsubs.push(
        gameClient.on('GameStarted', (payload) => {
          dispatch({ type: 'GAME_STARTED', payload })
        }),
      )

      unsubs.push(
        gameClient.on('RoundStarted', (payload) => {
          dispatch({ type: 'ROUND_STARTED', payload })
        }),
      )

      unsubs.push(
        gameClient.on('RoundResolved', (payload) => {
          dispatch({ type: 'ROUND_RESOLVED', payload })
        }),
      )

      unsubs.push(
        gameClient.on('MoveAcknowledged', (payload) => {
          dispatch({ type: 'MOVE_ACKNOWLEDGED', payload })
        }),
      )

      unsubs.push(
        gameClient.on('ParticipantConnectionChanged', (payload) => {
          dispatch({ type: 'PARTICIPANT_CONN_CHANGED', payload })
        }),
      )

      unsubs.push(
        gameClient.on('GameCompleted', (payload) => {
          dispatch({ type: 'GAME_COMPLETED', payload })
        }),
      )

      unsubs.push(
        gameClient.on('GameAborted', (payload) => {
          dispatch({ type: 'GAME_ABORTED', payload })
        }),
      )

      unsubs.push(
        gameClient.onReconnecting(() => {
          dispatch({ type: 'CONNECTION_STATUS_CHANGED', payload: 'reconnecting' })
        }),
      )

      unsubs.push(
        gameClient.onReconnected(async () => {
          try {
            const freshState = await gameClient.joinGame(gameGuid).catch(() => getState(gameGuid))
            if (!active) return
            dispatch({ type: 'REHYDRATE', payload: freshState })
            dispatch({ type: 'CONNECTION_STATUS_CHANGED', payload: 'connected' })
          } catch {
            if (active) {
              dispatch({ type: 'CONNECTION_STATUS_CHANGED', payload: 'failed' })
            }
          }
        }),
      )

      unsubs.push(
        gameClient.onFailed(() => {
          dispatch({ type: 'CONNECTION_STATUS_CHANGED', payload: 'failed' })
        }),
      )

      unsubsRef.current = unsubs

      let initialState
      try {
        initialState = await gameClient.joinGame(gameGuid)
      } catch (err) {
        if (active) {
          dispatch({ type: 'JOIN_FAILED', payload: getApiErrorCode(err) })
        }
        return
      }

      if (!active) return
      dispatch({ type: 'REHYDRATE', payload: initialState })
    }

    void setup()

    return () => {
      active = false
      unsubsRef.current.forEach((fn) => fn())
      unsubsRef.current = []
      gameClient.leaveGame(gameGuid).catch(() => {})
    }
  }, [gameGuid])

  const submitMove = useCallback(
    async (move: Move, roundNumber: number) => {
      dispatch({ type: 'MOVE_SUBMITTED_OPTIMISTIC', payload: move })
      try {
        await submitMoveApi(gameGuid, roundNumber, move)
      } catch (err) {
        if (err instanceof ConflictError && err.code === 'move_already_submitted') {
          return
        }
        dispatch({ type: 'MOVE_SUBMIT_FAILED' })
        const code = getApiErrorCode(err)
        showToast(
          code ? t(`errors.${code}`, { defaultValue: t('errors.unknown') }) : t('errors.unknown'),
          'error',
        )
      }
    },
    [gameGuid, showToast, t],
  )

  const leave = useCallback(async () => {
    await leaveApi(gameGuid)
    await gameClient.leaveGame(gameGuid).catch(() => {})
  }, [gameGuid])

  const retry = useCallback(async () => {
    try {
      await gameClient.connect()
      const freshState = await gameClient.joinGame(gameGuid).catch(() => getState(gameGuid))
      dispatch({ type: 'REHYDRATE', payload: freshState })
      dispatch({ type: 'CONNECTION_STATUS_CHANGED', payload: 'connected' })
    } catch {
      dispatch({ type: 'CONNECTION_STATUS_CHANGED', payload: 'failed' })
    }
  }, [gameGuid])

  return {
    state,
    submitMove,
    leave,
    retry,
    connectionStatus: state.connection,
  }
}
