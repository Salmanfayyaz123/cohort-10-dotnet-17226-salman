import { useParams } from 'react-router'
import { TaskForm } from '../components/TaskForm'
import { useApiData } from '../hooks/useApiData'

export function TaskFormPage() {
  const { id } = useParams()
  const { data: task, error, loading } = useApiData(id ? `/api/tasks/${id}` : null)

  if (!id) {
    return <TaskForm />
  }

  if (error) {
    return <p className="alert alert-error">{error}</p>
  }

  if (loading || !task) {
    return <p className="muted">Loading…</p>
  }

  // key: start a fresh form if you switch to editing a different task
  return <TaskForm key={task.id} task={task} />
}