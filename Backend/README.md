# DocShare API

The backend of a small collaborative document editor: ASP.NET Core 9, EF Core and PostgreSQL.

## Run it

You need the .NET 9 SDK and Docker. From this folder:

```
docker compose up -d --wait
dotnet run --project WebApi
```

The API is on http://localhost:5230, and its interactive documentation on http://localhost:5230/scalar.
The first start creates the tables and three demo accounts, all with the password `Demo-Pass-1`:
`ava@example.com`, `ben@example.com` and `chloe@example.com`.

To use another PostgreSQL, set `ConnectionStrings__DefaultConnection`. Outside Development, also set `Jwt__Key`
(at least 32 characters) and `CorsOrigins__0` (the front end's address). Demo accounts are created from `SeedUsers`.

## Test it

```
dotnet test DocShare.slnx
```

The integration tests start their own PostgreSQL in Docker.

## Endpoints

Send the token from sign-in as `Authorization: Bearer <token>`.

| Method and path | What it does |
|---|---|
| `POST /api/auth/register` | Signs up and signs in: `fullName`, `email`, `password` |
| `POST /api/auth/login` | Signs in: `email`, `password` |
| `GET /api/me` | The signed-in user |
| `POST /api/documents/list` | My documents. Optional: `searchTerm`, `sortBy` (`title`, `createdAt`), `sortMode`, `pageNumber`, `pageSize` |
| `POST /api/documents/shared/list` | Shared with me. Same options |
| `POST /api/documents` | Creates a document. Optional: `title`, `content` |
| `GET /api/documents/{id}` | Opens a document. `access` is `Owner`, `Edit` or `View`; `version` goes up with every save or rename |
| `PUT /api/documents/{id}` | Saves `title` and `content`. Optional: `baseVersion`, the `version` the changes were made to |
| `PUT /api/documents/{id}/title` | Renames: `title` |
| `POST /api/documents/upload` | Turns a `.txt` or `.md` file into a document: form field `file`, UTF-8, up to 1 MB |
| `GET /api/documents/{id}/shares` | Who has access (owner only) |
| `POST /api/documents/{id}/shares/lookup` | Lists and searches the people to share with (owner only). See [User search](#user-search) |
| `POST /api/documents/{id}/shares` | Shares with `email` (owner only). Optional: `permission`, `Edit` unless given. See [Roles](#roles) |
| `PUT /api/documents/{id}/shares/{userId}` | Changes someone's `permission` (owner only) |
| `DELETE /api/documents/{id}/shares/{userId}` | Removes someone's access (owner only) |

Every answer has the same shape: `{ "data": …, "success": true, "errors": [] }`. A validation error names its field in `key`.

`content` is HTML. Paragraphs, line breaks, headings, bold, italic, underline, strikethrough, lists, quotes, code, rules
and links are kept. Everything else, such as scripts, images and styles, is removed.

A save or rename is refused with 409 while someone else is editing the document, and a save also when `baseVersion` is no
longer the current version. Without `baseVersion` that second check is skipped, so an editor should always send it.

## Roles

| Role | In the API | Can |
|---|---|---|
| Owner | `access: "Owner"` | Everything, and only they manage sharing |
| Editor | `Edit` | Open, follow live, edit and rename |
| Viewer | `View` | Open and follow live. Saving, renaming and `StartEditing` are refused |

- Choose the role when sharing: `POST /api/documents/{id}/shares` with `{ "email": "ben@example.com", "permission": "View" }`.
- Change it later: `PUT /api/documents/{id}/shares/{userId}` with `{ "permission": "Edit" }`. There it is required.
- Both return everyone who has access: `[{ "user": { "id", "fullName", "email" }, "permission": "View", "sharedAt" }]`.
- Someone who is refused gets 403. The signed-in user's own role is `access` in the document.
- A change reaches an open document at once, as the `AccessChanged` event. An editor who is made a viewer loses their turn
  straight away, and what they typed since the last save.

## User search

The list of people in the share window. Only the document's owner can use it.

`POST /api/documents/{id}/shares/lookup` with `{ "searchTerm": "ben", "pageNumber": 1, "pageSize": 10 }`. Every field is
optional. `data` is a page, as in the document lists, sorted by name:

```json
{
  "items": [{ "id": "58164a62-…", "fullName": "Ben Carter", "email": "ben@example.com", "hasAccess": false }, { "id": "708a21c1-…", "fullName": "Benny Hill", "email": "benny@example.com", "hasAccess": true, "permission": "View" }],
  "totalItems": 2, "pageNumber": 1, "pageSize": 10, "totalPages": 1
}
```

- Without a `searchTerm` it lists everyone. With one, it matches any part of a name or email, ignoring case.
- The owner is left out. People who already have access stay in the list with `hasAccess: true` and their `permission`: hide their Share button.
- `pageSize` is 10 unless given, and at most 100. Go back to page 1 when the search text changes.
- To share, send the person's `email` and a `permission` to `POST /api/documents/{id}/shares`. It returns everyone who now has access.
- Wait about 300 ms after the last keystroke before calling it, and ignore an answer that arrives after a newer one.

## Live updates

One person edits at a time; everyone else who has the document open sees the text change as it is typed. The text goes
through the SignalR hub at `/documentHub` and isn't stored. Only the editor's browser saves, with `PUT /api/documents/{id}`.

```ts
new HubConnectionBuilder()
  .withUrl(`${apiUrl}/documentHub`, { accessTokenFactory: () => token, withCredentials: false })
  .withAutomaticReconnect()
  .build()
```

Hub methods. A refused call fails with a message that can be shown to the user.

| Call | What it does |
|---|---|
| `JoinDocument(documentId)` | Starts following. Returns `connectionId`, `document` (as from `GET`, with text that isn't saved yet), `editor`, `viewers`, `sequence` |
| `StartEditing(documentId, version)` | Call at the first keystroke. Returns `started`, `editor`, `version`. Not started with an `editor`: they are editing. Not started without one: reload, your copy is outdated |
| `SendChange(documentId, { title, content })` | Shows the whole text to the others. Only for the editor; about every 200 ms while typing |
| `StopEditing(documentId)` | Lets others edit. Save first: what isn't saved is dropped |
| `LeaveDocument(documentId)` | Stops following. Closing the connection does the same |

Events. `editor` and `viewers` are `{ connectionId, userId, fullName }`.

| Event | Payload | What to do |
|---|---|---|
| `ViewersChanged` | `documentId`, `viewers` | Show who is here. Two tabs of one person are two viewers |
| `EditorChanged` | `documentId`, `editor`, `sequence` | Read-only unless `editor` is null or has your `connectionId`. When it becomes null, go back to the text of the last `DocumentSaved`, or load it with `GET` if none arrived |
| `ContentChanged` | `documentId`, `title`, `content`, `editor`, `sequence` | Show the text, without triggering a save |
| `DocumentSaved` | `documentId`, `title`, `content`, `version`, `updatedAt` | Keep the highest `version`. If nobody is editing, show this `title` and `content` in place; there is no need to load the document again |
| `AccessChanged` | `documentId`, `access` | Your role is now `Edit` or `View`. For `View`, stop editing and don't save; `EditorChanged` follows if you were the editor |
| `AccessRemoved` | `documentId` | Close the document |

- Register the event handlers before joining, and hold events until `JoinDocument` answers. Then skip any `EditorChanged`
  or `ContentChanged` whose `sequence` isn't above the last one seen.
- After a reconnect, call `JoinDocument` again: it is a new connection with a new `connectionId`. An editor then calls
  `StartEditing` again and saves. The same person may move their editing to a new connection or another tab.
- Suggested timing: save 1 second after typing pauses and at least every 5 seconds while it goes on, and stop editing
  after 10 seconds without typing.

## Structure

References only point inward: `WebApi` → `Infrastructure` → `Application` → `Core`.

- `Core`: entities and the access rules (`Domain/Documents/DocumentAccess.cs`).
- `Application`: use cases, DTOs, validators, and the interfaces for everything outside it.
- `Infrastructure`: PostgreSQL, tokens, HTML cleaning and Markdown.
- `WebApi`: controllers, the SignalR hub (`Hubs`), the validation and response filters, and the error and sign-in middleware.

## Known limits

- Anyone who signs up can see the names and emails of all users when they share a document. A public product would limit this.
- One person edits a document at a time. Typing together would need a merging library such as Yjs.
- Who is viewing and editing is kept in memory, so live updates work with one running server. Several would need Redis.
- An editor who loses their connection without closing it keeps the document for up to about 30 seconds.
- Only the owner can share a document with others.
- Documents can't be deleted yet.
