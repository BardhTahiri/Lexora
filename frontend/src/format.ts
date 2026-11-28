import type { Matter } from './api'

export const statusLabels: Record<Matter['status'], string> = {
  open: 'Open', inReview: 'In review', closed: 'Closed',
}

export function formatDate(value: string, options: Intl.DateTimeFormatOptions) {
  return new Intl.DateTimeFormat('en-GB', { ...options, timeZone: 'UTC' }).format(new Date(value))
}

export function dueLabel(value: string, today: string) {
  const days = Math.round((Date.parse(value) - Date.parse(today)) / 86_400_000)
  if (days === 0) return 'Today'
  if (days === 1) return 'Tomorrow'
  return `In ${days} days`
}
