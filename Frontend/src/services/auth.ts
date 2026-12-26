import { api } from '@/api/http'

/** `UserDto` on the server. */
export interface User {
  id: string
  fullName: string
  email: string
}

/** `AuthResponse` on the server. */
export interface SignInResponse {
  token: string
  expiresAt: string
  user: User
}

/** POST /api/auth/login. A wrong email or password is a 401. */
export function signIn(email: string, password: string) {
  return api.post<SignInResponse>('/api/auth/login', { email: email.trim(), password })
}

/** POST /api/auth/register. Creates the account and signs in. */
export function register(fullName: string, email: string, password: string) {
  return api.post<SignInResponse>('/api/auth/register', { fullName: fullName.trim(), email: email.trim(), password })
}

/** GET /api/me: confirms the token is still valid. */
export function getCurrentUser() {
  return api.get<User>('/api/me')
}
