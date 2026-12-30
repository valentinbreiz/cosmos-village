// Put in the page before anything of it: a clock one moves by hand, dice that
// can be thrown again, and how long each frame takes on the real clock.
(() => {
    const real = { now: performance.now.bind(performance), date: Date.now, frame: requestAnimationFrame.bind(window) };
    const at = { on: false, now: 0, date: 0, seed: 7 };
    performance.now = () => (at.on ? at.now : real.now());
    Date.now = () => (at.on ? at.date : real.date() + shift);
    let shift = 0, asked = new Map(), next = 1, times = null;
    Math.random = () => { at.seed = (at.seed * 16807) % 2147483647; return at.seed / 2147483647; };
    window.requestAnimationFrame = (then) => { asked.set(next, then); return next++; };
    window.cancelAnimationFrame = (id) => { asked.delete(id); };
    const turn = (stamp) => {
        if (!at.on && !bench.held) beat(stamp);
        real.frame(turn);
    };
    const beat = (stamp) => {
        const all = [...asked.values()];
        asked.clear();
        const from = real.now();
        for (const then of all) then(stamp);
        times?.push(real.now() - from);
    };
    const bench = window.bench = {
        real, at, held: false,
        /** The wall clock of the page says that from now on: the weather and the hour of the village come from it. */
        date(ms) { shift = ms - real.date(); },
        /** Stops the clock there. */
        hold(now, date, seed = 7) { Object.assign(at, { on: true, now, date, seed }); },
        /** `count` frames of `ms` each, one for each picture of the browser: how long each took. */
        async frames(count, ms = 1000 / 60, each = null) {
            times = [];
            for (let n = 0; n < count; n++) {
                await new Promise((then) => real.frame(then));
                at.now += ms; at.date += ms;
                each?.(n);
                beat(at.now);
            }
            const all = times;
            times = null;
            return all;
        },
        /** The canvas as it is, as one number and as an address. */
        async sum(canvas = document.getElementById("village-canvas")) {
            const { data } = canvas.getContext("2d").getImageData(0, 0, canvas.width, canvas.height);
            let h = 2166136261;
            for (let i = 0; i < data.length; i += 1) h = Math.imul(h ^ data[i], 16777619);
            return (h >>> 0).toString(16);
        },
    };
    real.frame(turn);
})();
