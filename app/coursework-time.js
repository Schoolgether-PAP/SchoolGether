window.courseworkTime = {
    zone: () => Intl.DateTimeFormat().resolvedOptions().timeZone || "local",
    toUtc: value => {
        // datetime-local may reach .NET with seconds added. Compare local
        // components instead of a minute-only string, without accepting offsets
        // or letting Date normalize invalid dates and missing DST clock times.
        if (typeof value !== "string") return null;
        const parts = /^(\d{4})-(\d{2})-(\d{2})T(\d{2}):(\d{2})(?::(\d{2})(?:\.(\d{1,3}))?)?$/.exec(value);
        if (!parts) return null;
        const date = new Date(value);
        if (Number.isNaN(date.getTime())) return null;
        const expected = parts.slice(1, 6).map(Number);
        expected.push(Number(parts[6] || 0), Number((parts[7] || "").padEnd(3, "0")));
        const actual = [date.getFullYear(), date.getMonth() + 1, date.getDate(), date.getHours(), date.getMinutes(), date.getSeconds(), date.getMilliseconds()];
        return actual.every((part, index) => part === expected[index]) ? date.toISOString() : null;
    },
    toLocal: value => {
        const date = new Date(value), pad = n => String(n).padStart(2, "0");
        return `${date.getFullYear()}-${pad(date.getMonth()+1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`;
    },
    display: value => new Date(value).toLocaleString()
};
