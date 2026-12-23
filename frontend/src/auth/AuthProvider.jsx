import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { ApiError, apiRequest } from '../api/client'
import { AuthContext } from './authContext'
import { clearSession, loadSession, saveSession } from './authStorage'

export function AuthProvider({ children }) {
  // Read once on startup, so a page refresh keeps you logged in
  const [session, setSession] = useState(loadSession)

  // Always holds the latest session, so a request that finishes late can check
  // whether the token it used is still the current one
  const sessionRef = useRef(session)

  const updateSession = useCallback((nextSession) => {
    sessionRef.current = nextSession
    if (nextSession) {
      saveSession(nextSession)
    } else {
      clearSession()
    }
    setSession(nextSession)
  }, [])

  const logout = useCallback(() => updateSession(null), [updateSession])

  const login = useCallback(
    async (email, password) => {
      const data = await apiRequest('/api/auth/login', {
        method: 'POST',
        body: { email, password },
      })

      const newSession = { token: data.token, expiresAt: data.expiresAt, user: data.user }
      updateSession(newSession)
      return newSession.user
    },
    [updateSession],
  )

  // Calls the API with the token; logs out if the token is rejected
  const authRequest = useCallback(
    async (path, options = {}) => {
      const token = session?.token

      try {
        return await apiRequest(path, { ...options, token })
      } catch (error) {
        // Ignore a 401 for an old token: the user may have logged in again meanwhile
        const isCurrentToken = sessionRef.current?.token === token
        if (error instanceof ApiError && error.status === 401 && isCurrentToken) {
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
      token: session?.token ?? null,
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