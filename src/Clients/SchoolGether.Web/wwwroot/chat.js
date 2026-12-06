export function isVisible() { return document.visibilityState === "visible"; }

const pendingKey = scope => `schoolgether.chat.pending.v1:${scope}`;
// A frozen operation belongs to this tab. sessionStorage survives reload/reentry,
// while another tab cannot replace it or clear it when its own request completes.
export function loadPending(scope) { return sessionStorage.getItem(pendingKey(scope)); }
export function savePending(scope, json) { sessionStorage.setItem(pendingKey(scope), json); }
export function clearPending(scope) { sessionStorage.removeItem(pendingKey(scope)); }
