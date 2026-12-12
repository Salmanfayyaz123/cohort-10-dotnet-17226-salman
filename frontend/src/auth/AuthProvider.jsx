import { useCallback, useEffect, useMemo, useState } from 'react'
import { ApiError, apiRequest } from '../api/client'
import { AuthContext } from './authContext'
import { clearSession, loadSession, saveSession } from './authStorage'

export function AuthProvider({ children }) {
  // Read once on startup, so a page refresh keeps you logged in
  const [session, setSession] = useState(loadSession)

  const logout = useCallback(() => {
    clearSession()
    setSession(null)
  }, [])

  const login = useCallback(async (email, password) => {
    const data = await apiRequest('/api/auth/login', {
      method: 'POST',
      body: { email, password },
    })

    const newSession = { token: data.token, expiresAt: data.expiresAt, user: data.user }
    saveSession(newSession)
    setSession(newSession)
    return newSession.user
  }, [])

  // Calls the API with the token; logs out if the token is rejected
  const authRequest = useCallback(
    async (path, options = {}) => {
      try {
        return await apiRequest(path, { ...options, token: session?.token })
      } catch (error) {
        if (error instanceof ApiError && error.status === 401) {
          logout()
        }
        throw error
      }
    },
    [session, logout],
  )

  // Log out automatically when the token expires
  useEffect(() => {
    if (!session) {
      return undefined
    }

    const msUntilExpiry = new Date(session.expiresAt).getTime() - Date.now()
    const timer = setTimeout(logout, Math.max(msUntilExpiry, 0))
    return () => clearTimeout(timer)
  }, [session, logout])

  const value = useMemo(
    () => ({
      user: session?.user ?? null,
      isAuthenticated: session !== null,
      isAdmin: session?.user?.roles?.includes('Admin') ?? false,
      login,
      logout,
      authRequest,
    }),
    [session, login, logout, authRequest],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}