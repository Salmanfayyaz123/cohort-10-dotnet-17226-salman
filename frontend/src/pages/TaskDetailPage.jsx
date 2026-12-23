import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { useAuth } from '../auth/useAuth'
import { PriorityBadge, StatusBadge } from '../components/Badges'
import { useApiData } from '../hooks/useApiData'
import { formatDate, isOverdue } from '../utils/dates'
import { useTaskEvents } from '../hooks/useTaskEvents'
export function TaskDetailPage() {
  const { id } = useParams()
  const { user, isAdmin, authRequest } = useAuth()
  const navigate = useNavigate()
  const { data: task, error, loading, reload } = useApiData(`/api/tasks/${id}`)
  const [deletedElsewhere, setDeletedElsewhere] = useState(false)

  // Live updates: refresh when this task changes; show a notice if someone deletes it
  useTaskEvents((change) => {
    if (change.taskId !== Number(id)) {
      return
    }
    if (change.type === 'deleted') {
      setDeletedElsewhere(true)
    } else {
      reload()
    }
  })

  const [deleteError, setDeleteError] = useState('')
  const [deleting, setDeleting] = useState(false)

  async function handleDelete() {
    if (!window.confirm(`Delete "${task.title}"? This cannot be undone.`)) {
      return
    }

    setDeleteError('')
    setDeleting(true)
    try {
      await authRequest(`/api/tasks/${id}`, { method: 'DELETE' })
      void navigate('/tasks', { replace: true })
    } catch (err) {
      setDeleteError(err.message)
      setDeleting(false)
    }
  }
    if (deletedElsewhere) {
    return (
      <section>
        <p className="alert alert-error">This task was deleted.</p>
        <Link to="/tasks">← Back to tasks</Link>
      </section>
    )
  }
  if (error) {
    return (
      <section>
        <p className="alert alert-error">{error}</p>
        <Link to="/tasks">← Back to tasks</Link>
      </section>
    )
  }

   // During a live refresh keep showing the task instead of flashing "Loading…"
  if (!task || (loading && task.id !== Number(id))) {
    return <p className="muted">Loading…</p>
  }

  // Same rule as the API: admins, or the person who created the task
  const canDelete = isAdmin || task.createdByUserId === user?.id

  return (
    <section className="card detail-card">
      <div className="page-header">
        <h1>{task.title}</h1>
        <div className="actions">
          <Link to={`/tasks/${id}/edit`} className="btn btn-secondary">
            Edit
          </Link>
          {canDelete && (
            <button type="button" className="btn btn-danger" onClick={handleDelete} disabled={deleting}>
              {deleting ? 'Deleting…' : 'Delete'}
            </button>
          )}
        </div>
      </div>

      {deleteError && <p className="alert alert-error">{deleteError}</p>}

      <div className="badges">
        <StatusBadge status={task.status} />
        <PriorityBadge priority={task.priority} />
        {isOverdue(task) && <span className="pill pill-overdue">Overdue</span>}
      </div>

      <p className="description">{task.description || 'No description.'}</p>

      <dl className="details">
        <dt>Category</dt>
        <dd>{task.categoryName ?? '—'}</dd>
        <dt>Due date</dt>
        <dd>{formatDate(task.dueDate)}</dd>
        <dt>Assigned to</dt>
        <dd>{task.assignedToName}</dd>
        <dt>Created by</dt>
        <dd>{task.createdByName}</dd>
        <dt>Created</dt>
        <dd>{formatDate(task.createdAt)}</dd>
        <dt>Last updated</dt>
        <dd>{formatDate(task.updatedAt)}</dd>
      </dl>

      <Link to="/tasks">← Back to tasks</Link>
    </section>
  )
}