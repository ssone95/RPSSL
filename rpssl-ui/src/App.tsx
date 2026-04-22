import { ActiveGameBanner } from './components/ActiveGameBanner'
import { ErrorBoundary } from './components/ErrorBoundary'
import { Navbar } from './components/Navbar'
import { PlayerBadge } from './components/PlayerBadge'
import { ToastContainer } from './components/ToastContainer'
import { ToastProvider } from './contexts/ToastContext'
import { useCurrentUser } from './hooks/useCurrentUser'
import { useNavbarState } from './hooks/useUI'
import { AppRoutes } from './routing/Routes'

function App() {
  const { isAuthenticated } = useCurrentUser()
  const { navbarDisabled } = useNavbarState()

  return (
    <ToastProvider>
      <div className="flex min-h-screen flex-col">
        {isAuthenticated && <Navbar disabled={navbarDisabled} />}
        {isAuthenticated && <ActiveGameBanner />}

        <main className="mx-auto w-full max-w-5xl flex-1 px-6">
          <ErrorBoundary>
            <AppRoutes />
          </ErrorBoundary>
        </main>

        {isAuthenticated && <PlayerBadge />}
        <ToastContainer />
      </div>
    </ToastProvider>
  )
}

export default App
