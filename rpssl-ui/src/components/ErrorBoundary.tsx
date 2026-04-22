import { Component, type ReactNode } from 'react'
import { ForbiddenError } from '../api/v2/http'

const ACCOUNT_UNAVAILABLE_CODES = new Set([
  'user_banned',
  'user_inactive',
  'player_inactive',
  'player_suspended',
])

type Props = { children: ReactNode }
type State = { error: ForbiddenError | null }

export class ErrorBoundary extends Component<Props, State> {
  constructor(props: Props) {
    super(props)
    this.state = { error: null }
  }

  static getDerivedStateFromError(error: unknown): State {
    if (error instanceof ForbiddenError && ACCOUNT_UNAVAILABLE_CODES.has(error.code)) {
      return { error }
    }
    return { error: null }
  }

  componentDidCatch() {}

  render() {
    const { error } = this.state
    if (error) {
      return (
        <div className="flex min-h-screen flex-col items-center justify-center gap-6 px-6 text-center">
          <h1 className="text-2xl font-semibold">Account unavailable</h1>
          <p className="max-w-sm text-slate-600 dark:text-slate-300">{error.message}</p>
          <button
            type="button"
            onClick={() => {
              this.setState({ error: null })
              window.location.href = '/login'
            }}
            className="rounded-md border border-slate-300 bg-white px-4 py-2 text-sm font-medium text-slate-700 shadow-sm transition hover:bg-slate-100 dark:border-slate-700 dark:bg-slate-900 dark:text-slate-100 dark:hover:bg-slate-800"
          >
            Log out
          </button>
        </div>
      )
    }
    return this.props.children
  }
}
