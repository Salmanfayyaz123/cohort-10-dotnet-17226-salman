import { Link } from 'react-router'
import { useAuth } from '../auth/useAuth'
import { PriorityBadge } from '../components/Badges'
import { useApiData } from '../hooks/useApiData'
import { useTaskEvents } from '../hooks/useTaskEvents'
import { formatDate } from '../utils/dates'

// Each card opens the task list with the matching filter
const CARDS = [
  { key: 'total', label: 'Total tasks', icon: '☰', link: '/tasks' },
  { key: 'pending', label: 'Pending', icon: '◷', link: '/tasks?status=Pending' },
  { key: 'inProgress', label: 'In progress', icon: '↻', link: '/tasks?status=InProgress' },
  { key: 'completed', label: 'Completed', icon: '✓', link: '/tasks?status=Completed' },
  { key: 'overdue', label: 'Overdue', icon: '!', link: '/tasks?overdue=true' },
]

// Segments of the progress bar
const PROGRESS_PARTS = [
  { key: 'completed', label: 'Completed' },
  { key: 'inProgress', label: 'In progress' },
  { key: 'pending', label: 'Pending' },
]

const ATTENTION_LIMIT = 5

function percentOf(value, total) {
  return total > 0 ? Math.round((value / total) * 100) : 0
}

function greeting() {
  const hour = new Date().getHours()
  if (hour < 12) {
    return 'Good morning'
  }
  return hour < 18 ? 'Good afternoon' : 'Good evening'
}

export function DashboardPage() {
  const { user, isAdmin } = useAuth()
  const { data: counts, error, loading, reload } = useApiData('/api/dashboard/counts')
  const { data: overdueTasks, reload: reloadOverdue } = useApiData('/api/tasks?overdue=true')

  // Refresh the counts and the overdue list whenever a task you can see changes
  useTaskEvents(() => {
    reload()
    reloadOverdue()
  })

  return (
    <section>
      <div className="page-header">
        <div>
          <h1>{greeting()}, {user?.name}</h1>
          <p className="muted">
            {isAdmin ? 'Here is an overview of all tasks in the system.' : 'Here is an overview of your tasks.'}
          </p>
        </div>
        <Link to="/tasks/new" className="btn btn-primary btn-inline">
          New task
        </Link>
      </div>

      {error && <p className="alert alert-error">{error}</p>}
      {loading && !counts && <p className="muted">Loading…</p>}

      {counts && (
        <>
          <div className="stats-grid">
            {CARDS.map((card) => {
              const value = counts[card.key]
              const isAlert = card.key === 'overdue' && value > 0

              return (
                <Link key={card.key} to={card.link}
                  className={`card stat-card stat-${card.key}${isAlert ? ' stat-alert' : ''}`}>
                  <div className="stat-head">
                    <span className="stat-label">{card.label}</span>
                    <span className="stat-icon" aria-hidden="true">{card.icon}</span>
                  </div>
                  <span className="stat-value">{value}</span>
                  <span className="stat-note">
                    {card.key === 'total' ? 'View all tasks →' : `${percentOf(value, counts.total)}% of all tasks`}
                  </span>
                </Link>
              )
            })}
          </div>

          <div className="dashboard-panels">
            <div className="card panel">
              <h2>Progress</h2>
              <p className="progress-rate">
                <strong>{percentOf(counts.completed, counts.total)}%</strong> of tasks completed
              </p>

              <div className="progress-bar" role="img"
                aria-label={`${counts.completed} completed, ${counts.inProgress} in progress, ${counts.pending} pending`}>
                {PROGRESS_PARTS.map((part) => (
                  <span key={part.key} className={`progress-${part.key}`}
                    style={{ width: `${percentOf(counts[part.key], counts.total)}%` }} />
                ))}
              </div>

              <ul className="progress-legend">
                {PROGRESS_PARTS.map((part) => (
                  <li key={part.key}>
                    <span className={`legend-dot progress-${part.key}`} aria-hidden="true" />
                    {part.label}
                    <strong>{counts[part.key]}</strong>
                  </li>
                ))}
              </ul>
            </div>

            <div className="card panel">
              <div className="panel-header">
                <h2>Needs attention</h2>
                {overdueTasks?.length > 0 && <Link to="/tasks?overdue=true">View all →</Link>}
              </div>

              {overdueTasks?.length === 0 && <p className="muted">Nothing is overdue. Nice work!</p>}

              {overdueTasks?.length > 0 && (
                <ul className="attention-list">
                  {overdueTasks.slice(0, ATTENTION_LIMIT).map((task) => (
                    <li key={task.id}>
                      <div>
                        <Link to={`/tasks/${task.id}`}>{task.title}</Link>
                        {isAdmin && <span className="muted"> · {task.assignedToName}</span>}
                      </div>
                      <div className="attention-meta">
                        <PriorityBadge priority={task.priority} />
                        <span className="overdue">Due {formatDate(task.dueDate)}</span>
                      </div>
                    </li>
                  ))}
                </ul>
              )}
            </div>
          </div>
        </>
      )}
    </section>
  )
}