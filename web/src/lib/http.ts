/** GET JSON from our API (same origin, cookie auth). Throws on non-2xx with a readable message. */
export async function getJson<T>(url: string): Promise<T> {
  const response = await fetch(url)
  if (response.status === 404) throw new NotFoundError()
  if (!response.ok) throw new Error(`Request failed (${response.status}).`)
  return response.json() as Promise<T>
}

export class NotFoundError extends Error {
  constructor() {
    super('Not found.')
  }
}
