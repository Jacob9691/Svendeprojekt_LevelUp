import { useEffect, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { getErrorMessage } from '../api/errors'
import { completeOnboarding, skipOnboarding } from '../api/onboarding'
import { getSettings } from '../api/profile'
import type { Availability, DayOfWeek, Settings } from '../api/types'
import { useAuth } from '../auth/useAuth'
import { Alert, Button } from '../components/Form'
import AreaStep from '../components/onboarding/AreaStep'
import AvailabilityStep from '../components/onboarding/AvailabilityStep'
import FinishStep, { type FinishChoices } from '../components/onboarding/FinishStep'
import TasksStep from '../components/onboarding/TasksStep'
import { buildPlan, timeSlots, weekDays, type PlannedTask, type SlotId } from '../utils/onboarding'

const steps = ['Mål', 'Tid', 'Opgaver', 'Påmindelser']

/** Tilføjer eller fjerner et element. Bruges som funktionel opdatering, så hurtige klik ikke overskriver hinanden. */
const toggleIn = <T,>(item: T) => (list: T[]) =>
  list.includes(item) ? list.filter((x) => x !== item) : [...list, item]

/**
 * Onboarding for nye brugere: vælg områder → hvornår man har tid → tilpas forslag til opgaver →
 * påmindelser. Til sidst lægges opgaverne i kalenderen som gentagende serier.
 */
export default function WelcomePage() {
  const navigate = useNavigate()
  const { profile, refreshProfile } = useAuth()
  // Guiden kan også åbnes fra ugeplanen af brugere, der allerede har været igennem den
  const returning = profile?.onboardingCompleted ?? false

  const [step, setStep] = useState(0)
  const [settings, setSettings] = useState<Settings | null>(null)
  const [areaIds, setAreaIds] = useState<string[]>([])
  const [days, setDays] = useState<DayOfWeek[]>(weekDays.map((d) => d.value))
  const [slots, setSlots] = useState<SlotId[]>(['evening'])
  const [plan, setPlan] = useState<PlannedTask[]>([])
  const [customCount, setCustomCount] = useState(0)
  const [finish, setFinish] = useState<FinishChoices>({
    weeks: 4,
    emailReminders: true,
    smsReminders: false,
    reminderMinutesBefore: 30,
  })
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    getSettings()
      .then((result) => {
        setSettings(result)
        setFinish((current) => ({ ...current, emailReminders: result.emailConfirmed }))
      })
      .catch((err) => setError(getErrorMessage(err)))
  }, [])

  const selectedTasks = plan.filter((task) => task.selected)
  const tasksPerWeek = selectedTasks.reduce((sum, task) => sum + task.days.length, 0)
  const tasksValid = selectedTasks.every((task) => task.title.trim() && task.days.length > 0 && task.time)

  function goTo(next: number) {
    setError(null)
    // Forslagene laves, når man går til opgave-trinnet, så de passer til de valgte områder og tider
    if (next === 2) {
      setPlan((current) => buildPlan(areaIds, days, slots, current))
    }
    setStep(next)
    window.scrollTo({ top: 0 })
  }

  function addCustomTask() {
    const slot = timeSlots.find((s) => slots.includes(s.id)) ?? timeSlots[2]
    setPlan((current) => [
      ...current,
      { key: `custom:${customCount}`, areaId: null, title: '', days, time: slot.defaultTime, duration: 30, selected: true },
    ])
    setCustomCount((n) => n + 1)
  }

  async function handleFinish() {
    setError(null)
    setSaving(true)

    // Hver valgt ugedag × hvert valgt tidsrum gemmes som et tidsrum, brugeren har tid
    const availability: Availability[] = days.flatMap((day) =>
      timeSlots
        .filter((slot) => slots.includes(slot.id))
        .map((slot) => ({ day, startTime: `${slot.start}:00`, endTime: `${slot.end}:00` })),
    )

    try {
      const result = await completeOnboarding({
        tasks: selectedTasks.map((task) => ({
          title: task.title.trim(),
          days: task.days,
          startTime: `${task.time}:00`,
          durationMinutes: task.duration,
        })),
        availability,
        ...finish,
      })
      await refreshProfile()
      navigate('/week-plan', { replace: true, state: { onboarding: result } })
    } catch (err) {
      setError(getErrorMessage(err))
      setSaving(false)
    }
  }

  async function handleSkip() {
    setError(null)
    try {
      await skipOnboarding()
      await refreshProfile()
      navigate('/', { replace: true })
    } catch (err) {
      setError(getErrorMessage(err))
    }
  }

  const canContinue = step === 0 ? areaIds.length > 0 : step === 1 ? days.length > 0 && slots.length > 0 : tasksValid

  return (
    <div className="bg-body-tertiary min-vh-100 py-4">
      <div className="container">
        <div className="row justify-content-center">
          <div className="col-12 col-lg-10 col-xl-8">
            <div className="d-flex justify-content-between align-items-center mb-3">
              <div className="fs-4 fw-bold">
                Level<span className="text-primary">Up</span>
              </div>
              {returning ? (
                <Link to="/week-plan" className="btn btn-link btn-sm text-body-secondary">
                  Annuller
                </Link>
              ) : (
                <button type="button" className="btn btn-link btn-sm text-body-secondary" onClick={handleSkip}>
                  Spring over
                </button>
              )}
            </div>

            <div className="card shadow-sm">
              <div className="card-header bg-transparent">
                {step === 0 &&
                  (returning ? (
                    <p className="mb-2">
                      <strong>Brug for hjælp til ugeplanen?</strong> Vælg hvad du vil have mere af, så lægger vi nye
                      opgaver ind. Dem du allerede har, bliver liggende.
                    </p>
                  ) : (
                    <p className="mb-2">
                      <strong>Velkommen{profile ? `, ${profile.displayName}` : ''}!</strong> Lad os sætte din første
                      ugeplan op. Det tager et par minutter.
                    </p>
                  ))}
                <div className="d-flex justify-content-between small text-body-secondary mb-1">
                  <span>
                    Trin {step + 1} af {steps.length}: {steps[step]}
                  </span>
                </div>
                <div className="progress" style={{ height: 6 }} role="progressbar" aria-label="Fremskridt"
                  aria-valuemin={1} aria-valuemax={steps.length} aria-valuenow={step + 1}>
                  <div className="progress-bar" style={{ width: `${((step + 1) / steps.length) * 100}%` }} />
                </div>
              </div>

              <div className="card-body">
                {error && <Alert>{error}</Alert>}

                {step === 0 && <AreaStep selected={areaIds} onToggle={(id) => setAreaIds(toggleIn(id))} />}
                {step === 1 && (
                  <AvailabilityStep
                    days={days}
                    slots={slots}
                    onDaysChange={setDays}
                    onToggleSlot={(slot) => setSlots(toggleIn(slot))}
                  />
                )}
                {step === 2 && <TasksStep plan={plan} onChange={setPlan} onAddCustom={addCustomTask} />}
                {step === 3 && (
                  <FinishStep
                    value={finish}
                    onChange={setFinish}
                    smsAvailable={settings?.phoneNumberConfirmed ?? false}
                    tasksPerWeek={tasksPerWeek}
                  />
                )}
              </div>

              <div className="card-footer bg-transparent d-flex justify-content-between">
                <Button variant="outline-secondary" onClick={() => goTo(step - 1)} disabled={step === 0 || saving}>
                  Tilbage
                </Button>
                {step < steps.length - 1 ? (
                  <Button onClick={() => goTo(step + 1)} disabled={!canContinue}>
                    Næste
                  </Button>
                ) : (
                  <Button variant="success" onClick={handleFinish} loading={saving}>
                    Lav min ugeplan
                  </Button>
                )}
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>
  )
}
