import { useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { apiRequest } from '../api/client'
import { useAuth } from '../auth/useAuth'
import { FormField } from '../components/FormField'

const PASSWORD_HINT = 'At least 8 characters, with upper and lower case letters, a number and a symbol.'

export function RegisterPage() {
  const { login } = useAuth()
  const navigate = useNavigate()

  const [form, setForm] = useState({ name: '', email: '', password: '', confirmPassword: '' })
  const [error, setError] = useState('')
  const [submitting, setSubmitting] = useState(false)

  function handleChange(event) {
    const { name, value } = event.target
    setForm((previous) => ({ ...previous, [name]: value }))
  }

  async function handleSubmit(event) {
    event.preventDefault()
    setError('')

    if (form.password !== form.confirmPassword) {
      setError('Passwords do not match.')
      return
    }

    setSubmitting(true)
    try {
      const email = form.email.trim()
      await apiRequest('/api/auth/register', {
        method: 'POST',
        body: { name: form.name.trim(), email, password: form.password },
      })

      // Registration doesn't return a token, so log in straight away
      await login(email, form.password)
      navigate('/', { replace: true })
    } catch (err) {
      setError(err.message)
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <div className="auth-page">
      <form className="card auth-card" onSubmit={handleSubmit}>
        <h1>Sign up</h1>

        {error && <p className="alert alert-error">{error}</p>}

        <FormField id="name" label="Full name" autoComplete="name" maxLength={100}
          value={form.name} onChange={handleChange} required />
        <FormField id="email" label="Email" type="email" autoComplete="email" maxLength={256}
          value={form.email} onChange={handleChange} required />
        <FormField id="password" label="Password" type="password" autoComplete="new-password" minLength={8}
          hint={PASSWORD_HINT} value={form.password} onChange={handleChange} required />
        <FormField id="confirmPassword" label="Confirm password" type="password" autoComplete="new-password"
          value={form.confirmPassword} onChange={handleChange} required />

        <button type="submit" className="btn btn-primary" disabled={submitting}>
          {submitting ? 'Creating account…' : 'Sign up'}
        </button>

        <p className="auth-switch">
          Already have an account? <Link to="/login">Log in</Link>
        </p>
      </form>
    </div>
  )
}