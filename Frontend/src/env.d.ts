/// <reference types="vite/client" />

interface ImportMetaEnv {
  /** API origin, such as https://api.example.com. Empty in development, where Vite forwards /api. */
  readonly VITE_API_BASE_URL?: string
  /** "true" lists the demo accounts on the sign-in page. */
  readonly VITE_SHOW_DEMO_ACCOUNTS?: string
}

interface ImportMeta {
  readonly env: ImportMetaEnv
}
