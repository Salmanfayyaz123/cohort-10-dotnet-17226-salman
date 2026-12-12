import { NavLink, Outlet, useNavigate } from 'react-router'
import { useAuth } from '../auth/useAuth'

export function Layout() {
  const { user, isAdmin, logout } = useAuth()
  const navigate = useNavigate()

  function handleLogout() {
    logout()
    navigate('/login', { replace: true })
  }

  return (
    <div className="app">
      <header className="navbar">
        <span className="brand">Task Manager</span>

        <nav className="nav-links">
          <NavLink to="/" end>
            Dashboard
          </NavLink>
          {isAdmin && <NavLink to="/users/new">Create user</NavLink>}
        </nav>

        <div className="navbar-user">
          <span>
            {user?.name} {isAdmin && <span className="badge">Admin</span>}
          </span>
          <button type="button" className="btn btn-secondary" onClick={handleLogout}>
            Log out
          </button>
        </div>
      </header>

      <main className="container">
        <Outlet />
      </main>
    </div>
  )
}