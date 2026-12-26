# Team Docs front end

The web app of a small collaborative document editor: Vue 3, TypeScript, Tailwind, shadcn-vue and TipTap.

## Run it

You need Node 22, and the API running on http://localhost:5230 (see `../Backend/README.md`). From this folder:

```
npm install
npm run dev
```

Open the address it prints, usually http://localhost:5173. The sign-in page lists three demo accounts. To see sharing
from both sides, sign in as a second account in a private window.

If the API runs somewhere else, set `VITE_API_PROXY_TARGET` in a `.env.local` file.

## Check it

```
npm run type-check
npm test
```

## Build it

```
npm run build
```

This writes `dist`, a static site. Set these when building:

| Variable | What it does |
|---|---|
| `VITE_API_BASE_URL` | The API's address, such as `https://api.example.com`. The API must list this site in `CorsOrigins`. |
| `VITE_SHOW_DEMO_ACCOUNTS` | `true` lists the demo accounts on the sign-in page. The API must have them in `SeedUsers`. |

The host must answer every path with `index.html`, because the app has its own addresses such as `/documents/shared`.

## Editing together

One person edits a document at a time. Everyone else who has it open sees the text change as it is typed, and who is
editing. The first keystroke claims the document. Ten seconds without typing lets someone else edit.

- Only the person typing saves, in the background: one second after a pause, and at least every five seconds while typing
  goes on. Ctrl+S and the Save now button save at once.
- Changes by others replace only the text that differs, so the reader's selection and scroll position stay. The document
  lists refresh quietly every 15 seconds and when the user comes back to the tab.
- Without the live connection the editor still works. Each save tells the API which version it is based on, so it never
  overwrites newer changes.
- When someone else was first, nothing typed is lost: the page offers to keep it as a copy or to show the current text.

`views/documents/useDocumentSession.ts` holds these rules, and `services/liveDocument.ts` the SignalR connection. In
production the browser also connects to `/documentHub` at `VITE_API_BASE_URL`, so the API's host must allow WebSockets
or long requests.

## Sharing

The owner finds people by name or email in the share window and gives each a role: an Editor can change the document, a
Viewer only reads it and follows changes live. The owner can change a role or remove someone later, also while they have
the document open. The owner of a document never changes.

## Structure

- `api`: the one HTTP client. It adds the token, unwraps `{ data, success, errors }` and turns failures into `ApiError`.
- `services`: one function per endpoint. `stores/auth.ts` holds the session.
- `layouts`: `AuthLayout` for signed-out pages, `AppLayout` for the sidebar and top bar.
- `components/ui`: shadcn-vue. The other `components` folders hold shared pieces built on it.
- `views`: the pages.

## Known limits

- Uploads are `.txt` and `.md` files up to 1 MB.
- Two people can't type in the same document at once.
- A new document is saved for the first time after its first change.
