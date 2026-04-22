import { createContext } from 'react'

export type UIContextValue = {
  navbarDisabled: boolean
  setNavbarDisabled: (disabled: boolean) => void
}

export const UIContext = createContext<UIContextValue | null>(null)