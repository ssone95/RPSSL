import type { ParticipantView } from '../../api/v2/types'
import ConnectionDot from './ConnectionDot'

type Props = {
  participants: ParticipantView[]
  scores: Record<string, number>
  myPlayerGuid: string
  showConnectionDot?: boolean
}

export default function Scoreboard({
  participants,
  scores,
  myPlayerGuid,
  showConnectionDot,
}: Props) {
  const sorted = [...participants].sort(
    (a, b) => (scores[b.playerGuid] ?? 0) - (scores[a.playerGuid] ?? 0),
  )

  return (
    <div className="overflow-x-auto rounded-lg border border-slate-200 dark:border-slate-700">
      <table className="min-w-full text-sm">
        <tbody>
          {sorted.map((p) => {
            const isMe = p.playerGuid === myPlayerGuid
            return (
              <tr
                key={p.playerGuid}
                className="border-b border-slate-100 last:border-0 dark:border-slate-800"
              >
                <td className="px-4 py-2">
                  <span className={isMe ? 'font-bold' : 'font-medium'}>
                    {p.displayName ?? p.playerGuid}
                  </span>
                </td>
                <td className="px-4 py-2 text-right tabular-nums">
                  {scores[p.playerGuid] ?? 0}
                </td>
                {showConnectionDot && (
                  <td className="px-4 py-2">
                    <ConnectionDot connected={p.isConnected} />
                  </td>
                )}
              </tr>
            )
          })}
        </tbody>
      </table>
    </div>
  )
}
