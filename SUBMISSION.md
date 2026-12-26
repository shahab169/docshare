# Submission: Team Docs

A lightweight collaborative document editor: write, share with roles, and follow changes live.

## Links

- **Live app:** https://docshare-production-359f3ac9.up.railway.app
- **Walkthrough video:** https://drive.google.com/file/d/1a_CwxPeWQ4Bft93taP0wRwprSiqxUfjn/view?usp=sharing
- **Google Drive folder:** https://drive.google.com/drive/folders/1i6BFTiReoG56okH_isoQhKF4lLyOyeCT?usp=drive_link
- **Source code:** https://github.com/shahab169/docshare

## Demo accounts

All three use the password `Demo-Pass-1`. The sign-in page also has a "Use account" button for each.

| Name | Email |
|---|---|
| Ava Stone | `ava@example.com` |
| Ben Carter | `ben@example.com` |
| Chloe Reed | `chloe@example.com` |

## Try sharing in two minutes

1. Sign in as Ava. Create a document and type something.
2. Press **Share**, search for "ben", choose a role and press **Share** next to Ben's name.
3. In a private window, sign in as Ben. Open the document from **Shared with me**.
4. Type as Ava and watch Ben's window. If Ben is an Editor, he can type about 10 seconds after Ava stops.
5. As Ava, change Ben to Viewer. Ben's window becomes read-only without a reload.

## What is included

| Item | Where |
|---|---|
| Backend: .NET 9 API and its tests | `Backend/` |
| Frontend: Vue 3 app and its tests | `Frontend/` |
| Setup and run instructions | `README.md`, `Backend/README.md`, `Frontend/README.md` |
| Architecture note | `ARCHITECTURE.md` |
| AI workflow note | `AI_WORKFLOW.md` |
| Deployment files | `Dockerfile` |
| Video link | `VIDEO_URL.txt` |
| This file | `SUBMISSION.md` |

## Run it locally

You need the .NET 9 SDK, Docker and Node 22.

In `Backend`:

```
docker compose up -d --wait
dotnet run --project WebApi
```

In `Frontend`, in a second terminal:

```
npm install
npm run dev
```

Open the address the second one prints, usually http://localhost:5173.

## What is working

- Sign-up and sign-in.
- Create, rename, edit, save and reopen documents.
- Bold, italic, underline, three heading levels, bulleted and numbered lists.
- Upload a `.txt` or `.md` file (UTF-8, up to 1 MB) as a new editable document.
- Share with another user, change their role, or remove them. Owned and shared documents have separate lists.
- Documents, formatting and sharing are stored in PostgreSQL.

Extras: live updates while someone types, a display of who is in the document, autosave, and Viewer and Editor roles.

## What is incomplete

- One person edits at a time. Others watch live and can take over when that person stops.
- `.docx` files can't be uploaded.
- Documents can't be deleted.
- There is no password reset or email verification.

## What I would build next, with 2 to 4 more hours

1. `.docx` import.
2. Deleting documents, with a confirmation.
3. Version history, so an earlier text can be restored.

After that, a larger step would be letting several people type at the same time.
