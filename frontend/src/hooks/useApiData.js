import { useCallback, useEffect, useState } from 'react'
import { useAuth } from '../auth/useAuth'

// Loads JSON from the API with the user's token.
// Pass null as the path to skip loading (e.g. the user list for non-admins).
export function useApiData(path) {
  const { authRequest } = useAuth()
  const [version, setVersion] = useState(0)
  const [result, setResult] = useState({ key: null, data: null, error: '' })

  const key = path ? `${path}#${version}` : null

  useEffect(() => {
    if (!path) {
      return undefined
    }

    // Ignore the answer if the page changed before it arrived
    let ignore = false
    const requestKey = `${path}#${version}`

    authRequest(path)
      .then((data) => {
        if (!ignore) {
          setResult({ key: requestKey, data, error: '' })
        }
      })
      .catch((error) => {
        if (!ignore) {
          setResult({ key: requestKey, data: null, error: error.message })
        }
      })

    return () => {
      ignore = true
    }
  }, [authRequest, path, version])

  const reload = useCallback(() => setVersion((current) => current + 1), [])

  return {
    data: result.data,
    error: result.error,
    loading: key !== null && result.key !== key,
    reload,
  }
}