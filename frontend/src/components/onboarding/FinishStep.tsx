import { reminderOptions } from '../../utils/reminders'
import { SelectField, SwitchField } from '../Form'

const weekOptions = [
  { value: '1', label: '1 uge' },
  { value: '2', label: '2 uger' },
  { value: '4', label: '4 uger' },
  { value: '8', label: '8 uger' },
]

export interface FinishChoices {
  weeks: number
  emailReminders: boolean
  smsReminders: boolean
  reminderMinutesBefore: number
}

interface FinishStepProps {
  value: FinishChoices
  onChange: (value: FinishChoices) => void
  /** SMS kan kun vælges med et bekræftet telefonnummer. */
  smsAvailable: boolean
  tasksPerWeek: number
}

/** Trin 4: påmindelser og hvor langt frem ugeplanen skal laves. */
export default function FinishStep({ value, onChange, smsAvailable, tasksPerWeek }: FinishStepProps) {
  const set = (changes: Partial<FinishChoices>) => onChange({ ...value, ...changes })
  const remindersOn = value.emailReminders || value.smsReminders

  return (
    <>
      <h2 className="h5">Næsten færdig!</h2>
      <p className="text-body-secondary">Skal vi minde dig om dine opgaver? Vi lover at være sjove (det meste af tiden).</p>

      <div className="row g-4">
        <div className="col-md-6">
          <h3 className="h6">Påmindelser</h3>
          <SwitchField
            label="På e-mail"
            checked={value.emailReminders}
            onChange={(checked) => set({ emailReminders: checked })}
          />
          <SwitchField
            label="På SMS"
            checked={value.smsReminders}
            disabled={!smsAvailable}
            hint={smsAvailable ? undefined : 'Tilføj og bekræft dit telefonnummer under Profil for at bruge SMS.'}
            onChange={(checked) => set({ smsReminders: checked })}
          />
          <div className="mt-3">
            <SelectField
              label="Send påmindelsen"
              value={String(value.reminderMinutesBefore)}
              options={reminderOptions}
              disabled={!remindersOn}
              onChange={(e) => set({ reminderMinutesBefore: Number(e.target.value) })}
            />
          </div>
        </div>

        <div className="col-md-6">
          <h3 className="h6">Din ugeplan</h3>
          <SelectField
            label="Læg opgaverne ind for de næste"
            value={String(value.weeks)}
            options={weekOptions}
            onChange={(e) => set({ weeks: Number(e.target.value) })}
          />
          <div className="alert alert-info py-2 mb-0">
            {tasksPerWeek === 0
              ? 'Du har ikke valgt nogen opgaver. Du kan altid tilføje dem i ugeplanen.'
              : `Du får ${tasksPerWeek} opgaver om ugen – det er ${tasksPerWeek * 20} XP, hvis du klarer dem alle!`}
          </div>
        </div>
      </div>
    </>
  )
}
