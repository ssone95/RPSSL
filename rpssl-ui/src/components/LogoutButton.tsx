import { useCurrentUser } from '../hooks/useCurrentUser'

type LogoutButtonProps = {
  children?: React.ReactNode
}

export function LogoutButton({ children = 'Log out' }: LogoutButtonProps) {
  const { logout } = useCurrentUser()
  return (
    <button
      type="button"
      onClick={() => void logout()}
      className="rounded-md border border-slate-300 bg-white px-4 py-2 text-sm font-medium text-slate-700 shadow-sm transition hover:bg-slate-100 focus:outline-none focus:ring-2 focus:ring-indigo-500 focus:ring-offset-2 focus:ring-offset-white dark:border-slate-700 dark:bg-slate-900 dark:text-slate-100 dark:hover:bg-slate-800 dark:focus:ring-offset-slate-950"
    >
      {children}
    </button>
  )
}
