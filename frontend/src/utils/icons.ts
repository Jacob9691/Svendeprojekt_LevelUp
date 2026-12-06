// Alle ikoner i appen, samlet ét sted. Navnet til venstre er det koden bruger (<GameIcon name="hat" />),
// "file" er SVG-filen i src/assets/icons (uden .svg). Se README.md i den mappe.
//
// Ikonerne kommer kun fra SVG-filerne – der bruges ingen emojis. Mangler en fil, vises en tom plads
// i ikonets størrelse, og konsollen skriver under udvikling, hvilke filer der mangler.

export interface IconDefinition {
  /** Filnavnet i src/assets/icons uden ".svg", fx "pointy-hat". */
  file: string
  /**
   * true: behold farverne fra filen (hvis ikonet er farvelagt på game-icons.net).
   * false (standard): ikonet får tekstfarven, så det følger Bootstrap-klasser som text-success.
   */
  colors?: boolean
}

export const iconRegistry = {
  // Shoppens kategorier
  hat: { file: 'pointy-hat', colors: true },
  outfit: { file: 'armor-vest', colors: true },
  accessory: { file: 'sword', colors: true },
  unknownItem: { file: 'present', colors: true },

  // Karakteren
  character: { file: 'character', colors: true },

  // Achievements
  level: { file: 'star', colors: true },
  tasksCompleted: { file: 'check-mark', colors: true },
  itemsBought: { file: 'shopping-bag', colors: true },
  challengesCompleted: { file: 'stairs-goal', colors: true },
  trophy: { file: 'achievement', colors: true },

  // Onboarding: de områder brugeren kan vælge at fokusere på
  areaExercise: { file: 'running-shoe', colors: true },
  areaLearning: { file: 'book-cover', colors: true },
  areaRoutine: { file: 'sunrise', colors: true },
  areaHome: { file: 'house', colors: true },
  areaWork: { file: 'laptop', colors: true },
  areaMind: { file: 'meditation', colors: true },
  areaHobby: { file: 'paint-brush', colors: true },
  areaSocial: { file: 'conversation', colors: true },
} satisfies Record<string, IconDefinition>

export type IconName = keyof typeof iconRegistry
