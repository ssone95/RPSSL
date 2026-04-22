import { useRef } from 'react'

type Tab = {
  key: string
  label: string
}

type TabBarProps = {
  tabs: Tab[]
  activeKey: string
  onChange: (key: string) => void
}

export function TabBar({ tabs, activeKey, onChange }: TabBarProps) {
  const tabRefs = useRef<(HTMLButtonElement | null)[]>([])

  const handleKeyDown = (e: React.KeyboardEvent, index: number) => {
    if (e.key === 'ArrowRight') {
      const next = (index + 1) % tabs.length
      tabRefs.current[next]?.focus()
      onChange(tabs[next].key)
    } else if (e.key === 'ArrowLeft') {
      const prev = (index - 1 + tabs.length) % tabs.length
      tabRefs.current[prev]?.focus()
      onChange(tabs[prev].key)
    }
  }

  return (
    <div role="tablist" className="flex gap-1 border-b border-slate-200 dark:border-slate-800">
      {tabs.map((tab, index) => {
        const isActive = tab.key === activeKey
        return (
          <button
            key={tab.key}
            ref={(el) => { tabRefs.current[index] = el }}
            role="tab"
            aria-selected={isActive}
            type="button"
            onClick={() => onChange(tab.key)}
            onKeyDown={(e) => handleKeyDown(e, index)}
            className={
              isActive
                ? 'border-b-2 border-indigo-600 px-4 py-2 text-sm font-medium text-indigo-600 dark:border-indigo-400 dark:text-indigo-400'
                : 'px-4 py-2 text-sm font-medium text-slate-600 hover:text-slate-900 dark:text-slate-400 dark:hover:text-slate-100'
            }
          >
            {tab.label}
          </button>
        )
      })}
    </div>
  )
}
