import { areas } from '../../utils/onboarding'
import GameIcon from '../GameIcon'

interface AreaStepProps {
  selected: string[]
  onToggle: (areaId: string) => void
}

/** Trin 1: hvad vil brugeren gerne have mere af i hverdagen? */
export default function AreaStep({ selected, onToggle }: AreaStepProps) {
  return (
    <>
      <h2 className="h5">Hvad vil du gerne have mere af?</h2>
      <p className="text-body-secondary">Vælg et eller flere områder. Du får forslag til opgaver ud fra dem.</p>

      <div className="row g-2">
        {areas.map((area) => {
          const active = selected.includes(area.id)
          return (
            <div key={area.id} className="col-6 col-md-3">
              <button
                type="button"
                className={`card h-100 w-100 text-center p-3 ${active ? 'border-primary bg-primary-subtle' : ''}`}
                aria-pressed={active}
                onClick={() => onToggle(area.id)}
              >
                <GameIcon name={area.icon} className="fs-2 mb-2 mx-auto text-primary" />
                <span className="fw-semibold small d-block">{area.label}</span>
                <span className="small text-body-secondary d-block">{area.description}</span>
              </button>
            </div>
          )
        })}
      </div>
    </>
  )
}
