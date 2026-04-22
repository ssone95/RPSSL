import { useRef, useState, useEffect } from 'react'
import { useTranslation } from 'react-i18next'
import { NavLink } from 'react-router-dom'
import { useAuth } from 'react-oidc-context'
import { useMeContext } from '../contexts/MeContext'
import { ThemeToggle } from './ThemeToggle'
import { LogoutButton } from './LogoutButton'

type NavbarProps = {
  disabled?: boolean
}

function navLinkClass(isActive: boolean, disabled: boolean): string {
  return [
    'rounded-md px-3 py-1.5 text-sm font-medium transition',
    disabled
      ? 'pointer-events-none cursor-not-allowed text-slate-400 dark:text-slate-600'
      : isActive
        ? 'bg-indigo-100 text-indigo-700 dark:bg-indigo-500/20 dark:text-indigo-200'
        : 'text-slate-600 hover:bg-slate-100 hover:text-slate-900 dark:text-slate-300 dark:hover:bg-slate-800 dark:hover:text-slate-100',
  ].join(' ')
}

export function Navbar({ disabled = false }: NavbarProps) {
  const { t } = useTranslation()
  const auth = useAuth()
  const { hasRole } = useMeContext()
  const [playOpen, setPlayOpen] = useState(false)
  const dropdownRef = useRef<HTMLDivElement>(null)

  const isAdmin = hasRole('rpsls-admin')

  useEffect(() => {
    if (!playOpen) return
    function handleKey(e: KeyboardEvent) {
      if (e.key === 'Escape') setPlayOpen(false)
    }
    function handleClick(e: MouseEvent) {
      if (dropdownRef.current && !dropdownRef.current.contains(e.target as Node)) {
        setPlayOpen(false)
      }
    }
    document.addEventListener('keydown', handleKey)
    document.addEventListener('mousedown', handleClick)
    return () => {
      document.removeEventListener('keydown', handleKey)
      document.removeEventListener('mousedown', handleClick)
    }
  }, [playOpen])

  return (
    <nav
      aria-disabled={disabled || undefined}
      className="sticky top-0 z-30 border-b border-slate-200 bg-white/80 backdrop-blur dark:border-slate-800 dark:bg-slate-950/80"
    >
      <div className="mx-auto flex max-w-5xl items-center justify-between gap-6 px-6 py-3">
        <div className="flex items-center gap-2">
          <NavLink
            to="/"
            className="text-lg font-semibold tracking-tight text-slate-900 dark:text-white"
          >
            {t('nav.brand')}
          </NavLink>

          <div className="relative" ref={dropdownRef}>
            <button
              type="button"
              disabled={disabled}
              aria-haspopup="true"
              aria-expanded={playOpen}
              onClick={() => setPlayOpen((o) => !o)}
              className={[
                'flex items-center gap-1 rounded-md px-3 py-1.5 text-sm font-medium transition',
                disabled
                  ? 'cursor-not-allowed text-slate-400 dark:text-slate-600'
                  : 'text-slate-600 hover:bg-slate-100 hover:text-slate-900 dark:text-slate-300 dark:hover:bg-slate-800 dark:hover:text-slate-100',
              ].join(' ')}
            >
              {t('nav.play')}
              <svg className="h-3 w-3" viewBox="0 0 12 12" fill="currentColor" aria-hidden="true">
                <path d="M6 8L1 3h10z" />
              </svg>
            </button>
            {playOpen && (
              <div className="absolute left-0 top-full z-10 mt-1 w-52 rounded-md border border-slate-200 bg-white py-1 shadow-lg dark:border-slate-700 dark:bg-slate-900">
                <NavLink
                  to="/play/pve"
                  onClick={() => setPlayOpen(false)}
                  className="block px-4 py-2 text-sm text-slate-700 hover:bg-slate-100 dark:text-slate-300 dark:hover:bg-slate-800"
                >
                  {t('nav.playPve')}
                </NavLink>
                <NavLink
                  to="/play/pvp/new"
                  onClick={() => setPlayOpen(false)}
                  className="block px-4 py-2 text-sm text-slate-700 hover:bg-slate-100 dark:text-slate-300 dark:hover:bg-slate-800"
                >
                  {t('nav.playPvp')}
                </NavLink>
                <NavLink
                  to="/play/multiplayer/new"
                  onClick={() => setPlayOpen(false)}
                  className="block px-4 py-2 text-sm text-slate-700 hover:bg-slate-100 dark:text-slate-300 dark:hover:bg-slate-800"
                >
                  {t('nav.playMultiplayer')}
                </NavLink>
              </div>
            )}
          </div>

          <NavLink
            to="/leaderboards"
            aria-disabled={disabled || undefined}
            tabIndex={disabled ? -1 : undefined}
            onClick={(e) => { if (disabled) e.preventDefault() }}
            className={({ isActive }) => navLinkClass(isActive, disabled)}
          >
            {t('nav.leaderboards')}
          </NavLink>
        </div>

        <div className="flex items-center gap-2">
          <ThemeToggle />
          {auth.isAuthenticated && (
            <>
              <NavLink
                to="/profile"
                aria-disabled={disabled || undefined}
                tabIndex={disabled ? -1 : undefined}
                onClick={(e) => { if (disabled) e.preventDefault() }}
                className={({ isActive }) => navLinkClass(isActive, disabled)}
              >
                {t('nav.profile')}
              </NavLink>
              {isAdmin && (
                <NavLink
                  to="/admin"
                  aria-disabled={disabled || undefined}
                  tabIndex={disabled ? -1 : undefined}
                  onClick={(e) => { if (disabled) e.preventDefault() }}
                  className={({ isActive }) => navLinkClass(isActive, disabled)}
                >
                  {t('nav.admin')}
                </NavLink>
              )}
              <LogoutButton>{t('nav.logout')}</LogoutButton>
            </>
          )}
        </div>
      </div>
    </nav>
  )
}
