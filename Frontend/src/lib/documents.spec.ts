import { describe, expect, it } from 'vitest'
import { formatEdited } from './date'
import { fileProblem } from './documentFile'

describe('fileProblem', () => {
  it('accepts text and Markdown files', () => {
    expect(fileProblem(new File(['a'], 'notes.txt'))).toBeNull()
    expect(fileProblem(new File(['a'], 'NOTES.MD'))).toBeNull()
  })

  it('says why another file is refused', () => {
    expect(fileProblem(null)).toBe('Choose a file to upload.')
    expect(fileProblem(new File(['a'], 'budget.xlsx'))).toContain('budget.xlsx can\'t be opened')
    expect(fileProblem(new File([], 'notes.txt'))).toBe('This file is empty.')
    expect(fileProblem(new File([new Uint8Array(1024 * 1024 + 1)], 'notes.txt'))).toContain('too large')
  })
})

describe('formatEdited', () => {
  const now = new Date(2026, 11, 27, 0, 30)
  it('goes by calendar days, not 24 hours', () => {
    expect(formatEdited(new Date(2026, 11, 27, 0, 5).toISOString(), now)).toBe('Today, 00:05')
    expect(formatEdited(new Date(2026, 11, 26, 23, 50).toISOString(), now)).toBe('Yesterday, 23:50')
    expect(formatEdited(new Date(2026, 11, 3).toISOString(), now)).toBe('3 Dec 2026')
  })
})
