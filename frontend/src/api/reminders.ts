import { api } from './client'
import type { MessageResponse, Reminder } from './types'

/** De seneste påmindelser, der er sendt til brugeren. */
export async function getReminders(): Promise<Reminder[]> {
  const { data } = await api.get<Reminder[]>('/reminders')
  return data
}

/** Sender en testpåmindelse med det samme. 409, hvis påmindelser er slået fra. */
export async function sendTestReminder(): Promise<MessageResponse> {
  const { data } = await api.post<MessageResponse>('/reminders/test')
  return data
}
