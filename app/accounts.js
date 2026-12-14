(() => {
    const database = new Promise((resolve, reject) => {
        const request = indexedDB.open('schoolgether-accounts', 1);
        request.onupgradeneeded = () => request.result.createObjectStore('accounts', { keyPath: ['api', 'id'] });
        request.onsuccess = () => resolve(request.result);
        request.onerror = () => reject(request.error);
    });
    const channel = typeof BroadcastChannel === 'function' ? new BroadcastChannel('schoolgether-accounts') : null;
    async function transaction(mode, action) {
        const db = await database;
        return new Promise((resolve, reject) => {
            const tx = db.transaction('accounts', mode);
            let result;
            const request = action(tx.objectStore('accounts'));
            if (request) request.onsuccess = () => { result = request.result; };
            tx.oncomplete = () => resolve(result);
            tx.onerror = () => reject(tx.error);
            tx.onabort = () => reject(tx.error || new Error('Account storage aborted'));
        });
    }
    function notify(api, id, removed = false) { channel?.postMessage({ api, id, removed }); }
    const api = {
        canCoordinate() { return !!navigator.locks?.request; },
        async put(origin, account, token) {
            await transaction('readwrite', store => store.put({ api: origin, id: account.id, account, token }));
            notify(origin, account.id, token === null);
        },
        async get(origin, id) { return (await transaction('readonly', store => store.get([origin, id]))) ?? null; },
        async list(origin) {
            const all = await transaction('readonly', store => store.getAll());
            return all.filter(item => item.api === origin && item.id !== 0);
        },
        async remove(origin, id) { await transaction('readwrite', store => store.delete([origin, id])); notify(origin, id, true); },
        async active(origin) { return (await this.get(origin, 0))?.accountId ?? null; },
        async setActive(origin, id) { await transaction('readwrite', store => store.put({ api: origin, id: 0, accountId: id })); },
        async withLock(origin, id, callback) {
            if (!navigator.locks?.request) throw new Error('Account coordination unavailable');
            return navigator.locks.request(`schoolgether:${origin}:${id}`, () => callback());
        },
        async withDotNetLock(origin, id, callback) {
            return this.withLock(origin, id, () => callback.invokeMethodAsync('Run'));
        },
        subscribe(callback) {
            if (!channel) return;
            channel.onmessage = event => callback.invokeMethodAsync('AccountChanged', event.data.api, event.data.id, event.data.removed);
        }
    };
    window.schoolAccounts = api;
})();
