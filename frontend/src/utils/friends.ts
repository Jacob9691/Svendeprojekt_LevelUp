// Hjælpere til at vise venners ugeplaner oven i ens egen

/** Farver til venners opgaver. Ingen af dem er blå eller grøn, som bruges til egne opgaver. */
const friendColors = ['#d63384', '#fd7e14', '#6f42c1', '#20c997', '#dc3545', '#6c757d', '#ffc107', '#0dcaf0']

/** Farven til en ven ud fra vennens plads i listen, så to venner ikke får samme farve (før den niende). */
export function friendColor(index: number): string {
  return friendColors[index % friendColors.length]
}

/** Lys tekst på mørke farver, mørk tekst på gul og lyseblå. */
export function friendTextColor(index: number): string {
  const color = friendColor(index)
  return color === '#ffc107' || color === '#0dcaf0' ? '#212529' : '#ffffff'
}

// Hvilke venner der er valgt i ugeplanen, gemmes pr. bruger i browseren
const storageKey = (userId: number) => `levelup.friendOverlay.${userId}`

export function getSelectedFriends(userId: number): number[] {
  try {
    const value: unknown = JSON.parse(localStorage.getItem(storageKey(userId)) ?? '[]')
    return Array.isArray(value) ? value.filter((id): id is number => typeof id === 'number') : []
  } catch {
    return []
  }
}

export function setSelectedFriends(userId: number, friendIds: number[]): void {
  try {
    localStorage.setItem(storageKey(userId), JSON.stringify(friendIds))
  } catch {
    // Privat browsing o.l. – valget huskes bare ikke
  }
}
