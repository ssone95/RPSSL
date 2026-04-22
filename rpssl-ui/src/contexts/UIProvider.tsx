import { useMemo, useState, type ReactNode } from 'react'
import { UIContext } from './UIContext'

export function UIProvider({ children }: { children: ReactNode }) {
  const [navbarDisabled, setNavbarDisabled] = useState(false)

  const value = useMemo(
    () => ({ navbarDisabled, setNavbarDisabled }),
    [navbarDisabled],
  )

  return <UIContext.Provider value={value}>{children}</UIContext.Provider>
}