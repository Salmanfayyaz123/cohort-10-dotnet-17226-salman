import { useState } from 'react'
import { useAuth } from '../auth/useAuth'
import { FormField } from '../components/FormField'

const EMPTY_FORM = { name: '', email: '', password: '', role: 'User' }

export function CreateUserPage() {
  const { authRequest } = useAuth()

  const [form, setForm] = useState(EMPTY_FORM)
  const [error, setError] = useState('')
  const [success, setSuccess] = useState('')
  const [submitting, setSubmitting] = useState(false)

  function handleChange(event) {
    const { name, value } = event.target
    setForm((previous) => ({ ...previous, [name]: value }))
  }

  async function handleSubmit(event) {
    event.preventDefault()
    setError('')
    setSuccess('')
    setSubmitting(true)

    try {
      const user = await authRequest('/api/users', {
        method: 'POST',
        body: { ...form, name: form.name.trim(), email: form.email.trim() },
      })
      setSuccess(`${user.name} (${user.email}) was created as ${user.roles.join(', ')}.`)
      setForm(EMPTY_FORM)
    } catch (err) {
      setError(err.message)
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <section className="card form-card">
      <h1>Create user</h1>

      {error && <p className="alert alert-error">{error}</p>}
      {success && <p className="alert alert-success">{success}</p>}

      <form onSubmit={handleSubmit}>
        <FormField id="name" label="Full name" maxLength={100}
          value={form.name} onChange={handleChange} required />
        <FormField id="email" label="Email" type="email" maxLength={256}
          value={form.email} onChange={handleChange} required />
        <FormField id="password" label="Temporary password" type="password" autoComplete="new-password"
          minLength={8} value={form.password} onChange={handleChange} required />

        <div className="field">
          <label htmlFor="role">Role</label>
          <select id="role" name="role" value={form.role} onChange={handleChange}>
            <option value="User">User</option>
            <option value="Admin">Admin</option>
          </select>
        </div>

        <button type="submit" className="btn btn-primary" disabled={submitting}>
          {submitting ? 'Creating…' : 'Create user'}
        </button>
      </form>
    </section>
  )
}