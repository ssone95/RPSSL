type EmptyStateProps = {
  message: string
  action?: { label: string; onClick: () => void }
}

export function EmptyState({ message, action }: EmptyStateProps) {
  return (
    <div className="flex w-full flex-col items-center justify-center gap-4 py-12 text-center">
      <p className="text-slate-500 dark:text-slate-400">{message}</p>
      {action && (
        <button
          type="button"
          onClick={action.onClick}
          className="rounded-md bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-500 focus:outline-none focus:ring-2 focus:ring-indigo-500"
        >
          {action.label}
        </button>
      )}
    </div>
  )
}
