import { Navigate, Route, Routes } from 'react-router-dom'
import { RequireAuth } from '../components/RequireAuth'
import { RequireAdminRoute } from '../components/RequireAdmin'
import { RootRedirect } from '../components/RootRedirect'
import { LeaderboardsPage } from '../pages/LeaderboardsPage'
import { LoginPage } from '../pages/LoginPage'
import PvePage from '../pages/PvePage'
import CreatePvpPage from '../pages/CreatePvpPage'
import CreateMultiplayerPage from '../pages/CreateMultiplayerPage'
import JoinPage from '../pages/JoinPage'
import GameRoomPage from '../pages/GameRoomPage'
import ProfilePage from '../pages/ProfilePage'
import AdminPage from '../pages/AdminPage'

export function AppRoutes() {
  return (
    <Routes>
      <Route path="/" element={<RootRedirect />} />
      <Route path="/login" element={<LoginPage />} />
      <Route
        path="/leaderboards"
        element={
          <RequireAuth>
            <LeaderboardsPage />
          </RequireAuth>
        }
      />
      <Route
        path="/play/pve"
        element={
          <RequireAuth>
            <PvePage />
          </RequireAuth>
        }
      />
      <Route
        path="/play/pvp/new"
        element={
          <RequireAuth>
            <CreatePvpPage />
          </RequireAuth>
        }
      />
      <Route
        path="/play/multiplayer/new"
        element={
          <RequireAuth>
            <CreateMultiplayerPage />
          </RequireAuth>
        }
      />
      <Route
        path="/play/join/:joinToken"
        element={
          <RequireAuth>
            <JoinPage />
          </RequireAuth>
        }
      />
      <Route
        path="/play/room/:gameGuid"
        element={
          <RequireAuth>
            <GameRoomPage />
          </RequireAuth>
        }
      />
      <Route
        path="/profile"
        element={
          <RequireAuth>
            <ProfilePage />
          </RequireAuth>
        }
      />
      <Route
        path="/admin"
        element={
          <RequireAdminRoute>
            <AdminPage />
          </RequireAdminRoute>
        }
      />
      <Route path="*" element={<Navigate to="/leaderboards" replace />} />
    </Routes>
  )
}
