import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { AuthProvider } from 'react-oidc-context'
import { createBrowserRouter, RouterProvider } from 'react-router-dom'
import './index.css'
import './i18n/index'
import App from './App.tsx'
import { oidcConfig } from './auth/oidcConfig.ts'
import { MeProvider } from './contexts/MeContext.tsx'
import { ThemeProvider } from './contexts/ThemeProvider.tsx'
import { UIProvider } from './contexts/UIProvider.tsx'

const router = createBrowserRouter([
  {
    path: '*',
    element: (
      <MeProvider>
        <App />
      </MeProvider>
    ),
  },
])

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <ThemeProvider>
      <UIProvider>
        <AuthProvider {...oidcConfig}>
          <RouterProvider router={router} />
        </AuthProvider>
      </UIProvider>
    </ThemeProvider>
  </StrictMode>,
)
