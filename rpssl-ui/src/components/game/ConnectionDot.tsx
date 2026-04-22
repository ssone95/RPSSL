type Props = {
  connected: boolean
  label?: string
}

export default function ConnectionDot({ connected, label }: Props) {
  return (
    <span className="inline-flex items-center gap-1">
      <span
        className={`inline-block h-2 w-2 rounded-full ${connected ? 'bg-green-500' : 'bg-slate-400'}`}
      />
      {label && <span className="sr-only">{label}</span>}
    </span>
  )
}
