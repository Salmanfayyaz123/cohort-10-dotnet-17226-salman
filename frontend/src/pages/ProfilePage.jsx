import { useNavigate } from 'react-router'
import { useAuth } from '../auth/useAuth'
import { useApiData } from '../hooks/useApiData'
import { formatDate } from '../utils/dates'

export function ProfilePage() {
  const { logout } = useAuth()
  const navigate = useNavigate()
  const { data: profile, error, loading } = useApiData('/api/users/me')

  function handleLogout() {
    logout()
    navigate('/login', { replace: true })
  }

  if (error) {
    return <p className="alert alert-error">{error}</p>
  }

  if (loading || !profile) {
    return <p className="muted">Loading…</p>
  }

  return (
    <section className="card form-card">
      <h1>My profile</h1>

      <dl className="details">
        <dt>Name</dt>
        <dd>{profile.name}</dd>
        <dt>Email</dt>
        <dd>{profile.email}</dd>
        <dt>Role</dt>
        <dd>{profile.roles.join(', ')}</dd>
        <dt>Member since</dt>
        <dd>{formatDate(profile.createdAt)}</dd>
      </dl>

      <button type="button" className="btn btn-secondary" onClick={handleLogout}>
        Log out
      </button>
    </section>
  )
}