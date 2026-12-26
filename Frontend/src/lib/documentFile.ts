export const ACCEPTED_FILES = '.txt,.md'
export const MAX_FILE_BYTES = 1024 * 1024

/** Why a file can't become a document, or null when it can. The server checks again. */
export function fileProblem(file: File | null): string | null {
  if (!file)
    return 'Choose a file to upload.'
  if (!/\.(txt|md)$/i.test(file.name))
    return `${file.name} can't be opened. Choose a .txt or .md file.`
  if (file.size === 0)
    return 'This file is empty.'
  if (file.size > MAX_FILE_BYTES)
    return 'This file is too large. The limit is 1 MB.'
  return null
}
