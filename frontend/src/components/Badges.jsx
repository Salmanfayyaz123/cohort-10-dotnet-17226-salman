import { statusLabel } from '../constants/tasks'

export function StatusBadge({ status }) {
  return <span className={`pill pill-status-${status.toLowerCase()}`}>{statusLabel(status)}</span>
}

export function PriorityBadge({ priority }) {
  return <span className={`pill pill-priority-${priority.toLowerCase()}`}>{priority}</span>
}