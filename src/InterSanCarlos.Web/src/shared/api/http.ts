import type { ProblemDetails } from '@/shared/types/auth'

export class ApiError extends Error {
  status: number
  problem: ProblemDetails | null

  constructor(
    status: number,
    message: string,
    problem: ProblemDetails | null = null,
  ) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.problem = problem
  }
}

async function readProblem(response: Response) {
  const contentType = response.headers.get('content-type') ?? ''

  if (!contentType.includes('application/json')) {
    return null
  }

  try {
    return (await response.json()) as ProblemDetails
  } catch {
    return null
  }
}

function buildHeaders(headers?: HeadersInit) {
  const nextHeaders = new Headers(headers)
  nextHeaders.set('Accept', 'application/json')
  return nextHeaders
}

async function handleFailure(response: Response) {
  const problem = await readProblem(response)
  const message =
    problem?.detail ?? problem?.title ?? 'No fue posible completar la solicitud.'

  throw new ApiError(response.status, message, problem)
}

export async function requestJson<T>(
  input: string,
  init: RequestInit = {},
): Promise<T> {
  const response = await fetch(input, {
    ...init,
    credentials: 'include',
    headers: buildHeaders(init.headers),
  })

  if (!response.ok) {
    await handleFailure(response)
  }

  return (await response.json()) as T
}

export async function requestVoid(
  input: string,
  init: RequestInit = {},
): Promise<void> {
  const response = await fetch(input, {
    ...init,
    credentials: 'include',
    headers: buildHeaders(init.headers),
  })

  if (!response.ok) {
    await handleFailure(response)
  }
}

export async function requestBlob(
  input: string,
  init: RequestInit = {},
): Promise<{ blob: Blob; fileName: string | null }> {
  const response = await fetch(input, {
    ...init,
    credentials: 'include',
    headers: buildHeaders(init.headers),
  })

  if (!response.ok) {
    await handleFailure(response)
  }

  const disposition = response.headers.get('content-disposition') ?? ''
  const fileNameMatch = disposition.match(/filename\*?=(?:UTF-8'')?"?([^";]+)"?/i)

  return {
    blob: await response.blob(),
    fileName: fileNameMatch ? decodeURIComponent(fileNameMatch[1]) : null,
  }
}

export function getErrorMessage(error: unknown, fallback: string) {
  if (error instanceof ApiError) {
    return error.problem?.detail ?? error.problem?.title ?? error.message
  }

  if (error instanceof Error && error.message) {
    return error.message
  }

  return fallback
}
