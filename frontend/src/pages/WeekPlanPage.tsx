import FullCalendar, {
  type CalendarRef,
  type DateSelectInfo,
  type EventClickInfo,
  type EventDropInfo,
  type EventInput,
  type EventResizeDoneInfo,
  type EventSourceFuncInfo,
} from '@fullcalendar/react'
import interactionPlugin from '@fullcalendar/react/interaction'
import daLocale from '@fullcalendar/react/locales/da'
import '@fullcalendar/react/skeleton.css'
import classicThemePlugin from '@fullcalendar/react/themes/classic'
import '@fullcalendar/react/themes/classic/palette.css'
import '@fullcalendar/react/themes/classic/theme.css'
import timeGridPlugin from '@fullcalendar/react/timegrid'
import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { Link, useLocation } from 'react-router-dom'
import { getErrorMessage } from '../api/errors'
import { getFriends, getFriendTasks } from '../api/friends'
import { getTasks, updateTask } from '../api/tasks'
import type { CompleteTaskResponse, Friend, FriendTask, OnboardingResponse, TaskItem } from '../api/types'
import { useAuth } from '../auth/useAuth'
import { Alert } from '../components/Form'
import FriendOverlayCard from '../components/FriendOverlayCard'
import RewardText from '../components/RewardText'
import TaskModal, { type TaskModalMode } from '../components/TaskModal'
import { addMinutes, toLocalIso } from '../utils/dates'
import { friendColor, friendTextColor, getSelectedFriends, setSelectedFriends } from '../utils/friends'
import { rewardMessage, type RewardPart } from '../utils/rewards'
import './WeekPlanPage.css'

const TASK_COLOR = '#0d6efd' // Bootstrap "primary"
const COMPLETED_COLOR = '#198754' // Bootstrap "success"

function toEvent(task: TaskItem): EventInput {
  const completed = task.status === 'Completed'

  // Felter sættes kun når de har en værdi. FullCalendar opfatter "color: undefined" som en farve
  return {
    id: String(task.id),
    // ↻ viser at opgaven er del af en gentagende serie
    title: task.seriesId ? `↻ ${task.title}` : task.title,
    start: task.scheduledStart,
    ...(task.scheduledEnd && { end: task.scheduledEnd }),
    ...(completed && { color: COMPLETED_COLOR }),
    // Gennemførte opgaver kan ikke flyttes, kun åbnes
    editable: !completed,
    extendedProps: { task },
  }
}

/** En opgave fra en vens ugeplan. Vises i vennens farve med navnet foran og kan ikke flyttes eller åbnes. */
function toFriendEvent(task: FriendTask, friend: Friend, index: number): EventInput {
  const completed = task.status === 'Completed'

  return {
    id: `friend-${task.id}`,
    // Gennemførte opgaver vises nedtonede (se WeekPlanPage.css)
    title: `${friend.displayName}: ${task.title}`,
    start: task.scheduledStart,
    ...(task.scheduledEnd && { end: task.scheduledEnd }),
    // FullCalendar 7 bruger "color" til baggrund og kant og "contrastColor" til teksten
    color: friendColor(index),
    contrastColor: friendTextColor(index),
    editable: false,
    className: completed ? 'friend-event friend-event-done' : 'friend-event',
    extendedProps: { friendTask: task },
  }
}

/** Næste hele time, bruges når man trykker "Ny opgave". */
function nextFullHour(): Date {
  const date = new Date()
  date.setHours(date.getHours() + 1, 0, 0, 0)
  return date
}

export default function WeekPlanPage() {
  const calendarRef = useRef<CalendarRef>(null)
  const { profile, refreshProfile } = useAuth()
  const userId = profile?.id
  const [modal, setModal] = useState<TaskModalMode | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [reward, setReward] = useState<RewardPart[] | null>(null)

  // Venner og hvem af dem, hvis opgaver vises oven i ens egne. Valget huskes i browseren
  const [friends, setFriends] = useState<Friend[] | null>(null)
  const [incomingRequests, setIncomingRequests] = useState(0)
  const [selectedFriends, setSelected] = useState<number[]>([])
  // Kalenderens hente-funktion læser de nyeste værdier herfra, så den ikke skal skiftes ud
  const friendsRef = useRef<Friend[] | null>(null)
  const selectedRef = useRef<number[]>([])

  // Kommer man direkte fra onboarding, vises hvor mange opgaver der er lagt ind
  const onboarding = (useLocation().state as { onboarding?: OnboardingResponse } | null)?.onboarding
  const [welcome, setWelcome] = useState(
    onboarding
      ? onboarding.tasksCreated > 0
        ? `Din ugeplan er klar! Vi har lagt ${onboarding.tasksCreated} opgaver i din kalender. Tryk på en opgave, når du har gjort den, og optjen XP.`
        : 'Velkommen! Din kalender er tom – træk i den for at lave din første opgave.'
      : null,
  )

  // Henter opgaverne for den uge/dag kalenderen viser. useCallback så kalenderen ikke henter igen ved hver render.
  const loadEvents = useCallback(async (info: EventSourceFuncInfo): Promise<EventInput[]> => {
    try {
      const tasks = await getTasks(toLocalIso(info.start), toLocalIso(info.end))
      setError(null)
      return tasks.map(toEvent)
    } catch (err) {
      setError(getErrorMessage(err))
      return []
    }
  }, [])

  // Venners opgaver hentes som en særskilt kilde, så de kan hentes igen uden at røre ens egne
  const loadFriendEvents = useCallback(async (info: EventSourceFuncInfo): Promise<EventInput[]> => {
    const friendList = friendsRef.current
    const ids = selectedRef.current
    if (!friendList || ids.length === 0) return []

    try {
      const tasks = await getFriendTasks(toLocalIso(info.start), toLocalIso(info.end), ids)
      return tasks.flatMap((task) => {
        const index = friendList.findIndex((f) => f.userId === task.userId)
        return index === -1 ? [] : [toFriendEvent(task, friendList[index], index)]
      })
    } catch (err) {
      setError(getErrorMessage(err))
      return []
    }
  }, [])

  const eventSources = useMemo(
    () => [
      { id: 'own', events: loadEvents },
      { id: 'friends', events: loadFriendEvents },
    ],
    [loadEvents, loadFriendEvents],
  )

  useEffect(() => {
    if (userId === undefined) return
    getFriends()
      .then((overview) => {
        setFriends(overview.friends)
        setIncomingRequests(overview.incoming.length)
        // Fjernede venner sorteres fra det gemte valg
        const friendIds = new Set(overview.friends.map((f) => f.userId))
        setSelected(getSelectedFriends(userId).filter((id) => friendIds.has(id)))
      })
      .catch((err) => setError(getErrorMessage(err)))
  }, [userId])

  // Når valget af venner ændres, hentes kun venners opgaver igen
  useEffect(() => {
    friendsRef.current = friends
    selectedRef.current = selectedFriends
    calendarRef.current?.getApi().getEventSourceById('friends')?.refetch()
  }, [friends, selectedFriends])

  function changeSelectedFriends(ids: number[]) {
    setSelected(ids)
    if (userId !== undefined) setSelectedFriends(userId, ids)
  }

  const refetch = useCallback(() => calendarRef.current?.getApi().refetchEvents(), [])
  const closeModal = useCallback(() => setModal(null), [])

  function handleSelect(info: DateSelectInfo) {
    setModal({ kind: 'create', start: info.start, end: info.end })
    calendarRef.current?.getApi().unselect()
  }

  function handleEventClick(info: EventClickInfo) {
    // Venners opgaver kan kun ses, ikke åbnes
    if (info.event.extendedProps.friendTask) return
    setModal({ kind: 'edit', task: info.event.extendedProps.task as TaskItem })
  }

  /** Opgaven er trukket til et nyt tidspunkt eller gjort længere/kortere. */
  async function handleMove(info: EventDropInfo | EventResizeDoneInfo) {
    const task = info.event.extendedProps.task as TaskItem
    const { start, end } = info.event
    if (!start) return

    try {
      await updateTask(task.id, {
        title: task.title,
        description: task.description,
        scheduledStart: toLocalIso(start),
        scheduledEnd: end ? toLocalIso(end) : null,
      })
      refetch()
    } catch (err) {
      info.revert()
      setError(getErrorMessage(err))
    }
  }

  function handleCompleted(result: CompleteTaskResponse) {
    setReward(rewardMessage(result))
    void refreshProfile()
  }

  function openNewTask() {
    const start = nextFullHour()
    setModal({ kind: 'create', start, end: addMinutes(start, 60) })
  }

  return (
    <>
      <div className="d-flex justify-content-between align-items-center gap-3 mb-3">
        <p className="text-body-secondary mb-0">Træk i kalenderen eller tryk på en opgave for at redigere den.</p>
        <div className="d-flex flex-wrap justify-content-end gap-2">
          {/* Samme guide som nye brugere får – lægger flere opgaver ind ud fra mål og tid */}
          <Link to="/welcome" className="btn btn-outline-primary text-nowrap">
            Hjælp til ugeplanen
          </Link>
          <button type="button" className="btn btn-primary text-nowrap" onClick={openNewTask}>
            Ny opgave
          </button>
        </div>
      </div>

      {error && <Alert>{error}</Alert>}
      {welcome && (
        <div className="alert alert-success alert-dismissible py-2" role="status">
          {welcome}
          <button type="button" className="btn-close py-2" aria-label="Luk" onClick={() => setWelcome(null)} />
        </div>
      )}
      {reward && (
        <div className="alert alert-success alert-dismissible py-2" role="status">
          <RewardText parts={reward} />
          <button type="button" className="btn-close py-2" aria-label="Luk" onClick={() => setReward(null)} />
        </div>
      )}

      <div className="row g-3">
        <div className="col-12 col-lg-9">
          <div className="card">
            <div className="card-body levelup-calendar">
              <FullCalendar
                ref={calendarRef}
                plugins={[timeGridPlugin, interactionPlugin, classicThemePlugin]}
                locale={daLocale}
                initialView={window.innerWidth < 768 ? 'timeGridDay' : 'timeGridWeek'}
                headerToolbar={{ start: 'prev,next today', center: 'title', end: 'timeGridWeek,timeGridDay' }}
                allDaySlot={false}
                slotMinTime="06:00"
                slotMaxTime="24:00"
                scrollTime="08:00"
                height="70vh"
                eventColor={TASK_COLOR}
                nowIndicator
                selectable
                selectMirror
                editable
                eventSources={eventSources}
                select={handleSelect}
                eventClick={handleEventClick}
                eventDrop={handleMove}
                eventResize={handleMove}
              />
            </div>
          </div>
        </div>

        <div className="col-12 col-lg-3">
          <FriendOverlayCard
            friends={friends}
            selected={selectedFriends}
            incomingRequests={incomingRequests}
            onChange={changeSelectedFriends}
          />
        </div>
      </div>

      {modal && (
        <TaskModal mode={modal} onClose={closeModal} onChanged={refetch} onCompleted={handleCompleted} />
      )}
    </>
  )
}
