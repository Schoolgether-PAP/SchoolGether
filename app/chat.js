export function isVisible() { return document.visibilityState === "visible"; }

const pendingKey = scope => `schoolgether.chat.pending.v1:${scope}`;
// A frozen operation belongs to this tab. sessionStorage survives reload/reentry,
// while another tab cannot replace it or clear it when its own request completes.
export function loadPending(scope) { return sessionStorage.getItem(pendingKey(scope)); }
export function savePending(scope, json) { sessionStorage.setItem(pendingKey(scope), json); }
export function clearPending(scope) { sessionStorage.removeItem(pendingKey(scope)); }

// Observe only this component's list; no document-wide scroll listeners are needed.
export function watchConversationList(sentinel, receiver) {
    let stopped = false, inFlight = false;
    const root = sentinel.closest('.chat-list');
    const observer = new IntersectionObserver(entries => {
        if (entries.some(entry => entry.isIntersecting)) check();
    }, { root, rootMargin: '120px 0px' });
    function check() {
        if (stopped || inFlight || sentinel.dataset.more !== 'true' || !sentinel.isConnected) return;
        const box = sentinel.getBoundingClientRect(), bounds = root.getBoundingClientRect();
        if (!root.getClientRects().length || !sentinel.getClientRects().length || bounds.width <= 0 || bounds.height <= 0 || box.width <= 0 || box.height <= 0) return;
        if (box.top > bounds.bottom + 120 || box.bottom < bounds.top) return;
        inFlight = true;
        receiver.invokeMethodAsync('MoreConversationsVisible', Number(sentinel.dataset.generation), Number(sentinel.dataset.revision))
            .catch(() => { stopped = true; observer.disconnect(); })
            .finally(() => { inFlight = false; if (!stopped) requestAnimationFrame(check); });
    }
    observer.observe(sentinel);
    return { check, dispose() { stopped = true; observer.disconnect(); } };
}
