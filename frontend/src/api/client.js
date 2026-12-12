const API_URL = import.meta.env.VITE_API_URL ?? 'http://localhost:5072'

// An error from the API, with its HTTP status (401, 403, 404, ...)
export class ApiError extends Error {
  constructor(message, status) {
    super(message)
    this.name = 'ApiError'
    this.status = status
  }
}

// Turns the API's error JSON into one readable message
function getErrorMessage(data, status) {
  // Validation errors: { errors: { Password: ["..."] } }
  if (data?.errors) {
    const firstError = Object.values(data.errors).flat()[0]
    if (firstError) {
      return firstError
    }
  }

  // ProblemDetails from the global error handler, or { message } from login
  return data?.detail ?? data?.message ?? data?.title ?? `Request failed (${status})`
}

export async function apiRequest(path, { method = 'GET', body, token } = {}) {
  const headers = { Accept: 'application/json' }

  if (body !== undefined) {
    headers['Content-Type'] = 'application/json'
  }

  if (token) {
    headers.Authorization = `Bearer ${token}`
  }

  const response = await fetch(`${API_URL}${path}`, {
    method,
    headers,
    body: body === undefined ? undefined : JSON.stringify(body),
  })

  // 204 No Content (e.g. delete) has no body
  const isJson = response.headers.get('content-type')?.includes('json')
  const data = isJson ? await response.json() : null

  if (!response.ok) {
    throw new ApiError(getErrorMessage(data, response.status), response.status)
  }

  return data
}