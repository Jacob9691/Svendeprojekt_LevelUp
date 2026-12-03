import { api } from './client'
import type { FriendsOverview, FriendTask } from './types'

// Alle ændringer returnerer den opdaterede oversigt

export async function getFriends(): Promise<FriendsOverview> {
  const { data } = await api.get<FriendsOverview>('/friends')
  return data
}

/** Sender en venneanmodning. Har den anden allerede spurgt dig, bliver I venner med det samme. */
export async function sendFriendRequest(email: string): Promise<FriendsOverview> {
  const { data } = await api.post<FriendsOverview>('/friends/requests', { email })
  return data
}

export async function acceptFriendRequest(id: number): Promise<FriendsOverview> {
  const { data } = await api.post<FriendsOverview>(`/friends/requests/${id}/accept`)
  return data
}

/** Afviser en modtaget anmodning eller trækker en sendt tilbage. */
export async function deleteFriendRequest(id: number): Promise<FriendsOverview> {
  const { data } = await api.delete<FriendsOverview>(`/friends/requests/${id}`)
  return data
}

export async function removeFriend(userId: number): Promise<FriendsOverview> {
  const { data } = await api.delete<FriendsOverview>(`/friends/${userId}`)
  return data
}

/** Opgaver i perioden (from, to) for de valgte venner. Datoerne er lokale tidspunkter, se utils/dates.ts. */
export async function getFriendTasks(from: string, to: string, userIds: number[]): Promise<FriendTask[]> {
  if (userIds.length === 0) return []
  const { data } = await api.get<FriendTask[]>('/friends/tasks', {
    params: { from, to, userIds },
    // ASP.NET Core forventer userIds=1&userIds=2, ikke axios' standard userIds[]=1
    paramsSerializer: { indexes: null },
  })
  return data
}
