/** One choice of a filter. */
export interface FilterOption<V extends string = string> {
  value: V
  label: string
}

/** A filter a list offers; its value lives in the URL under `key`. */
export interface ListFilter<V extends string = string> {
  key: string
  label: string
  options: FilterOption<V>[]
  /** Several values at once instead of one. */
  multiple?: boolean
  /** A range of days, kept as "2026-12-01..2026-12-31"; `options` is then empty. */
  dateRange?: boolean
}
