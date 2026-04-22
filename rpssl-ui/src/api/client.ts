/**
 * Generic, transport-only HTTP client for the RPSSL API.
 *
 * - Resolves the bearer token lazily via a getter so it always picks up the
 *   currently-valid access token (e.g. after silent renew) without needing
 *   to recreate the client.
 * - Throws ApiError on non-2xx responses, with the parsed body when available.
 * - JSON in / JSON out by default; pass a non-JSON body and it forwards as-is.
 */

export type AccessTokenGetter = () => string | undefined | Promise<string | undefined>

export class ApiError extends Error {
  status: number
  body: unknown

  constructor(message: string, status: number, body: unknown) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.body = body
  }
}

export type ApiClientOptions = {
  baseUrl: string
  getAccessToken?: AccessTokenGetter
}

export type RequestOptions = {
  query?: Record<string, string | number | boolean | undefined | null>
  headers?: Record<string, string>
  signal?: AbortSignal
  /**
   * Skip the Authorization header even if a token is available.
   */
  anonymous?: boolean
}

type HttpMethod = 'GET' | 'POST' | 'PUT' | 'DELETE' | 'PATCH'

function buildUrl(baseUrl: string, path: string, query?: RequestOptions['query']) {
  const base = baseUrl.endsWith('/') ? baseUrl.slice(0, -1) : baseUrl
  const suffix = path.startsWith('/') ? path : `/${path}`
  const url = new URL(`${base}${suffix}`)
  if (query) {
    for (const [k, v] of Object.entries(query)) {
      if (v === undefined || v === null) continue
      url.searchParams.set(k, String(v))
    }
  }
  return url.toString()
}

async function parseBody(response: Response): Promise<unknown> {
  if (response.status === 204) return undefined
  const contentType = response.headers.get('content-type') ?? ''
  if (contentType.includes('application/json')) {
    try {
      return await response.json()
    } catch {
      return undefined
    }
  }
  const text = await response.text()
  return text.length > 0 ? text : undefined
}

export class ApiClient {
  private readonly baseUrl: string
  private readonly getAccessToken?: AccessTokenGetter

  constructor(options: ApiClientOptions) {
    this.baseUrl = options.baseUrl
    this.getAccessToken = options.getAccessToken
  }

  get<TResponse>(path: string, options?: RequestOptions) {
    return this.request<TResponse>('GET', path, undefined, options)
  }

  post<TResponse, TBody = unknown>(path: string, body?: TBody, options?: RequestOptions) {
    return this.request<TResponse>('POST', path, body, options)
  }

  put<TResponse, TBody = unknown>(path: string, body?: TBody, options?: RequestOptions) {
    return this.request<TResponse>('PUT', path, body, options)
  }

  patch<TResponse, TBody = unknown>(path: string, body?: TBody, options?: RequestOptions) {
    return this.request<TResponse>('PATCH', path, body, options)
  }

  delete<TResponse = void>(path: string, options?: RequestOptions) {
    return this.request<TResponse>('DELETE', path, undefined, options)
  }

  private async request<TResponse>(
    method: HttpMethod,
    path: string,
    body: unknown,
    options?: RequestOptions,
  ): Promise<TResponse> {
    const headers: Record<string, string> = {
      Accept: 'application/json',
      ...(options?.headers ?? {}),
    }

    if (!options?.anonymous && this.getAccessToken) {
      const token = await this.getAccessToken()
      if (token) headers['Authorization'] = `Bearer ${token}`
    }

    let payload: BodyInit | undefined
    if (body !== undefined && body !== null) {
      if (
        body instanceof FormData ||
        body instanceof Blob ||
        body instanceof URLSearchParams ||
        typeof body === 'string'
      ) {
        payload = body as BodyInit
      } else {
        headers['Content-Type'] = headers['Content-Type'] ?? 'application/json'
        payload = JSON.stringify(body)
      }
    }

    const response = await fetch(buildUrl(this.baseUrl, path, options?.query), {
      method,
      headers,
      body: payload,
      signal: options?.signal,
    })

    const parsed = await parseBody(response)

    if (!response.ok) {
      throw new ApiError(
        `Request failed: ${method} ${path} → ${response.status}`,
        response.status,
        parsed,
      )
    }

    return parsed as TResponse
  }
}
