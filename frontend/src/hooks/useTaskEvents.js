import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr'
import { useEffect, useRef } from 'react'
import { API_URL } from '../api/client'
import { useAuth } from '../auth/useAuth'

// Calls onTaskChanged({ type, taskId }) whenever the server says a task you can see has changed.
// The page keeps working without it if the live connection can't be made.
export function useTaskEvents(onTaskChanged) {
  const { token } = useAuth()

  // Always call the latest handler without reconnecting each time the page re-renders
  const handlerRef = useRef(onTaskChanged)
  useEffect(() => {
    handlerRef.current = onTaskChanged
  }, [onTaskChanged])

  useEffect(() => {
    if (!token) {
      return undefined
    }

    const connection = new HubConnectionBuilder()
      .withUrl(`${API_URL}/hubs/tasks`, { accessTokenFactory: () => token })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build()

    connection.on('TaskChanged', (change) => handlerRef.current(change))

    connection.start().catch(() => {
      // API offline, or the page was left while connecting: live updates are simply skipped
    })

    return () => {
      void connection.stop()
    }
  }, [token])
}