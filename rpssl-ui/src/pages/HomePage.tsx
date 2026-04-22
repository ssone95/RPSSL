import { useNavigate } from 'react-router-dom'

type ModeKey = 'pve' | 'pvp' | 'multi'

type Mode = {
  key: ModeKey
  title: string
  description: string
  disabled?: boolean
  badge?: string
}

const modes: Mode[] = [
  {
    key: 'pve',
    title: 'PvE',
    description: 'Play against a bot. Good for warm-ups.',
  },
  {
    key: 'pvp',
    title: 'PvP',
    description: 'One-on-one match against another player.',
  },
  {
    key: 'multi',
    title: 'Multi PvP',
    description: 'Up to 9 players in a single match.',
    disabled: true,
    badge: 'Coming soon',
  },
]

export function HomePage() {
  const navigate = useNavigate()

  const pick = (mode: Mode) => {
    if (mode.disabled) return
    // Placeholder for now — routes like /play/pve will be added later.
    navigate(`/play/${mode.key}`)
  }

  return (
    <section className="flex flex-col gap-8 py-12">
      <header className="space-y-2 text-center">
        <h1 className="text-3xl font-semibold tracking-tight sm:text-4xl">
          Choose a game mode
        </h1>
        <p className="text-slate-600 dark:text-slate-300">
          Pick how you want to play.
        </p>
      </header>

      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
        {modes.map((mode) => (
          <button
            key={mode.key}
            type="button"
            onClick={() => pick(mode)}
            disabled={mode.disabled}
            className="group relative flex flex-col items-start gap-2 rounded-xl border border-slate-200 bg-white p-6 text-left shadow-sm transition hover:-translate-y-0.5 hover:border-indigo-400 hover:shadow-md focus:outline-none focus:ring-2 focus:ring-indigo-500 disabled:cursor-not-allowed disabled:opacity-60 disabled:hover:translate-y-0 disabled:hover:border-slate-200 disabled:hover:shadow-sm dark:border-slate-800 dark:bg-slate-900 dark:hover:border-indigo-500 dark:disabled:hover:border-slate-800"
          >
            {mode.badge && (
              <span className="absolute right-3 top-3 rounded-full bg-slate-100 px-2 py-0.5 text-[11px] font-medium text-slate-600 dark:bg-slate-800 dark:text-slate-300">
                {mode.badge}
              </span>
            )}
            <span className="text-xl font-semibold tracking-tight">
              {mode.title}
            </span>
            <span className="text-sm text-slate-600 dark:text-slate-300">
              {mode.description}
            </span>
          </button>
        ))}
      </div>
    </section>
  )
}
