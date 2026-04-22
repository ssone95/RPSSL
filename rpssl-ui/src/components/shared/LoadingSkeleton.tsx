type LoadingSkeletonProps = {
  rows?: number
  className?: string
}

export function LoadingSkeleton({ rows = 3, className }: LoadingSkeletonProps) {
  return (
    <div className={className}>
      {Array.from({ length: rows }).map((_, i) => (
        <div
          key={i}
          className="mb-3 h-10 animate-pulse rounded-md bg-slate-200 dark:bg-slate-700"
        />
      ))}
    </div>
  )
}
