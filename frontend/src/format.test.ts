import { describe, expect, it } from 'vitest'
import { dueLabel, formatDate } from './format'

describe('matter calendar', () => {
  it.each([['2026-12-31', 'Today'], ['2027-01-01', 'Tomorrow'], ['2027-01-06', 'In 6 days']])(
    'presents %s relative to the server date', (deadline, label) => expect(dueLabel(deadline, '2026-12-31')).toBe(label))
  it('keeps the calendar date in UTC', () => {
    expect(formatDate('2026-12-01', { day: 'numeric', month: 'short' })).toBe('1 Dec')
  })
})
