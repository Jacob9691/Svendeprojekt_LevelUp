import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { logout, refreshSession } from '../api/auth'
import { setRefreshHandler } from '../api/client'
import { getProfile } from '../api/profile'
import type { AuthResponse, AuthUser, Profile } from '../api/types'
import { AuthContext, type AuthContextValue } from './AuthContext'
import { setAccessToken } from './tokenStorage'

interface Session {
  user: AuthUser
  expiresAt: string
}

/** Access tokenet fornyes så længe før det udløber. */
const REFRESH_MARGIN_MS = 60_000

/**
 * Holder styr på om brugeren er logget ind. Access tokenet ligger kun i hukommelsen. Refresh tokenet ligger
 * i en HttpOnly-cookie, som bruges til at hente et nyt access token ved genindlæsning, og når det udløber.
 */
export function AuthProvider({ children }: { children: ReactNode }) {
  const [session, setSession] = useState<Session | null>(null)
  const [isLoading, setIsLoading] = useState(true)
  const [profile, setProfile] = useState<Profile | null>(null)

  const signIn = useCallback((response: AuthResponse) => {
    setAccessToken(response.accessToken)
    setSession({ user: response.user, expiresAt: response.expiresAt })
  }, [])

  const clearSession = useCallback(() => {
    setAccessToken(null)
    setSession(null)
    setProfile(null)
  }, [])

  const signOut = useCallback(() => {
    logout().catch(() => {
      // Cookien udløber alligevel af sig selv. Brugeren logges ud i browseren uanset hvad.
    })
    clearSession()
  }, [clearSession])

  /** Henter et nyt access token. Returnerer false og logger ud, hvis sessionen er udløbet. */
  const refresh = useCallback(async () => {
    try {
      signIn(await refreshSession())
      return true
    } catch {
      clearSession()
      return false
    }
  }, [signIn, clearSession])

  const refreshProfile = useCallback(async () => {
    setProfile(await getProfile())
  }, [])

  // Ved indlæsning: er brugeren stadig logget ind (har en gyldig refresh-cookie)?
  useEffect(() => {
    let active = true

    refreshSession()
      .then((response) => active && signIn(response))
      .catch(() => {
        // Ingen gyldig cookie - brugeren skal logge ind
      })
      .finally(() => active && setIsLoading(false))

    // Ryd op efter den gamle løsning, hvor sessionen lå i localStorage
    localStorage.removeItem('levelup.session')

    return () => {
      active = false
    }
  }, [signIn])

  // Interceptoren i api/client bruger denne til at forny tokenet, hvis et kald får 401
  useEffect(() => {
    setRefreshHandler(refresh)
    return () => setRefreshHandler(null)
  }, [refresh])

  // Forny access tokenet lidt før det udløber, så kald ikke fejler undervejs
  useEffect(() => {
    if (!session) return

    // Højst halvvejs, så et meget kortlivet token ikke fornyes i en løkke
    const msLeft = new Date(session.expiresAt).getTime() - Date.now()
    const delay = Math.max(msLeft - REFRESH_MARGIN_MS, msLeft / 2, 0)
    const timer = window.setTimeout(() => void refresh(), delay)
    return () => window.clearTimeout(timer)
  }, [session, refresh])

  // Hent profilen (level, XP, points) når brugeren er logget ind
  const userId = session?.user.id
  useEffect(() => {
    if (userId === undefined) return

    getProfile()
      .then(setProfile)
      .catch(() => {
        // 401 håndteres af interceptoren, andre fejl betyder bare at profilen ikke vises endnu
      })
  }, [userId])

  const value = useMemo<AuthContextValue>(
    () => ({
      user: session?.user ?? null,
      isAuthenticated: session !== null,
      isLoading,
      profile,
      signIn,
      signOut,
      refreshProfile,
    }),
    [session, isLoading, profile, signIn, signOut, refreshProfile],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
