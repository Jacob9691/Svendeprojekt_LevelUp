import { areas, type PlannedTask } from '../../utils/onboarding'
import GameIcon from '../GameIcon'
import DayPicker from './DayPicker'

const durations = [10, 15, 20, 30, 45, 60, 90, 120]

interface TasksStepProps {
  plan: PlannedTask[]
  onChange: (plan: PlannedTask[]) => void
  onAddCustom: () => void
}

/** Trin 3: vælg og tilpas forslagene, eller tilføj egne opgaver. */
export default function TasksStep({ plan, onChange, onAddCustom }: TasksStepProps) {
  function update(key: string, changes: Partial<PlannedTask>) {
    onChange(plan.map((task) => (task.key === key ? { ...task, ...changes } : task)))
  }

  function remove(key: string) {
    onChange(plan.filter((task) => task.key !== key))
  }

  const groups = [
    ...areas
      .map((area) => ({ area, tasks: plan.filter((t) => t.areaId === area.id) }))
      .filter((g) => g.tasks.length > 0),
    { area: null, tasks: plan.filter((t) => t.areaId === null) },
  ]

  return (
    <>
      <h2 className="h5">Vælg dine opgaver</h2>
      <p className="text-body-secondary">
        Sæt flueben ved det, du vil have i din ugeplan, og ret dage og tidspunkter, så de passer dig.
      </p>

      {groups.map(({ area, tasks }) =>
        area === null && tasks.length === 0 ? null : (
          <section key={area?.id ?? 'custom'} className="mb-3">
            <h3 className="h6 d-flex align-items-center gap-2">
              {area && <GameIcon name={area.icon} className="text-primary" />}
              {area?.label ?? 'Dine egne opgaver'}
            </h3>

            <ul className="list-group">
              {tasks.map((task) => (
                <li key={task.key} className={`list-group-item${task.selected ? '' : ' bg-body-tertiary'}`}>
                  <div className="d-flex align-items-center gap-2 mb-2">
                    <input
                      type="checkbox"
                      className="form-check-input mt-0 flex-shrink-0"
                      checked={task.selected}
                      aria-label={`Medtag ${task.title || 'opgaven'}`}
                      onChange={(e) => update(task.key, { selected: e.target.checked })}
                    />
                    <input
                      className="form-control form-control-sm"
                      value={task.title}
                      maxLength={150}
                      placeholder="Hvad vil du gøre?"
                      aria-label="Titel"
                      disabled={!task.selected}
                      onChange={(e) => update(task.key, { title: e.target.value })}
                    />
                    {task.areaId === null && (
                      <button
                        type="button"
                        className="btn-close flex-shrink-0"
                        aria-label="Fjern opgaven"
                        onClick={() => remove(task.key)}
                      />
                    )}
                  </div>

                  <div className="d-flex flex-wrap align-items-center gap-2 ps-md-4">
                    <DayPicker
                      label={`Dage for ${task.title}`}
                      value={task.days}
                      disabled={!task.selected}
                      onChange={(days) => update(task.key, { days })}
                    />
                    <input
                      type="time"
                      className="form-control form-control-sm w-auto"
                      value={task.time}
                      aria-label="Tidspunkt"
                      disabled={!task.selected}
                      onChange={(e) => update(task.key, { time: e.target.value })}
                    />
                    <select
                      className="form-select form-select-sm w-auto"
                      value={task.duration}
                      aria-label="Varighed"
                      disabled={!task.selected}
                      onChange={(e) => update(task.key, { duration: Number(e.target.value) })}
                    >
                      {durations.map((minutes) => (
                        <option key={minutes} value={minutes}>
                          {minutes < 60 ? `${minutes} min` : `${minutes / 60} t`.replace('.5', ',5')}
                        </option>
                      ))}
                    </select>
                  </div>
                  {task.selected && task.days.length === 0 && (
                    <div className="small text-danger mt-1 ps-md-4">Vælg mindst én dag.</div>
                  )}
                </li>
              ))}
            </ul>
          </section>
        ),
      )}

      <button type="button" className="btn btn-outline-primary btn-sm" onClick={onAddCustom}>
        + Tilføj din egen opgave
      </button>
    </>
  )
}
