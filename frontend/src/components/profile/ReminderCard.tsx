import { useCallback, useEffect, useState } from 'react'
import { getErrorMessage } from '../../api/errors'
import { getReminders, sendTestReminder } from '../../api/reminders'
import type { Reminder } from '../../api/types'
import { Alert, Button } from '../Form'

const channelLabels = { Email: 'E-mail', Sms: 'SMS' } as const

function formatSentAt(reminder: Reminder): string {
  if (!reminder.sentAt) return ''
  return new Date(reminder.sentAt).toLocaleString('da-DK', {
    day: 'numeric',
    month: 'short',
    hour: '2-digit',
    minute: '2-digit',
  })
}

/** Seneste påmindelser og en knap til at sende en test, så man kan se, hvordan de ser ud. */
export default function ReminderCard() {
  const [reminders, setReminders] = useState<Reminder[] | null>(null)
  const [sending, setSending] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [message, setMessage] = useState<string | null>(null)

  const load = useCallback(() => {
    getReminders()
      .then(setReminders)
      .catch((err) => setError(getErrorMessage(err)))
  }, [])

  useEffect(load, [load])

  async function handleTest() {
    setError(null)
    setMessage(null)
    setSending(true)

    try {
      const result = await sendTestReminder()
      setMessage(result.message)
      load()
    } catch (err) {
      setError(getErrorMessage(err))
    } finally {
      setSending(false)
    }
  }

  return (
    <div className="card">
      <div className="card-header d-flex flex-wrap justify-content-between align-items-center gap-2">
        <span className="fw-semibold">Seneste påmindelser</span>
        <Button variant="outline-secondary" className="btn-sm" onClick={handleTest} loading={sending}>
          Send en testpåmindelse
        </Button>
      </div>

      {(error || message) && (
        <div className="card-body pb-0">
          {error && <Alert>{error}</Alert>}
          {message && <Alert kind="success">{message}</Alert>}
        </div>
      )}

      {reminders === null ? (
        !error && <div className="card-body text-body-secondary">Henter påmindelser…</div>
      ) : reminders.length === 0 ? (
        <div className="card-body text-body-secondary">
          Der er ikke sendt nogen påmindelser endnu. De sendes automatisk før dine opgaver, når de er slået til.
        </div>
      ) : (
        <ul className="list-group list-group-flush">
          {reminders.map((reminder) => (
            <li key={reminder.id} className="list-group-item d-flex flex-wrap align-items-center gap-2">
              <span className="badge text-bg-secondary">{channelLabels[reminder.channel]}</span>
              <span className="me-auto">{reminder.taskTitle}</span>
              {reminder.status === 'Failed' && <span className="badge text-bg-danger">Fejlede</span>}
              <span className="small text-body-secondary">{formatSentAt(reminder)}</span>
            </li>
          ))}
        </ul>
      )}
    </div>
  )
}
