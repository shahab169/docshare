# AI workflow note

## Tools I used

- **Claude (Claude Code, in the Claude desktop app)** for planning, design, code, tests, deployment files and the first draft of these notes.
- **Figma, through Claude,** for the first screens.
- No other AI tool was used.

Claude wrote most of the code. I chose the direction, tried the running app and decided what to change.

## Where AI helped most

- **Screens before code.** Claude drew the main screens in Figma, so there was a flow to look at before building.
- **Following existing patterns.** I pointed Claude at an existing application of mine and asked for the same layers, response format, validation filters, theme and components.
- **Live updates.** I asked for the tables, classes and flow diagrams first, and chose the approach before any live-update code was written.
- **Tests.** Claude wrote the automated tests along with the features.
- **Finding a fault.** When API calls began to fail, Claude read the logs and measured the machine.

## What I changed or rejected

| What came up | What I decided |
|---|---|
| Sharing by typing a full email address | I asked for a people search with pages and a Share button on each row, hidden for people who already have access |
| The search listed people as soon as the window opened | It now searches only when you type |
| Autosave made the "Save now" button show loading | Autosave now runs quietly; the button shows loading only when pressed |
| Following a document caused a visible refresh | Changes now appear in place, in the background |
| Claude first suggested that viewers get an update after each save | I wanted them to see the text while it is typed, with only the typist's browser saving |
| An admin role | The assignment doesn't ask for one, so I left it out |
| Everyone typing at once | I chose one active editor at a time |

AI was also wrong at times. When the API stopped working, Claude first blamed a missing database column. The error log showed that the database wasn't answering, and the cause was low memory on my computer. The API now retries a slow database and shows a clear message.

## How the work was checked

- **Automated tests, written and run by Claude:** all 82 backend tests passed on their last run. They cover who can open, edit and share, and what happens when two people save at once. The frontend has its own tests.
- **In the browser, by Claude:** two demo users side by side, a lost connection, each formatting option after a save and refresh, and the owner, editor and viewer roles.
- **By me, while it was being built:** I ran the app myself. I tried the share window and the live editing, and reported what didn't work: the user search returned nothing, some requests were slow or failed, and the page visibly refreshed on each save. I asked for those to be fixed, and for silent autosave, Viewer and Editor roles, and a clearer top bar. The first four changes in the table above came from that.
- **By me, on the live link:** I created a document, saved it and shared it with one person.

The tests show that the rules hold. They could not show that a refresh felt wrong or that the search was awkward. That came from using the app.
