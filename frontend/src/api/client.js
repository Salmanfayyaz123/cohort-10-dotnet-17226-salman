export const API_URL = import.meta.env.VITE_API_URL ?? 'http://localhost:5072'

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
  if (data?.errors && !Array.isArray(data.errors)) {
    const firstError = Object.values(data.errors).flat()[0]
    if (firstError) {
      return firstError
    }
  }

  // ProblemDetails from the global error handler, or { message } from login
  return data?.detail ?? data?.message ?? data?.title ?? `Request failed (${status})`
}

// responseType: 'json' (default) or 'blob' (file downloads).
// body: a plain object is sent as JSON; FormData is sent as-is (file uploads).
export async function apiRequest(path, { method = 'GET', body, token, responseType = 'json' } = {}) {
  const isFormData = body instanceof FormData
  const headers = { Accept: responseType === 'blob' ? '*/*' : 'application/json' }

  if (body !== undefined && !isFormData) {
    headers['Content-Type'] = 'application/json'
  }

  if (token) {
    headers.Authorization = `Bearer ${token}`
  }

  const response = await fetch(`${API_URL}${path}`, {
    method,
    headers,
    body: body === undefined || isFormData ? body : JSON.stringify(body),
  })

  const isJson = response.headers.get('content-type')?.includes('json')

  if (!response.ok) {
    const errorData = isJson ? await response.json() : null
    throw new ApiError(getErrorMessage(errorData, response.status), response.status)
  }

  if (responseType === 'blob') {
    return response.blob()
  }

  // 204 No Content (e.g. delete) has no body
  return isJson ? response.json() : null
}