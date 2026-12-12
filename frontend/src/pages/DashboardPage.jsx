import { useAuth } from '../auth/useAuth'

export function DashboardPage() {
  const { user } = useAuth()

  return (
    <section>
      <h1>Welcome, {user?.name}</h1>
      <p>Your task overview will appear here.</p>
    </section>
  )
}