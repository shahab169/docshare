import { mount } from '@vue/test-utils'
import { expect, it } from 'vitest'
import PeopleHere from './PeopleHere.vue'

const person = (userId: string, fullName: string) => ({ connectionId: userId, userId, fullName })

it('puts whoever is editing first, gives everyone their own colour, and counts the rest', () => {
  const view = mount(PeopleHere, { props: {
    people: [person('a', 'Ava Stone'), person('b', 'Ben Carter'), person('g', 'Gus Hill'), person('d', 'Dana Lee'), person('e', 'Eli Park')],
    editorId: 'e',
    ownerId: 'a',
  } })
  const rows = view.findAll('li')
  expect(rows.map(row => row.find('.sr-only').exists() ? row.find('.sr-only').text() : row.text()))
    .toEqual(['Eli Park · Editing now', 'Ava Stone · Owner · Here now', 'Ben Carter · Here now', '+2'])
  expect(view.findAll('[data-test="editing-dot"]')).toHaveLength(1)
  const colors = view.findAll('[style*="background"]').map(item => item.attributes('style'))
  expect(new Set(colors).size).toBe(3)
})
