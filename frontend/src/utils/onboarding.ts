// Data og hjælpefunktioner til onboarding: de områder man kan vælge, forslag til opgaver,
// og hvordan forslagene tilpasses de dage og tidspunkter, brugeren har tid.

import type { DayOfWeek } from '../api/types'
import type { IconName } from './icons'

export const weekDays: { value: DayOfWeek; short: string }[] = [
  { value: 'Monday', short: 'Man' },
  { value: 'Tuesday', short: 'Tir' },
  { value: 'Wednesday', short: 'Ons' },
  { value: 'Thursday', short: 'Tor' },
  { value: 'Friday', short: 'Fre' },
  { value: 'Saturday', short: 'Lør' },
  { value: 'Sunday', short: 'Søn' },
]

const ALL: DayOfWeek[] = weekDays.map((d) => d.value)
const WEEKDAYS: DayOfWeek[] = ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday']

export type SlotId = 'morning' | 'afternoon' | 'evening'

/** Tidsrum på dagen. Gemmes som weekly_availability, og forslagenes tidspunkter flyttes ind i dem. */
export const timeSlots: { id: SlotId; label: string; start: string; end: string; defaultTime: string }[] = [
  { id: 'morning', label: 'Morgen', start: '06:00', end: '09:00', defaultTime: '07:00' },
  { id: 'afternoon', label: 'Eftermiddag', start: '15:00', end: '18:00', defaultTime: '16:00' },
  { id: 'evening', label: 'Aften', start: '18:00', end: '22:00', defaultTime: '19:00' },
]

interface Suggestion {
  title: string
  days: DayOfWeek[]
  slot: SlotId
  /** Tidspunkt hvis brugeren har tid i slot'et, ellers bruges et andet tidsrum. */
  time: string
  duration: number
}

export interface Area {
  id: string
  label: string
  description: string
  icon: IconName
  suggestions: Suggestion[]
}

export const areas: Area[] = [
  {
    id: 'exercise',
    label: 'Motion',
    description: 'Kom ud og bevæg dig',
    icon: 'areaExercise',
    suggestions: [
      { title: 'Gå en tur', days: ALL, slot: 'afternoon', time: '16:30', duration: 30 },
      { title: 'Træning', days: ['Monday', 'Wednesday', 'Friday'], slot: 'afternoon', time: '17:00', duration: 60 },
      { title: 'Udstrækning', days: ['Tuesday', 'Thursday'], slot: 'morning', time: '07:00', duration: 15 },
    ],
  },
  {
    id: 'learning',
    label: 'Læsning og læring',
    description: 'Bliv klogere hver dag',
    icon: 'areaLearning',
    suggestions: [
      { title: 'Læs 20 minutter', days: ALL, slot: 'evening', time: '21:00', duration: 20 },
      { title: 'Lær noget nyt', days: ['Tuesday', 'Thursday'], slot: 'evening', time: '19:30', duration: 30 },
    ],
  },
  {
    id: 'routine',
    label: 'Rutiner og søvn',
    description: 'Gode vaner morgen og aften',
    icon: 'areaRoutine',
    suggestions: [
      { title: 'Morgenrutine', days: WEEKDAYS, slot: 'morning', time: '07:00', duration: 20 },
      { title: 'Gå i seng til tiden', days: ALL, slot: 'evening', time: '22:00', duration: 15 },
    ],
  },
  {
    id: 'home',
    label: 'Hjem',
    description: 'Styr på huset',
    icon: 'areaHome',
    suggestions: [
      { title: 'Ryd op', days: ['Monday', 'Thursday'], slot: 'evening', time: '19:00', duration: 20 },
      { title: 'Gør rent', days: ['Saturday'], slot: 'morning', time: '10:00', duration: 60 },
      { title: 'Indkøb', days: ['Wednesday'], slot: 'afternoon', time: '16:00', duration: 45 },
    ],
  },
  {
    id: 'work',
    label: 'Studie og arbejde',
    description: 'Fokus og overblik',
    icon: 'areaWork',
    suggestions: [
      { title: 'Fokustid', days: WEEKDAYS, slot: 'afternoon', time: '15:00', duration: 60 },
      { title: 'Planlæg ugen', days: ['Sunday'], slot: 'evening', time: '19:00', duration: 15 },
    ],
  },
  {
    id: 'mind',
    label: 'Ro i hovedet',
    description: 'Pauser og eftertanke',
    icon: 'areaMind',
    suggestions: [
      { title: 'Meditation', days: ALL, slot: 'morning', time: '07:30', duration: 10 },
      { title: 'Skriv dagbog', days: ALL, slot: 'evening', time: '21:30', duration: 10 },
    ],
  },
  {
    id: 'hobby',
    label: 'Hobby',
    description: 'Tid til det, du kan lide',
    icon: 'areaHobby',
    suggestions: [{ title: 'Tid til min hobby', days: ['Wednesday', 'Saturday'], slot: 'evening', time: '19:00', duration: 60 }],
  },
  {
    id: 'social',
    label: 'Familie og venner',
    description: 'Hold kontakten',
    icon: 'areaSocial',
    suggestions: [{ title: 'Ring til en ven', days: ['Sunday'], slot: 'afternoon', time: '16:00', duration: 20 }],
  },
]

/** En opgave i onboardingens plan. key er "<område>:<forslag>" eller "custom:<n>" for egne opgaver. */
export interface PlannedTask {
  key: string
  areaId: string | null
  title: string
  days: DayOfWeek[]
  time: string
  duration: number
  selected: boolean
}

/**
 * Laver forslagene for de valgte områder, tilpasset brugerens tid: kun dage brugeren har tid,
 * og et tidspunkt i et af de valgte tidsrum. Allerede tilpassede forslag og egne opgaver beholdes,
 * så man kan gå frem og tilbage uden at miste sine ændringer.
 */
export function buildPlan(
  areaIds: string[],
  availableDays: DayOfWeek[],
  slots: SlotId[],
  existing: PlannedTask[],
): PlannedTask[] {
  const previous = new Map(existing.map((task) => [task.key, task]))
  const plan: PlannedTask[] = []

  for (const area of areas.filter((a) => areaIds.includes(a.id))) {
    area.suggestions.forEach((suggestion, index) => {
      const key = `${area.id}:${index}`
      const kept = previous.get(key)
      if (kept) {
        plan.push(kept)
        return
      }

      const days = suggestion.days.filter((d) => availableDays.includes(d))
      const fallbackSlot = timeSlots.find((s) => slots.includes(s.id))

      plan.push({
        key,
        areaId: area.id,
        title: suggestion.title,
        days: days.length > 0 ? days : availableDays.length > 0 ? availableDays : suggestion.days,
        time: slots.includes(suggestion.slot) || !fallbackSlot ? suggestion.time : fallbackSlot.defaultTime,
        duration: suggestion.duration,
        // Det første forslag i hvert område er valgt på forhånd
        selected: index === 0,
      })
    })
  }

  return [...plan, ...existing.filter((task) => task.areaId === null)]
}

/** Sorterer dagene mandag → søndag. */
export function sortDays(days: DayOfWeek[]): DayOfWeek[] {
  return ALL.filter((d) => days.includes(d))
}
