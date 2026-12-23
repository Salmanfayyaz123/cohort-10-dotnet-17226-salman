// Two-column page for login and sign-up: brand panel on the left, form on the right
const HIGHLIGHTS = [
  'Assign tasks and track their status',
  'See pending, in-progress and overdue work at a glance',
  'Live updates, plus CSV, Excel and PDF export',
]

export function AuthLayout({ title, subtitle, children }) {
  return (
    <div className="auth-layout">
      <aside className="auth-brand">
        <div className="auth-brand-logo">
          <img src="/favicon.svg" alt="" width="40" height="40" />
          <span>Task Manager</span>
        </div>

        <h2>Organise your team&apos;s work in one place.</h2>

        <ul>
          {HIGHLIGHTS.map((highlight) => (
            <li key={highlight}>{highlight}</li>
          ))}
        </ul>
      </aside>

      <main className="auth-main">
        <div className="auth-panel">
          <h1>{title}</h1>
          {subtitle && <p className="auth-subtitle">{subtitle}</p>}
          {children}
        </div>
      </main>
    </div>
  )
}