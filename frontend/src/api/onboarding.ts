import { api } from './client'
import type { OnboardingRequest, OnboardingResponse } from './types'

/** Gemmer valgene og lægger opgaverne i kalenderen. Markerer onboarding som gennemført. */
export async function completeOnboarding(request: OnboardingRequest): Promise<OnboardingResponse> {
  const { data } = await api.post<OnboardingResponse>('/onboarding', request)
  return data
}

/** Springer onboarding over - brugeren sendes ikke dertil igen. */
export async function skipOnboarding(): Promise<void> {
  await api.post('/onboarding/skip')
}
