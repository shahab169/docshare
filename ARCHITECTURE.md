# Architecture note

Team Docs is a small document editor. A user writes a document, shares it with someone as a Viewer or an Editor, and both see changes live.

## What I prioritized

1. **The full path from writing to sharing.** Create, format, save, reopen, upload and share all work together before any extras.
2. **Access rules on the server.** Hiding a button in the browser is not protection, so the API checks every request.
3. **Not losing text.** Once two people can open the same document, silent overwriting is the biggest risk. Most of the extra effort went here.

## How it fits together

```
Browser (Vue 3, TypeScript, TipTap)
   |  HTTP: sign in, load, save, share, upload
   |  SignalR: follow a document live
.NET 9 API  (WebApi -> Infrastructure -> Application -> Core)
   |  EF Core
PostgreSQL  (Users, Documents, DocumentShares)
```

- **Core** holds the entities and the access rules. **Application** holds the use cases. **Infrastructure** holds the database, tokens and HTML cleaning. **WebApi** holds the controllers and the SignalR hub.
- For deployment, one Docker image contains both parts, and the API serves the built Vue app. Sign-in, API calls and live updates share one address. It runs on Railway, with the database on Neon.

I reused the layering, response format, validation filters, theme and shadcn-vue components from an existing application of mine. That let me put the effort into the editor, sharing and live updates.

## Key decisions

| Decision | Why | What it costs |
|---|---|---|
| One person edits at a time; others watch live | Simple to understand, and nobody's text is overwritten | Two people can't type together |
| Live text goes through SignalR; only the typist's browser saves | Viewers see typing quickly without a database write for every keystroke | Text typed since the last save is lost if the editor's browser closes suddenly |
| Every document has a version number | A save based on an old copy is refused, even if the live connection fails | The user must choose: keep their text as a copy, or load the current one |
| Content is stored as cleaned HTML | Formatting survives reopening, and scripts are removed before others see them | Images and custom styles are not kept |
| Owner, Editor and Viewer only | The assignment asks for a simple sharing model, so there is no admin role | Only the owner can share |
| PostgreSQL | It runs the same way locally and hosted, and follows the patterns I reused | Local setup needs Docker or your own PostgreSQL |

The access rules are in one file, `Backend/Core/Domain/Documents/DocumentAccess.cs`. Someone without access gets the same "doesn't exist or isn't shared with you" answer as for a document that isn't there.

## Validation, errors and tests

- Requests are validated on the server, and errors name the field they belong to. Uploads are checked for type, size and readable text.
- If the database is slow, the API retries, then asks the user to try again.
- Backend tests cover access rules, roles, uploads, live updates and conflicting saves. The integration tests use a real PostgreSQL. Frontend tests cover the editor session, dialogs, lists and sign-in.

## What I left out on purpose

- **Typing at the same time.** It needs a merging library such as Yjs, which was too large a risk for this timebox.
- **`.docx` upload.** Only `.txt` and `.md` files up to 1 MB are accepted, and the upload window says so.
- **Deleting documents, password reset and email verification.**

## Known limits

- The list of who is viewing and editing is kept in memory, so live updates work with one server. More servers would need something shared, such as Redis.
- The people search shows names and emails of all users to anyone who owns a document. A public product would limit this.
