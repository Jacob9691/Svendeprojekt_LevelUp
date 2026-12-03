import { Link } from 'react-router-dom'
import type { Friend } from '../api/types'
import { friendColor } from '../utils/friends'

interface FriendOverlayCardProps {
  /** null mens vennerne hentes */
  friends: Friend[] | null
  selected: number[]
  incomingRequests: number
  onChange: (selected: number[]) => void
}

/** Liste i ugeplanen, hvor man sætter flueben ved de venner, hvis opgaver skal vises oven i ens egne. */
export default function FriendOverlayCard({ friends, selected, incomingRequests, onChange }: FriendOverlayCardProps) {
  function toggle(userId: number) {
    onChange(selected.includes(userId) ? selected.filter((id) => id !== userId) : [...selected, userId])
  }

  const allSelected = friends !== null && friends.length > 0 && selected.length === friends.length

  return (
    <div className="card">
      <div className="card-header d-flex justify-content-between align-items-center">
        <span className="fw-semibold">Venners ugeplaner</span>
        {friends && friends.length > 1 && (
          <button
            type="button"
            className="btn btn-link btn-sm p-0"
            onClick={() => onChange(allSelected ? [] : friends.map((f) => f.userId))}
          >
            {allSelected ? 'Skjul alle' : 'Vis alle'}
          </button>
        )}
      </div>

      {friends === null ? (
        <div className="card-body small text-body-secondary">Henter venner…</div>
      ) : friends.length === 0 ? (
        <div className="card-body small text-body-secondary">
          Tilføj venner for at se deres opgaver oven i dine egne.
        </div>
      ) : (
        <ul className="list-group list-group-flush">
          {friends.map((friend, index) => {
            const id = `friend-overlay-${friend.userId}`
            return (
              <li key={friend.userId} className="list-group-item">
                <div className="form-check mb-0">
                  <input
                    id={id}
                    type="checkbox"
                    className="form-check-input"
                    checked={selected.includes(friend.userId)}
                    onChange={() => toggle(friend.userId)}
                  />
                  <label htmlFor={id} className="form-check-label d-flex align-items-center gap-2">
                    <span
                      className="rounded-circle d-inline-block flex-shrink-0"
                      style={{ width: 12, height: 12, backgroundColor: friendColor(index) }}
                      aria-hidden="true"
                    />
                    <span className="text-truncate">{friend.displayName}</span>
                    <span className="small text-body-secondary ms-auto">Lvl {friend.level}</span>
                  </label>
                </div>
              </li>
            )
          })}
        </ul>
      )}

      <div className="card-footer bg-transparent small">
        <Link to="/friends">{friends && friends.length > 0 ? 'Administrer venner' : 'Find venner'}</Link>
        {incomingRequests > 0 && (
          <span className="badge text-bg-primary ms-2">
            {incomingRequests} {incomingRequests === 1 ? 'ny anmodning' : 'nye anmodninger'}
          </span>
        )}
      </div>
    </div>
  )
}
