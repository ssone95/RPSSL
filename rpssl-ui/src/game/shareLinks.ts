export function buildLobbyShareUrl(joinToken: string): string {
  const joinPath = `/play/join/${encodeURIComponent(joinToken)}`
  return `${window.location.origin}${joinPath}`
}
