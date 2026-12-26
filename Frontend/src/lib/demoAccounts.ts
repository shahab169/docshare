/** The accounts the API creates on its first start (`SeedUsers`). Public on purpose, so sharing can be tried right away. */
export const DEMO_PASSWORD = 'Demo-Pass-1'

export const demoAccounts = [
  { fullName: 'Ava Stone', email: 'ava@example.com' },
  { fullName: 'Ben Carter', email: 'ben@example.com' },
  { fullName: 'Chloe Reed', email: 'chloe@example.com' },
]

export const showDemoAccounts = import.meta.env.VITE_SHOW_DEMO_ACCOUNTS === 'true'
