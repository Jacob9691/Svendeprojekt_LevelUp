import axios, { type InternalAxiosRequestConfig } from 'axios'
import { getAccessToken } from '../auth/tokenStorage'

export const api = axios.create({
  baseURL: `${import.meta.env.VITE_API_URL}/api`,
  headers: { 'Content-Type': 'application/json' },
  // Sender refresh-cookien med til /api/auth. Cookien er HttpOnly, så JavaScript kan ikke læse den.
  withCredentials: true,
})

// Sender access token med på alle requests, når brugeren er logget ind
api.interceptors.request.use((config) => {
  const token = getAccessToken()
  if (token) {
    config.headers.Authorization = `Bearer ${token}`
  }
  return config
})

let refreshHandler: (() => Promise<boolean>) | null = null

/**
 * AuthProvider registrerer her, hvordan et nyt access token hentes. Handleren returnerer false,
 * hvis brugeren ikke længere er logget ind.
 */
export function setRefreshHandler(handler: (() => Promise<boolean>) | null): void {
  refreshHandler = handler
}

type RetryableConfig = InternalAxiosRequestConfig & { _retried?: boolean }

// Et 401-svar på en request med token betyder, at access tokenet er udløbet. Hent et nyt med refresh-cookien
// og prøv kaldet igen én gang. 401 fra /auth (fx forkert adgangskode) håndteres af siden selv.
api.interceptors.response.use(
  (response) => response,
  async (error) => {
    const config = error.config as RetryableConfig | undefined

    if (
      axios.isAxiosError(error) &&
      error.response?.status === 401 &&
      config?.headers?.Authorization &&
      !config._retried &&
      !config.url?.startsWith('/auth/') &&
      refreshHandler &&
      (await refreshHandler())
    ) {
      config._retried = true
      config.headers.Authorization = `Bearer ${getAccessToken()}`
      return api(config)
    }

    return Promise.reject(error)
  },
)
