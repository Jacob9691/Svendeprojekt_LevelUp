import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { useAuth } from '../auth/useAuth'
import Header from '../components/Header'
import { navItems } from '../navigation'

/** Layout for sider, hvor brugeren er logget ind. */
export default function AppLayout() {
  const { pathname } = useLocation()
  const { profile } = useAuth()
  const title = navItems.find((item) => item.to === pathname)?.label

  // Nye brugere sendes til onboarding, indtil de har sat ugeplanen op (eller sprunget det over)
  if (profile && !profile.onboardingCompleted) {
    return <Navigate to="/welcome" replace />
  }

  return (
    <div className="d-flex flex-column min-vh-100">
      <Header />
      <main className="container py-4">
        {title && <h1 className="h3 mb-4">{title}</h1>}
        <Outlet />
      </main>
    </div>
  )
}
