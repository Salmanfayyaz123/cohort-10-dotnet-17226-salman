import { useRef, useState } from 'react'
import { useAuth } from '../auth/useAuth'
import { todayValue } from '../utils/dates'

const EXPORT_FORMATS = [
  { format: 'csv', label: 'CSV' },
  { format: 'xlsx', label: 'Excel' },
  { format: 'pdf', label: 'PDF' },
]

const TEMPLATE_CSV =
  'Title,Description,Status,Priority,DueDate,Category,AssignedToEmail\n' +
  'Example task,Optional details,Pending,Medium,,Work,\n'

function downloadFile(blob, fileName) {
  const url = URL.createObjectURL(blob)
  const link = document.createElement('a')
  link.href = url
  link.download = fileName
  document.body.appendChild(link)
  link.click()
  link.remove()
  // Give the browser a moment to start the download before releasing the file
  setTimeout(() => URL.revokeObjectURL(url), 1000)
}

export function ImportExportBar({ queryString, onImported }) {
  const { authRequest } = useAuth()
  const fileInputRef = useRef(null)

  const [busy, setBusy] = useState(false)
  // { type: 'success' | 'error', text, errors? }
  const [message, setMessage] = useState(null)

  async function handleExport(format) {
    setBusy(true)
    setMessage(null)
    try {
      // Exports exactly what the list shows, with the same filters
      const params = new URLSearchParams(queryString)
      params.set('format', format)
      const blob = await authRequest(`/api/tasks/export?${params}`, { responseType: 'blob' })
      downloadFile(blob, `tasks-${todayValue()}.${format}`)
    } catch (err) {
      setMessage({ type: 'error', text: err.message })
    } finally {
      setBusy(false)
    }
  }

  async function handleFileChosen(event) {
    const file = event.target.files?.[0]
    // Reset, so choosing the same file again (after fixing it) triggers another upload
    event.target.value = ''
    if (!file) {
      return
    }

    setBusy(true)
    setMessage(null)
    try {
      const formData = new FormData()
      formData.append('file', file)
      const result = await authRequest('/api/tasks/import', { method: 'POST', body: formData })

      if (result.errors.length > 0) {
        setMessage({
          type: 'error',
          text: 'Nothing was imported. Fix these rows and import the file again:',
          errors: result.errors,
        })
      } else {
        setMessage({ type: 'success', text: `Imported ${result.importedCount} task(s).` })
        onImported()
      }
    } catch (err) {
      setMessage({ type: 'error', text: err.message })
    } finally {
      setBusy(false)
    }
  }

  function handleTemplate() {
    downloadFile(new Blob([TEMPLATE_CSV], { type: 'text/csv' }), 'tasks-template.csv')
  }

  return (
    <div className="import-export">
      <div className="actions">
        <span className="muted">Export:</span>
        {EXPORT_FORMATS.map((option) => (
          <button key={option.format} type="button" className="btn btn-secondary"
            onClick={() => handleExport(option.format)} disabled={busy}>
            {option.label}
          </button>
        ))}

        <span className="muted import-label">Import:</span>
        <button type="button" className="btn btn-secondary" onClick={() => fileInputRef.current?.click()} disabled={busy}>
          CSV or Excel file
        </button>
        <button type="button" className="btn btn-link" onClick={handleTemplate}>
          Download template
        </button>
        <input ref={fileInputRef} type="file" hidden onChange={handleFileChosen}
          accept=".csv,.xlsx,text/csv,application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" />
      </div>

      {message && (
        <div className={message.type === 'success' ? 'alert alert-success' : 'alert alert-error'}>
          <p>{message.text}</p>
          {message.errors && (
            <ul>
              {message.errors.map((error) => (
                <li key={error.row}>
                  Row {error.row}: {error.message}
                </li>
              ))}
            </ul>
          )}
        </div>
      )}
    </div>
  )
}