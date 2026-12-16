const ACCESS_TOKEN_KEY = 'ksk_access_token'

type UnauthorizedListener = () => void

let unauthorizedListener: UnauthorizedListener | null = null

export function getAccessToken(): string | null {
  try {
    return window.localStorage.getItem(ACCESS_TOKEN_KEY)
  } catch {
    return null
  }
}

export function setAccessToken(token: string): void {
  try {
    window.localStorage.setItem(ACCESS_TOKEN_KEY, token)
  } catch {
    // Ignore storage quota or private mode errors
  }
}

export function clearAccessToken(): void {
  try {
    window.localStorage.removeItem(ACCESS_TOKEN_KEY)
  } catch {
    // Ignore storage errors
  }
}

export function setUnauthorizedListener(listener: UnauthorizedListener | null): void {
  unauthorizedListener = listener
}

export function notifyUnauthorized(): void {
  clearAccessToken()
  if (unauthorizedListener) {
    unauthorizedListener()
  }
}
