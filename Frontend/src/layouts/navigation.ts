import type { Component } from 'vue'
import { FileText, Users } from '@lucide/vue'

export interface NavItem {
  label: string
  to: string
  icon: Component
}

export interface NavGroup {
  title?: string
  items: NavItem[]
}

/** The sidebar. */
export const navigation: NavGroup[] = [
  {
    title: 'Documents',
    items: [
      { label: 'My documents', to: '/documents', icon: FileText },
      { label: 'Shared with me', to: '/documents/shared', icon: Users },
    ],
  },
]
