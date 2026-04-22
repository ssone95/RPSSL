import { useEffect, useMemo, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { getScoreboard, getTop } from '../api/v2/leaderboard'
import type {
  GameMode,
  LeaderboardEntryDto,
  ScoreboardMatchDto,
  ScoreboardParticipantDto,
} from '../api/v2/types'
import { useMeContext } from '../contexts/MeContext'
import { TabBar } from '../components/shared/TabBar'
import { LoadingSkeleton } from '../components/shared/LoadingSkeleton'
import { EmptyState } from '../components/shared/EmptyState'

const MODES: GameMode[] = ['Pve', 'Pvp', 'PvpMultiplayer']
const VIEWS = ['leaderboard', 'scoreboard'] as const

type LeaderboardView = (typeof VIEWS)[number]
type LeaderboardPageData = {
  key: string | null
  entries: LeaderboardEntryDto[] | null
  matches: ScoreboardMatchDto[] | null
  error: string | null
}

function getParticipantName(participant: ScoreboardParticipantDto) {
  return participant.displayName ?? participant.username
}

function getMatchWinner(match: ScoreboardMatchDto) {
  if (match.result === 'Draw' || match.winnerPlayerGuid === null) {
    return null
  }

  return match.participants.find((participant) => participant.playerGuid === match.winnerPlayerGuid) ?? null
}

export function LeaderboardsPage() {
  const { t, i18n } = useTranslation()
  const { me } = useMeContext()
  const [searchParams, setSearchParams] = useSearchParams()

  const rawMode = searchParams.get('mode')
  const activeMode: GameMode = MODES.includes(rawMode as GameMode)
    ? (rawMode as GameMode)
    : 'Pve'
  const rawView = searchParams.get('view')
  const activeView: LeaderboardView = VIEWS.includes(rawView as LeaderboardView)
    ? (rawView as LeaderboardView)
    : 'leaderboard'

  const requestKey = `${activeView}:${activeMode}`

  const [data, setData] = useState<LeaderboardPageData>({
    key: null,
    entries: null,
    matches: null,
    error: null,
  })

  const loading = data.key !== requestKey
  const error = data.key === requestKey ? data.error : null
  const entries = data.key === requestKey ? data.entries : null
  const matches = data.key === requestKey ? data.matches : null

  const dateFormatter = useMemo(
    () =>
      new Intl.DateTimeFormat(i18n.language, {
        dateStyle: 'medium',
        timeStyle: 'short',
      }),
    [i18n.language],
  )

  useEffect(() => {
    let cancelled = false
    if (activeView === 'leaderboard') {
      getTop(activeMode, 10)
        .then((data) => {
          if (!cancelled) {
            setData({ key: requestKey, entries: data, matches: null, error: null })
          }
        })
        .catch((err: unknown) => {
          if (!cancelled) {
            setData({
              key: requestKey,
              entries: null,
              matches: null,
              error: err instanceof Error ? err.message : t('errors.unknown'),
            })
          }
        })
    } else {
      getScoreboard(activeMode)
        .then((data) => {
          if (!cancelled) {
            setData({ key: requestKey, entries: null, matches: data, error: null })
          }
        })
        .catch((err: unknown) => {
          if (!cancelled) {
            setData({
              key: requestKey,
              entries: null,
              matches: null,
              error: err instanceof Error ? err.message : t('errors.unknown'),
            })
          }
        })
    }
    return () => {
      cancelled = true
    }
  }, [activeMode, activeView, requestKey, t])

  const modeTabs = MODES.map((m) => ({ key: m, label: t(`leaderboard.${m}`) }))
  const viewTabs = VIEWS.map((view) => ({
    key: view,
    label: t(`leaderboard.view.${view}`),
  }))

  const updateQuery = (next: Partial<{ mode: GameMode; view: LeaderboardView }>) => {
    const params = new URLSearchParams(searchParams)
    params.set('mode', next.mode ?? activeMode)
    params.set('view', next.view ?? activeView)
    setSearchParams(params)
  }

  const formatCompletedAt = (completedAtValue: string) => {
    const completedAt = new Date(completedAtValue)
    if (Number.isNaN(completedAt.getTime())) {
      return completedAtValue
    }

    return dateFormatter.format(completedAt)
  }

  return (
    <section className="flex flex-col gap-6 py-12">
      <header className="space-y-2">
        <h1 className="text-3xl font-semibold tracking-tight sm:text-4xl">
          {t('leaderboard.title')}
        </h1>
        <p className="text-slate-600 dark:text-slate-300">
          {t(
            activeView === 'leaderboard'
              ? 'leaderboard.subtitle'
              : 'leaderboard.scoreboardSubtitle',
          )}
        </p>
      </header>

      <TabBar
        tabs={viewTabs}
        activeKey={activeView}
        onChange={(key) => updateQuery({ view: key as LeaderboardView })}
      />

      <TabBar
        tabs={modeTabs}
        activeKey={activeMode}
        onChange={(key) => updateQuery({ mode: key as GameMode })}
      />

      {error && (
        <p className="rounded-md bg-red-50 p-3 text-sm text-red-700 dark:bg-red-500/10 dark:text-red-300">
          {error}
        </p>
      )}

      {loading && <LoadingSkeleton rows={5} />}

      {!loading && activeView === 'leaderboard' && entries !== null && entries.length === 0 && (
        <EmptyState message={t('leaderboard.empty')} />
      )}

      {!loading && activeView === 'scoreboard' && matches !== null && matches.length === 0 && (
        <EmptyState message={t('leaderboard.scoreboardEmpty')} />
      )}

      {!loading && activeView === 'leaderboard' && entries !== null && entries.length > 0 && (
        <div className="overflow-x-auto rounded-xl border border-slate-200 bg-white shadow-sm dark:border-slate-800 dark:bg-slate-900">
          <table className="min-w-full divide-y divide-slate-200 dark:divide-slate-800">
            <thead className="bg-slate-50 text-left text-xs font-medium uppercase tracking-wide text-slate-500 dark:bg-slate-900/60 dark:text-slate-400">
              <tr>
                <th className="px-4 py-3">{t('leaderboard.rank')}</th>
                <th className="px-4 py-3">{t('leaderboard.displayName')}</th>
                <th className="px-4 py-3 text-right">{t('leaderboard.wins')}</th>
                <th className="px-4 py-3 text-right">{t('leaderboard.losses')}</th>
                <th className="px-4 py-3 text-right">{t('leaderboard.draws')}</th>
                <th className="px-4 py-3 text-right">{t('leaderboard.points')}</th>
                <th className="px-4 py-3 text-right">{t('leaderboard.gamesPlayed')}</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-200 text-sm dark:divide-slate-800">
              {entries.map((entry) => {
                const isMe = me?.user.username === entry.username
                const name = entry.displayName ?? entry.username
                return (
                  <tr
                    key={entry.playerGuid}
                    className={
                      isMe ? 'bg-indigo-50/60 dark:bg-indigo-500/10' : undefined
                    }
                  >
                    <td className="px-4 py-3 font-medium">{entry.rank ?? 0}</td>
                    <td className="px-4 py-3">
                      <span className="font-medium">{name}</span>
                      {isMe && (
                        <span className="ml-2 rounded-full bg-indigo-100 px-2 py-0.5 text-[11px] font-medium text-indigo-700 dark:bg-indigo-500/20 dark:text-indigo-200">
                          {t('leaderboard.you')}
                        </span>
                      )}
                    </td>
                    <td className="px-4 py-3 text-right">{entry.totalWins}</td>
                    <td className="px-4 py-3 text-right">{entry.totalLosses}</td>
                    <td className="px-4 py-3 text-right">{entry.totalDraws}</td>
                    <td className="px-4 py-3 text-right font-semibold">
                      {entry.totalPoints}
                    </td>
                    <td className="px-4 py-3 text-right">{entry.gamesPlayed}</td>
                  </tr>
                )
              })}
            </tbody>
          </table>
        </div>
      )}

      {!loading && activeView === 'scoreboard' && matches !== null && matches.length > 0 && (
        <div className="grid gap-4">
          {matches.map((match) => {
            const completedAt = formatCompletedAt(match.completedAt)
            const winner = getMatchWinner(match)
            const resultLabel = winner
              ? t('leaderboard.scoreboardWinner', { name: getParticipantName(winner) })
              : t('leaderboard.scoreboardDraw')
            const participants = [...match.participants].sort((a, b) => a.seat - b.seat)

            return (
              <article
                key={match.gameGuid}
                aria-label={t('leaderboard.scoreboardMatchLabel', {
                  mode: t(`leaderboard.${match.mode}`),
                  completedAt,
                })}
                className="rounded-xl border border-slate-200 bg-white p-4 shadow-sm dark:border-slate-800 dark:bg-slate-900 sm:p-5"
              >
                <div className="flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
                  <div className="space-y-1">
                    <div className="flex flex-wrap items-center gap-2">
                      <span className="rounded-full bg-indigo-50 px-2.5 py-1 text-xs font-semibold text-indigo-700 dark:bg-indigo-500/15 dark:text-indigo-200">
                        {t(`leaderboard.${match.mode}`)}
                      </span>
                      <span className="text-sm text-slate-500 dark:text-slate-400">
                        {t('leaderboard.completedAtValue', { completedAt })}
                      </span>
                    </div>
                    <p className="text-lg font-semibold text-slate-950 dark:text-slate-50">
                      {resultLabel}
                    </p>
                  </div>
                  <div className="rounded-lg bg-slate-50 px-3 py-2 text-sm font-medium text-slate-700 dark:bg-slate-800 dark:text-slate-200">
                    {t('leaderboard.finalScores')}
                  </div>
                </div>

                <div role="list" className="mt-4 grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
                  {participants.map((participant) => {
                    const isMe = me?.player?.playerGuid === participant.playerGuid
                    const name = getParticipantName(participant)

                    return (
                      <div
                        key={`${match.gameGuid}:${participant.playerGuid}`}
                        role="listitem"
                        aria-label={t('leaderboard.scoreboardParticipantLabel', {
                          name,
                          score: participant.finalScore,
                        })}
                        className={
                          isMe
                            ? 'rounded-lg border border-indigo-200 bg-indigo-50/70 p-3 dark:border-indigo-500/30 dark:bg-indigo-500/10'
                            : 'rounded-lg border border-slate-200 bg-slate-50 p-3 dark:border-slate-800 dark:bg-slate-950/40'
                        }
                      >
                        <div className="flex items-start justify-between gap-3">
                          <div className="min-w-0">
                            <p className="truncate font-medium text-slate-950 dark:text-slate-50">
                              {name}
                              {isMe && (
                                <span className="ml-2 rounded-full bg-indigo-100 px-2 py-0.5 text-[11px] font-medium text-indigo-700 dark:bg-indigo-500/20 dark:text-indigo-200">
                                  {t('leaderboard.you')}
                                </span>
                              )}
                            </p>
                            {participant.displayName && participant.displayName !== participant.username && (
                              <p className="truncate text-xs text-slate-500 dark:text-slate-400">
                                {participant.username}
                              </p>
                            )}
                            <p className="mt-1 text-xs text-slate-500 dark:text-slate-400">
                              {t('leaderboard.seat', { seat: participant.seat })}
                            </p>
                          </div>
                          <div className="text-right">
                            <p className="text-2xl font-semibold text-slate-950 dark:text-slate-50">
                              {participant.finalScore}
                            </p>
                            <p className="text-xs text-slate-500 dark:text-slate-400">
                              {t(`leaderboard.result.${participant.result}`)}
                            </p>
                          </div>
                        </div>
                      </div>
                    )
                  })}
                </div>
              </article>
            )
          })}
        </div>
      )}
    </section>
  )
}
