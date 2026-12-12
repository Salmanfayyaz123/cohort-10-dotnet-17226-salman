const STORAGE_KEY = 'taskmanager.session'

// Returns the saved session, or null if there is none or the token has expired
export function loadSession() {
  try {
    const saved = localStorage.getItem(STORAGE_KEY)
    if (!saved) {
      return null
    }

    const session = JSON.parse(saved)
    if (!session?.token || new Date(session.expiresAt) <= new Date()) {
      localStorage.removeItem(STORAGE_KEY)
      return null
    }

    return session
  } catch {
    // Storage blocked or corrupted: just start logged out
    return null
  }
}

export function saveSession(session) {
  localStorage.setItem(STORAGE_KEY, JSON.stringify(session))
}

export function clearSession() {
  localStorage.removeItem(STORAGE_KEY)
}