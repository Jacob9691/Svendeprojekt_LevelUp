/**
 * Access tokenet axios sender med. Det ligger kun i hukommelsen og aldrig i localStorage, så et script på
 * siden (XSS) ikke kan læse et gemt token. Ved genindlæsning hentes et nyt med refresh-cookien.
 */
let currentToken: string | null = null

export function getAccessToken(): string | null {
  return currentToken
}

export function setAccessToken(token: string | null): void {
  currentToken = token
}
