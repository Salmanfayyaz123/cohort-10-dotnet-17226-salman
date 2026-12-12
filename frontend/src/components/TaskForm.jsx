import { useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { useAuth } from '../auth/useAuth'
import { PRIORITY_OPTIONS, STATUS_OPTIONS } from '../constants/tasks'
import { useApiData } from '../hooks/useApiData'
import { todayValue, toDateValue } from '../utils/dates'
import { FormField } from './FormField'

const EMPTY_FORM = {
  title: '',
  description: '',
  status: 'Pending',
  priority: 'Medium',
  dueDate: '',
  categoryId: '',
  assignedToUserId: '',
}

function toFormValues(task) {
  if (!task) {
    return EMPTY_FORM
  }

  return {
    title: task.title,
    description: task.description ?? '',
    status: task.status,
    priority: task.priority,
    dueDate: toDateValue(task.dueDate),
    categoryId: task.categoryId ? String(task.categoryId) : '',
    assignedToUserId: task.assignedToUserId,
  }
}

// task = undefined: create a new task. task = an existing task: edit it.
export function TaskForm({ task }) {
  const isEdit = Boolean(task)
  const { isAdmin, authRequest } = useAuth()
  const navigate = useNavigate()

  const { data: categories } = useApiData('/api/categories')
  const { data: users } = useApiData(isAdmin ? '/api/users' : null)

  const [form, setForm] = useState(() => toFormValues(task))
  const [error, setError] = useState('')
  const [saving, setSaving] = useState(false)

  function handleChange(event) {
    const { name, value } = event.target
    setForm((previous) => ({ ...previous, [name]: value }))
  }

  async function handleSubmit(event) {
    event.preventDefault()
    setError('')
    setSaving(true)

    const body = {
      title: form.title.trim(),
      description: form.description.trim() || null,
      status: form.status,
      priority: form.priority,
      dueDate: form.dueDate || null,
      categoryId: form.categoryId ? Number(form.categoryId) : null,
      // Only admins choose the assignee; empty = myself (create) or unchanged (edit)
      assignedToUserId: isAdmin && form.assignedToUserId ? form.assignedToUserId : null,
    }

    try {
      const saved = isEdit
        ? await authRequest(`/api/tasks/${task.id}`, { method: 'PUT', body })
        : await authRequest('/api/tasks', { method: 'POST', body })

      navigate(`/tasks/${saved.id}`, { replace: isEdit })
    } catch (err) {
      setError(err.message)
      setSaving(false)
    }
  }

  return (
    <section className="card form-card form-card-wide">
      <h1>{isEdit ? 'Edit task' : 'New task'}</h1>

      {error && <p className="alert alert-error">{error}</p>}

      <form onSubmit={handleSubmit}>
        <FormField id="title" label="Title" maxLength={200}
          value={form.title} onChange={handleChange} required />

        <div className="field">
          <label htmlFor="description">Description</label>
          <textarea id="description" name="description" rows={4} maxLength={2000}
            value={form.description} onChange={handleChange} />
        </div>

        <div className="field-row">
          <div className="field">
            <label htmlFor="status">Status</label>
            <select id="status" name="status" value={form.status} onChange={handleChange}>
              {STATUS_OPTIONS.map((option) => (
                <option key={option.value} value={option.value}>{option.label}</option>
              ))}
            </select>
          </div>

          <div className="field">
            <label htmlFor="priority">Priority</label>
            <select id="priority" name="priority" value={form.priority} onChange={handleChange}>
              {PRIORITY_OPTIONS.map((option) => (
                <option key={option.value} value={option.value}>{option.label}</option>
              ))}
            </select>
          </div>
        </div>

        <div className="field-row">
          {/* No minimum when editing, so an overdue task can still be saved */}
          <FormField id="dueDate" label="Due date" type="date" min={isEdit ? undefined : todayValue()}
            value={form.dueDate} onChange={handleChange} />

          <div className="field">
            <label htmlFor="categoryId">Category</label>
            <select id="categoryId" name="categoryId" value={form.categoryId} onChange={handleChange}>
              <option value="">None</option>
              {categories?.map((category) => (
                <option key={category.id} value={category.id}>{category.name}</option>
              ))}
            </select>
          </div>
        </div>

        {isAdmin && (
          <div className="field">
            <label htmlFor="assignedToUserId">Assign to</label>
            <select id="assignedToUserId" name="assignedToUserId" value={form.assignedToUserId} onChange={handleChange}>
              {!isEdit && <option value="">Myself</option>}
              {users?.map((user) => (
                <option key={user.id} value={user.id}>
                  {user.name} ({user.email})
                </option>
              ))}
            </select>
          </div>
        )}

        <div className="actions">
          <button type="submit" className="btn btn-primary btn-inline" disabled={saving}>
            {saving ? 'Saving…' : 'Save task'}
          </button>
          <Link to={isEdit ? `/tasks/${task.id}` : '/tasks'} className="btn btn-secondary">
            Cancel
          </Link>
        </div>
      </form>
    </section>
  )
}