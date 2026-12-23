import { useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { apiRequest } from '../api/client'
import { useAuth } from '../auth/useAuth'
import { FormField } from '../components/FormField'
import { AuthLayout } from '../components/AuthLayout'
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
    const email = form.email.trim()

    // Step 1: create the account
    try {
      await apiRequest('/api/auth/register', {
        method: 'POST',
        body: { name: form.name.trim(), email, password: form.password },
      })
    } catch (err) {
      // Account not created: let them fix the form and try again
      setError(err.message)
      setSubmitting(false)
      return
    }

    // Step 2: log in (registration doesn't return a token)
    try {
      await login(email, form.password)
      void navigate('/', { replace: true })
    } catch {
      // The account exists now, so don't offer "Sign up" again; send them to log in instead
      void navigate('/login', {
        replace: true,
        state: { notice: 'Your account was created. Please log in.', email },
      })
    }
  }

    return (
    <AuthLayout title="Create your account" subtitle="Sign up to start organising your tasks.">
      <form onSubmit={handleSubmit}>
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
    </AuthLayout>
  )
}