import { useCallback, useContext } from 'react'
import { UIContext } from '../contexts/UIContext'

function useUI() {
  const ctx = useContext(UIContext)
  if (!ctx) throw new Error('useUI must be used inside <UIProvider>')
  return ctx
}

export function useNavbarState() {
  return useUI()
}

export function useNavbarControl() {
  const { setNavbarDisabled } = useUI()
  return useCallback(
    (disabled: boolean) => setNavbarDisabled(disabled),
    [setNavbarDisabled],
  )
}
