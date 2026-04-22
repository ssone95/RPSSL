import { ENV } from '../../env'
import type { ActiveGameDto } from './types'

type TokenProvider = () => string | undefined

let tokenProvider: TokenProvider = () => undefined

export function setAccessTokenProvider(fn: TokenProvider): void {
  tokenProvider = fn
}

export function getAccessToken(): string | undefined {
  return tokenProvider()
}

export class ApiError extends Error {
  readonly status: number
  readonly code: string | undefined
  readonly activeGame: ActiveGameDto | undefined

  constructor(
    status: number,
    code: string | undefined,
    message: string,
    activeGame?: ActiveGameDto,
  ) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.code = code
    this.activeGame = activeGame
  }
}

export class ForbiddenError extends Error {
  readonly code: string
  readonly activeGame: ActiveGameDto | undefined

  constructor(
    code: string,
    message: string,
    activeGame?: ActiveGameDto,
  ) {
    super(message)
    this.name = 'ForbiddenError'
    this.code = code
    this.activeGame = activeGame
  }
}

export class ConflictError extends Error {
  readonly code: string
  readonly activeGame: ActiveGameDto | undefined

  constructor(
    code: string,
    message: string,
    activeGame?: ActiveGameDto,
  ) {
    super(message)
    this.name = 'ConflictError'
    this.code = code
    this.activeGame = activeGame
  }
}

type TokenExpiredCallback = () => void
let onTokenExpired: TokenExpiredCallback = () => {}

export function setTokenExpiredCallback(fn: TokenExpiredCallback): void {
  onTokenExpired = fn
}

const baseUrl = ENV.API_BASE_URL

type ErrorBody = {
  error?: string
  message?: string
  activeGame?: ActiveGameDto
}

async function parseErrorBody(res: Response): Promise<ErrorBody> {
  try {
    return (await res.json()) as ErrorBody
  } catch {
    return {}
  }
}

export async function apiFetch<TResponse>(
  path: string,
  init?: RequestInit,
): Promise<TResponse> {
  const token = tokenProvider()
  const headers: Record<string, string> = {
    'Content-Type': 'application/json',
    ...(init?.headers as Record<string, string> | undefined),
  }
  if (token) {
    headers['Authorization'] = `Bearer ${token}`
  }

  const url = `${baseUrl}${path.startsWith('/') ? path : `/${path}`}`
  const res = await fetch(url, { ...init, headers })

  if (res.status === 204) return undefined as TResponse

  if (res.ok) {
    const text = await res.text()
    return (text ? JSON.parse(text) : undefined) as TResponse
  }

  const body = await parseErrorBody(res)

  if (res.status === 401) {
    onTokenExpired()
    throw new ApiError(401, body.error, body.message ?? 'Unauthorized', body.activeGame)
  }
  if (res.status === 403) {
    throw new ForbiddenError(body.error ?? 'forbidden', body.message ?? 'Forbidden', body.activeGame)
  }
  if (res.status === 409) {
    throw new ConflictError(body.error ?? 'conflict', body.message ?? 'Conflict', body.activeGame)
  }
  throw new ApiError(
    res.status,
    body.error,
    body.message ?? `Request failed: ${res.status}`,
    body.activeGame,
  )
}
