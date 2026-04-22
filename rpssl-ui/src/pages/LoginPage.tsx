import { Navigate } from 'react-router-dom'
import { useCurrentUser } from '../hooks/useCurrentUser'

export function LoginPage() {
  const { isLoading, isAuthenticated, error, login, register } =
    useCurrentUser()

  if (isAuthenticated) {
    return <Navigate to="/leaderboards" replace />
  }

  return (
    <section className="flex flex-col items-center gap-8 py-16 text-center">
      <div className="space-y-3">
        <h1 className="text-4xl font-semibold tracking-tight sm:text-5xl">
          Rock · Paper · Scissors · Lizard · Spock
        </h1>
        <p className="text-slate-600 dark:text-slate-300">
          Sign in to start a match.
        </p>
      </div>
      <div className="flex flex-wrap items-center justify-center gap-3">
        <button
          type="button"
          onClick={() => void login()}
          disabled={isLoading}
          className="rounded-md bg-indigo-600 px-5 py-2.5 text-sm font-medium text-white shadow-sm transition hover:bg-indigo-500 focus:outline-none focus:ring-2 focus:ring-indigo-500 focus:ring-offset-2 focus:ring-offset-white disabled:cursor-not-allowed disabled:opacity-60 dark:focus:ring-offset-slate-950"
        >
          {isLoading ? 'Loading…' : 'Login to play'}
        </button>
        <button
          type="button"
          onClick={() => void register()}
          disabled={isLoading}
          className="rounded-md border border-slate-300 bg-white px-5 py-2.5 text-sm font-medium text-slate-700 shadow-sm transition hover:bg-slate-100 focus:outline-none focus:ring-2 focus:ring-indigo-500 focus:ring-offset-2 focus:ring-offset-white disabled:cursor-not-allowed disabled:opacity-60 dark:border-slate-700 dark:bg-slate-900 dark:text-slate-100 dark:hover:bg-slate-800 dark:focus:ring-offset-slate-950"
        >
          Create account
        </button>
      </div>
      {error && (
        <p className="text-sm text-red-600 dark:text-red-400">
          Login failed: {error.message}
        </p>
      )}
    </section>
  )
}
