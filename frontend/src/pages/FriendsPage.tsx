import { useEffect, useState, type SubmitEvent } from 'react'
import { useNavigate } from 'react-router-dom'
import { getErrorMessage } from '../api/errors'
import {
  acceptFriendRequest,
  deleteFriendRequest,
  getFriends,
  removeFriend,
  sendFriendRequest,
} from '../api/friends'
import type { Friend, FriendRequest, FriendsOverview } from '../api/types'
import { useAuth } from '../auth/useAuth'
import { Alert, Button, TextField } from '../components/Form'
import { friendColor, friendTextColor, getSelectedFriends, setSelectedFriends } from '../utils/friends'

function initials(name: string): string {
  return name.trim().charAt(0).toUpperCase() || '?'
}

/** Rund "avatar" med vennens forbogstav i samme farve, som vennens opgaver får i ugeplanen. */
function FriendAvatar({ name, index }: { name: string; index?: number }) {
  const style =
    index === undefined
      ? undefined
      : { backgroundColor: friendColor(index), color: friendTextColor(index) }

  return (
    <span
      className={`rounded-circle d-inline-flex align-items-center justify-content-center fw-semibold flex-shrink-0${
        index === undefined ? ' bg-secondary-subtle' : ''
      }`}
      style={{ width: 36, height: 36, ...style }}
      aria-hidden="true"
    >
      {initials(name)}
    </span>
  )
}

/** Venner: tilføj med e-mail, svar på anmodninger og se, hvem man kan følge i ugeplanen. */
export default function FriendsPage() {
  const navigate = useNavigate()
  const { profile } = useAuth()
  const [overview, setOverview] = useState<FriendsOverview | null>(null)
  const [email, setEmail] = useState('')
  const [sending, setSending] = useState(false)
  const [busyKey, setBusyKey] = useState<string | null>(null)
  const [confirmRemoveId, setConfirmRemoveId] = useState<number | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [success, setSuccess] = useState<string | null>(null)

  useEffect(() => {
    getFriends()
      .then(setOverview)
      .catch((err) => setError(getErrorMessage(err)))
  }, [])

  /** Kører en ændring og viser den nye oversigt. busyKey viser spinner på den rigtige knap. */
  async function run(key: string, action: () => Promise<FriendsOverview>, message?: string) {
    setError(null)
    setSuccess(null)
    setBusyKey(key)

    try {
      setOverview(await action())
      if (message) setSuccess(message)
    } catch (err) {
      setError(getErrorMessage(err))
    } finally {
      setBusyKey(null)
      setConfirmRemoveId(null)
    }
  }

  async function handleSend(e: SubmitEvent) {
    e.preventDefault()
    setError(null)
    setSuccess(null)
    setSending(true)

    try {
      const before = overview?.friends.length ?? 0
      const result = await sendFriendRequest(email.trim())
      setOverview(result)
      setEmail('')
      // Havde den anden allerede spurgt, er I venner nu i stedet for at vente på svar
      setSuccess(
        result.friends.length > before
          ? 'I er nu venner! Du kan se deres ugeplan i ugeplanen.'
          : 'Anmodningen er sendt. Når den bliver accepteret, kan I se hinandens ugeplaner.',
      )
    } catch (err) {
      setError(getErrorMessage(err))
    } finally {
      setSending(false)
    }
  }

  function showInWeekPlan(friend: Friend) {
    // Vælg vennen i ugeplanen, så vedkommendes opgaver vises med det samme
    if (profile) {
      const selected = getSelectedFriends(profile.id)
      if (!selected.includes(friend.userId)) {
        setSelectedFriends(profile.id, [...selected, friend.userId])
      }
    }
    navigate('/week-plan')
  }

  function requestRow(request: FriendRequest, incoming: boolean) {
    return (
      <li key={request.id} className="list-group-item d-flex flex-wrap align-items-center gap-2">
        <FriendAvatar name={request.displayName} />
        <div className="me-auto">
          <div className="fw-semibold">{request.displayName}</div>
          <div className="small text-body-secondary">{request.email}</div>
        </div>
        {incoming ? (
          <>
            <Button
              variant="success"
              className="btn-sm"
              loading={busyKey === `accept:${request.id}`}
              disabled={busyKey !== null}
              onClick={() =>
                run(`accept:${request.id}`, () => acceptFriendRequest(request.id), `Du og ${request.displayName} er nu venner!`)
              }
            >
              Accepter
            </Button>
            <Button
              variant="outline-secondary"
              className="btn-sm"
              loading={busyKey === `decline:${request.id}`}
              disabled={busyKey !== null}
              onClick={() => run(`decline:${request.id}`, () => deleteFriendRequest(request.id))}
            >
              Afvis
            </Button>
          </>
        ) : (
          <Button
            variant="outline-secondary"
            className="btn-sm"
            loading={busyKey === `cancel:${request.id}`}
            disabled={busyKey !== null}
            onClick={() => run(`cancel:${request.id}`, () => deleteFriendRequest(request.id))}
          >
            Træk tilbage
          </Button>
        )}
      </li>
    )
  }

  return (
    <>
      <p className="text-body-secondary">
        Venner kan se hinandens ugeplaner, titel og tidspunkt, ikke beskrivelsen. I ugeplanen vælger du, hvis plan du
        vil se oven i din egen.
      </p>

      {error && <Alert>{error}</Alert>}
      {success && <Alert kind="success">{success}</Alert>}

      <div className="row g-4">
        <div className="col-12 col-lg-5">
          <div className="card mb-4">
            <div className="card-header fw-semibold">Tilføj en ven</div>
            <div className="card-body">
              <form onSubmit={handleSend} noValidate>
                <TextField
                  label="Vennens e-mail"
                  type="email"
                  autoComplete="off"
                  value={email}
                  onChange={(e) => setEmail(e.target.value)}
                  hint="Den e-mail, din ven er oprettet med i LevelUp."
                  required
                />
                <Button type="submit" loading={sending} disabled={!email.trim()}>
                  Send venneanmodning
                </Button>
              </form>
            </div>
          </div>

          {overview && overview.incoming.length > 0 && (
            <div className="card mb-4 border-primary">
              <div className="card-header fw-semibold">
                Venneanmodninger <span className="badge text-bg-primary ms-1">{overview.incoming.length}</span>
              </div>
              <ul className="list-group list-group-flush">{overview.incoming.map((r) => requestRow(r, true))}</ul>
            </div>
          )}

          {overview && overview.outgoing.length > 0 && (
            <div className="card mb-4">
              <div className="card-header fw-semibold">Sendte anmodninger</div>
              <ul className="list-group list-group-flush">{overview.outgoing.map((r) => requestRow(r, false))}</ul>
            </div>
          )}
        </div>

        <div className="col-12 col-lg-7">
          <div className="card">
            <div className="card-header fw-semibold">
              Dine venner{overview && overview.friends.length > 0 && ` (${overview.friends.length})`}
            </div>

            {overview === null ? (
              !error && <div className="card-body text-body-secondary">Henter venner…</div>
            ) : overview.friends.length === 0 ? (
              <div className="card-body text-body-secondary">
                Du har ingen venner her endnu. Send en anmodning til en ven, så kan I holde hinanden op på jeres planer.
              </div>
            ) : (
              <ul className="list-group list-group-flush">
                {overview.friends.map((friend, index) => (
                  <li key={friend.userId} className="list-group-item d-flex flex-wrap align-items-center gap-2">
                    <FriendAvatar name={friend.displayName} index={index} />
                    <div className="me-auto">
                      <div className="fw-semibold">
                        {friend.displayName} <span className="badge text-bg-primary ms-1">Level {friend.level}</span>
                      </div>
                      <div className="small text-body-secondary">{friend.email}</div>
                    </div>

                    {confirmRemoveId === friend.userId ? (
                      <>
                        <span className="small">Fjern {friend.displayName}?</span>
                        <Button
                          variant="danger"
                          className="btn-sm"
                          loading={busyKey === `remove:${friend.userId}`}
                          onClick={() =>
                            run(
                              `remove:${friend.userId}`,
                              () => removeFriend(friend.userId),
                              `${friend.displayName} er fjernet fra dine venner.`,
                            )
                          }
                        >
                          Ja, fjern
                        </Button>
                        <Button variant="outline-secondary" className="btn-sm" onClick={() => setConfirmRemoveId(null)}>
                          Nej
                        </Button>
                      </>
                    ) : (
                      <>
                        <button type="button" className="btn btn-outline-primary btn-sm" onClick={() => showInWeekPlan(friend)}>
                          Se ugeplan
                        </button>
                        <Button
                          variant="outline-danger"
                          className="btn-sm"
                          disabled={busyKey !== null}
                          onClick={() => setConfirmRemoveId(friend.userId)}
                        >
                          Fjern
                        </Button>
                      </>
                    )}
                  </li>
                ))}
              </ul>
            )}
          </div>
        </div>
      </div>
    </>
  )
}
