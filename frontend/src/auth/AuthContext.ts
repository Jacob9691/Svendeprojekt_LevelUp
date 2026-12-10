import { createContext } from 'react'
import type { AuthResponse, AuthUser, Profile } from '../api/types'

export interface AuthContextValue {
  /** Den loggede ind bruger, eller null. */
  user: AuthUser | null
  isAuthenticated: boolean
  /** True indtil det er tjekket, om brugeren stadig er logget ind (refresh-cookien). */
  isLoading: boolean
  /** Level, XP og points. Hentes fra API'et efter login. */
  profile: Profile | null
  /** Gemmer access tokenet efter login trin 2. */
  signIn: (response: AuthResponse) => void
  signOut: () => void
  /** Henter profilen igen, fx. efter en opgave er gennemført. */
  refreshProfile: () => Promise<void>
}

export const AuthContext = createContext<AuthContextValue | null>(null)
