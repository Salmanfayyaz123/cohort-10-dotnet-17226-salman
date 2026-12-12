import { useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { useAuth } from '../auth/useAuth'
import { PriorityBadge, StatusBadge } from '../components/Badges'
import { PRIORITY_OPTIONS, STATUS_OPTIONS } from '../constants/tasks'
import { useApiData } from '../hooks/useApiData'
import { formatDate, isOverdue } from '../utils/dates'

const FILTER_KEYS = ['status', 'priority', 'categoryId', 'assignedToUserId', 'search']

export function TaskListPage() {
    
  const { isAdmin } = useAuth()

  // Filters live in the URL (?status=Pending), so they survive a refresh and can be shared
  const [searchParams, setSearchParams] = useSearchParams()
  const [searchText, setSearchText] = useState(searchParams.get('search') ?? '')

  // Only send filters that have a value
  const query = new URLSearchParams()
  for (const key of FILTER_KEYS) {
    const value = searchParams.get(key)
    if (value) {
      query.set(key, value)
    }
  }
  const queryString = query.toString()
  const tasksPath = queryString ? `/api/tasks?${queryString}` : '/api/tasks'

  const { data: tasks, error, loading } = useApiData(tasksPath)
  const { data: categories } = useApiData('/api/categories')
  const { data: users } = useApiData(isAdmin ? '/api/users' : null)

  function updateFilter(key, value) {
    setSearchParams((previous) => {
      const next = new URLSearchParams(previous)
      if (value) {
        next.set(key, value)
      } else {
        next.delete(key)
      }
      return next
    })
  }

  function handleSearch(event) {
    event.preventDefault()
    updateFilter('search', searchText.trim())
  }

  function clearFilters() {
    setSearchText('')
    setSearchParams({})
  }

  return (
    <section>
      <div className="page-header">
        <h1>Tasks</h1>
        <Link to="/tasks/new" className="btn btn-primary btn-inline">
          New task
        </Link>
      </div>

      <form className="filters" onSubmit={handleSearch}>
        <input
          type="search"
          placeholder="Search title or description"
          aria-label="Search tasks"
          maxLength={100}
          value={searchText}
          onChange={(event) => setSearchText(event.target.value)}
        />
        <button type="submit" className="btn btn-secondary">
          Search
        </button>

        <select aria-label="Status" value={searchParams.get('status') ?? ''}
          onChange={(event) => updateFilter('status', event.target.value)}>
          <option value="">All statuses</option>
          {STATUS_OPTIONS.map((option) => (
            <option key={option.value} value={option.value}>{option.label}</option>
          ))}
        </select>

        <select aria-label="Priority" value={searchParams.get('priority') ?? ''}
          onChange={(event) => updateFilter('priority', event.target.value)}>
          <option value="">All priorities</option>
          {PRIORITY_OPTIONS.map((option) => (
            <option key={option.value} value={option.value}>{option.label}</option>
          ))}
        </select>

        <select aria-label="Category" value={searchParams.get('categoryId') ?? ''}
          onChange={(event) => updateFilter('categoryId', event.target.value)}>
          <option value="">All categories</option>
          {categories?.map((category) => (
            <option key={category.id} value={category.id}>{category.name}</option>
          ))}
        </select>

        {isAdmin && (
          <select aria-label="Assigned to" value={searchParams.get('assignedToUserId') ?? ''}
            onChange={(event) => updateFilter('assignedToUserId', event.target.value)}>
            <option value="">All users</option>
            {users?.map((user) => (
              <option key={user.id} value={user.id}>{user.name}</option>
            ))}
          </select>
        )}

        <button type="button" className="btn btn-link" onClick={clearFilters}>
          Clear
        </button>
      </form>

      {error && <p className="alert alert-error">{error}</p>}
      {loading && !tasks && <p className="muted">Loading…</p>}

      {tasks?.length === 0 && <p className="card empty">No tasks found.</p>}

      {tasks?.length > 0 && (
        <div className="card table-card">
          <table className="task-table">
            <thead>
              <tr>
                <th>Title</th>
                <th>Status</th>
                <th>Priority</th>
                <th>Category</th>
                {isAdmin && <th>Assigned to</th>}
                <th>Due</th>
              </tr>
            </thead>
            <tbody>
              {tasks.map((task) => (
                <tr key={task.id}>
                  <td>
                    <Link to={`/tasks/${task.id}`}>{task.title}</Link>
                  </td>
                  <td><StatusBadge status={task.status} /></td>
                  <td><PriorityBadge priority={task.priority} /></td>
                  <td>{task.categoryName ?? '—'}</td>
                  {isAdmin && <td>{task.assignedToName}</td>}
                  <td className={isOverdue(task) ? 'overdue' : undefined}>{formatDate(task.dueDate)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  )
}