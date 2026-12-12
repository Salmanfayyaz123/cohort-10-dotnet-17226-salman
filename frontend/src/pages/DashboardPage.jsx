import { Link } from 'react-router'
import { useAuth } from '../auth/useAuth'
import { useApiData } from '../hooks/useApiData'

// Each card opens the task list with the matching filter (overdue has no filter)
const CARDS = [
  { key: 'total', label: 'Total tasks', link: '/tasks' },
  { key: 'pending', label: 'Pending', link: '/tasks?status=Pending' },
  { key: 'inProgress', label: 'In progress', link: '/tasks?status=InProgress' },
  { key: 'completed', label: 'Completed', link: '/tasks?status=Completed' },
  { key: 'overdue', label: 'Overdue', link: null },
]

export function DashboardPage() {
  const { user, isAdmin } = useAuth()
  const { data: counts, error, loading } = useApiData('/api/dashboard/counts')

  return (
    <section>
      <div className="page-header">
        <div>
          <h1>Welcome, {user?.name}</h1>
          <p className="muted">
            {isAdmin ? 'Showing all tasks in the system.' : 'Showing tasks assigned to you or created by you.'}
          </p>
        </div>
        <Link to="/tasks/new" className="btn btn-primary btn-inline">
          New task
        </Link>
      </div>

      {error && <p className="alert alert-error">{error}</p>}
      {loading && !counts && <p className="muted">Loading…</p>}

      {counts && (
        <div className="stats-grid">
          {CARDS.map((card) => {
            const content = (
              <>
                <span className="stat-value">{counts[card.key]}</span>
                <span className="stat-label">{card.label}</span>
              </>
            )

            return card.link ? (
              <Link key={card.key} to={card.link} className={`card stat-card stat-${card.key}`}>
                {content}
              </Link>
            ) : (
              <div key={card.key} className={`card stat-card stat-${card.key}`}>
                {content}
              </div>
            )
          })}
        </div>
      )}
    </section>
  )
}