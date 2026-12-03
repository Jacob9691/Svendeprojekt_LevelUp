import type { DayOfWeek } from '../../api/types'
import { sortDays, weekDays } from '../../utils/onboarding'

interface DayPickerProps {
  value: DayOfWeek[]
  onChange: (days: DayOfWeek[]) => void
  disabled?: boolean
  label: string
}

/** Ugedage som knapper, der kan slås til og fra (Man–Søn). */
export default function DayPicker({ value, onChange, disabled, label }: DayPickerProps) {
  function toggle(day: DayOfWeek) {
    onChange(value.includes(day) ? value.filter((d) => d !== day) : sortDays([...value, day]))
  }

  return (
    <div className="d-flex flex-wrap gap-1" role="group" aria-label={label}>
      {weekDays.map(({ value: day, short }) => {
        const active = value.includes(day)
        return (
          <button
            key={day}
            type="button"
            className={`btn btn-sm ${active ? 'btn-primary' : 'btn-outline-secondary'}`}
            style={{ minWidth: '2.75rem' }}
            aria-pressed={active}
            disabled={disabled}
            onClick={() => toggle(day)}
          >
            {short}
          </button>
        )
      })}
    </div>
  )
}
