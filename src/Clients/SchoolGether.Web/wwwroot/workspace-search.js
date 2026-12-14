// Keep native editing keys intact while the combobox owns suggestion navigation.
const listeners = new WeakMap();
export function attach(input) {
    detach(input);
    const handler = event => {
        if (event.isComposing) { event.stopPropagation(); return; }
        if (event.altKey || event.ctrlKey || event.metaKey) return;
        if (event.key === "ArrowDown" || event.key === "ArrowUp" || event.key === "Enter" ||
            (event.key === "Escape" && input.getAttribute("aria-expanded") === "true")) {
            event.preventDefault();
        }
    };
    input.addEventListener("keydown", handler);
    listeners.set(input, handler);
}
export function detach(input) {
    const handler = listeners.get(input);
    if (handler) input.removeEventListener("keydown", handler);
    listeners.delete(input);
}
