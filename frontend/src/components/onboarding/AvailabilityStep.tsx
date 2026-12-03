import type { DayOfWeek } from '../../api/types'
import { timeSlots, type SlotId } from '../../utils/onboarding'
import DayPicker from './DayPicker'

interface AvailabilityStepProps {
  days: DayOfWeek[]
  slots: SlotId[]
  onDaysChange: (days: DayOfWeek[]) => void
  onToggleSlot: (slot: SlotId) => void
}

/** Trin 2: hvornår har brugeren tid? Bruges til at placere forslagene i kalenderen. */
export default function AvailabilityStep({ days, slots, onDaysChange, onToggleSlot }: AvailabilityStepProps) {
  return (
    <>
      <h2 className="h5">Hvornår har du typisk tid?</h2>
      <p className="text-body-secondary">Vi lægger dine opgaver på de dage og tidspunkter, du vælger her.</p>

      <h3 className="h6 mt-4">Dage</h3>
      <DayPicker label="Dage du har tid" value={days} onChange={onDaysChange} />

      <h3 className="h6 mt-4">Tid på dagen</h3>
      <div className="row g-2">
        {timeSlots.map((slot) => {
          const active = slots.includes(slot.id)
          return (
            <div key={slot.id} className="col-12 col-sm-4">
              <button
                type="button"
                className={`btn w-100 ${active ? 'btn-primary' : 'btn-outline-secondary'}`}
                aria-pressed={active}
                onClick={() => onToggleSlot(slot.id)}
              >
                {slot.label}
                <span className="d-block small opacity-75">
                  {slot.start}–{slot.end}
                </span>
              </button>
            </div>
          )
        })}
      </div>
    </>
  )
}
