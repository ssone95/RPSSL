import { useEffect, useRef, useState } from 'react'
import { useCurrentUser } from '../hooks/useCurrentUser'
import { LogoutButton } from './LogoutButton'

export function PlayerBadge() {
  const { user, accessToken } = useCurrentUser()
  const [open, setOpen] = useState(false)
  const containerRef = useRef<HTMLDivElement | null>(null)

  // Close the popup when clicking outside or pressing Escape.
  useEffect(() => {
    if (!open) return

    const onPointerDown = (event: PointerEvent) => {
      if (!containerRef.current) return
      if (containerRef.current.contains(event.target as Node)) return
      setOpen(false)
    }
    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') setOpen(false)
    }
    document.addEventListener('pointerdown', onPointerDown)
    document.addEventListener('keydown', onKeyDown)
    return () => {
      document.removeEventListener('pointerdown', onPointerDown)
      document.removeEventListener('keydown', onKeyDown)
    }
  }, [open])

  if (!user) return null

  const initials = user.username.slice(0, 2).toUpperCase()

  return (
    <div ref={containerRef} className="fixed bottom-6 right-6 z-40">
      {open && (
        <div
          role="dialog"
          aria-label="Player details"
          className="absolute bottom-16 right-0 w-80 origin-bottom-right rounded-xl border border-slate-200 bg-white p-4 shadow-xl dark:border-slate-800 dark:bg-slate-900"
        >
          <div className="flex items-center gap-3 pb-3">
            <div className="flex h-10 w-10 items-center justify-center rounded-full bg-indigo-600 text-sm font-semibold text-white">
              {initials}
            </div>
            <div className="min-w-0">
              <p className="truncate text-sm font-semibold">
                {user.fullName ?? user.username}
              </p>
              {user.email && (
                <p className="truncate text-xs text-slate-500 dark:text-slate-400">
                  {user.email}
                </p>
              )}
            </div>
          </div>

          <dl className="space-y-2 border-t border-slate-200 pt-3 text-sm dark:border-slate-800">
            <div>
              <dt className="text-xs uppercase tracking-wide text-slate-500 dark:text-slate-400">
                Username
              </dt>
              <dd>{user.username}</dd>
            </div>
            <div>
              <dt className="text-xs uppercase tracking-wide text-slate-500 dark:text-slate-400">
                Roles
              </dt>
              <dd>
                {user.roles.length ? (
                  <div className="mt-1 flex flex-wrap gap-1">
                    {user.roles.map((role) => (
                      <span
                        key={role}
                        className="rounded-full bg-indigo-100 px-2 py-0.5 text-xs font-medium text-indigo-700 dark:bg-indigo-500/20 dark:text-indigo-200"
                      >
                        {role}
                      </span>
                    ))}
                  </div>
                ) : (
                  '—'
                )}
              </dd>
            </div>
            <div>
              <dt className="text-xs uppercase tracking-wide text-slate-500 dark:text-slate-400">
                Access token
              </dt>
              <dd>
                <code className="block break-all rounded bg-slate-100 px-2 py-1 text-[11px] dark:bg-slate-800">
                  {accessToken ? `${accessToken.slice(0, 48)}…` : '—'}
                </code>
              </dd>
            </div>
          </dl>

          <div className="mt-4 flex justify-end">
            <LogoutButton />
          </div>
        </div>
      )}

      <button
        type="button"
        onClick={() => setOpen((v) => !v)}
        aria-expanded={open}
        aria-label="Player"
        className="flex h-14 w-14 items-center justify-center rounded-full bg-indigo-600 text-base font-semibold text-white shadow-lg transition hover:bg-indigo-500 focus:outline-none focus:ring-2 focus:ring-indigo-500 focus:ring-offset-2 focus:ring-offset-white dark:focus:ring-offset-slate-950"
      >
        {initials}
      </button>
    </div>
  )
}
