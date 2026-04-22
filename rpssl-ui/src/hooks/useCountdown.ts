import { useEffect, useRef, useState } from 'react'

export function useCountdown(deadlineUtc: string | undefined): {
  secondsLeft: number
  expired: boolean
} {
  const [secondsLeft, setSecondsLeft] = useState(0)
  const rafRef = useRef<number>(0)

  useEffect(() => {
    if (!deadlineUtc) return

    function update() {
      const msLeft = new Date(deadlineUtc!).getTime() - Date.now()
      const sLeft = Math.max(0, Math.ceil(msLeft / 1000))
      setSecondsLeft(sLeft)
      if (msLeft > 0) {
        rafRef.current = requestAnimationFrame(update)
      }
    }

    rafRef.current = requestAnimationFrame(update)
    return () => {
      cancelAnimationFrame(rafRef.current)
    }
  }, [deadlineUtc])

  return {
    secondsLeft,
    expired: !deadlineUtc || secondsLeft <= 0,
  }
}
