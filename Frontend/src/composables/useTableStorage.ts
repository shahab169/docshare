import { useAuthStore } from '@/stores/auth'

/** Local-storage keys for one table's settings, kept apart for each person who signs in on this browser. */
export function useTableStorage(table: string) {
  const auth = useAuthStore()
  const prefix = `teamdocs.${auth.user?.id ?? 'guest'}.${table}`
  return (setting: string) => `${prefix}.${setting}`
}
