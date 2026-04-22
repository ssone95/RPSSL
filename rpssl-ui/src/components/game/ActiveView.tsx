import { useTranslation } from 'react-i18next'
import type { Move } from '../../api/v2/types'
import type { RoomState } from '../../game/roomReducer'
import MovePicker from './MovePicker'
import Scoreboard from './Scoreboard'
import RoundHistoryStrip from './RoundHistoryStrip'

type Props = {
  state: RoomState
  myPlayerGuid: string
  onSubmitMove: (move: Move, roundNumber: number) => Promise<void>
}

export default function ActiveView({ state, myPlayerGuid, onSubmitMove }: Props) {
  const { t } = useTranslation()
  const currentRound = state.currentRound

  const handleSubmit = (move: Move) => {
    if (currentRound) {
      void onSubmitMove(move, currentRound.number)
    }
  }

  return (
    <div className="flex flex-col gap-6">
      <h1 className="text-2xl font-bold">
        {t('game.roundOf', { n: currentRound?.number ?? 0, m: state.totalRounds })}
      </h1>

      <MovePicker
        mySubmittedMove={currentRound?.mySubmittedMove}
        deadlineUtc={currentRound?.deadlineUtc}
        participantCount={state.participants.length}
        onSubmit={handleSubmit}
        disabled={!!currentRound?.mySubmittedMove}
      />

      <Scoreboard
        participants={state.participants}
        scores={state.cumulativeScores}
        myPlayerGuid={myPlayerGuid}
        showConnectionDot
      />

      <RoundHistoryStrip history={state.history} myPlayerGuid={myPlayerGuid} />
    </div>
  )
}
