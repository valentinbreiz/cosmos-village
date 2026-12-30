// Put in a page before anything of it: writes down every call to every canvas,
// the pictures and what was on each canvas when it was first seen included.
// tape.begin(), tape.frame() between frames, await tape.end(): what Tape.cs reads.
(() => {
    const kinds = [CanvasRenderingContext2D, OffscreenCanvasRenderingContext2D], own = Object.getOwnPropertyDescriptor;
    // Before anything is wrapped: what reads a canvas without being written down
    const plain = new Map(kinds.map((kind) => [kind, Object.fromEntries(Object.entries(Object.getOwnPropertyDescriptors(kind.prototype)).filter(([, one]) => typeof one.value === "function").map(([name, one]) => [name, one.value]))]));
    const settings = ["fillStyle", "strokeStyle", "lineWidth", "lineJoin", "lineCap", "globalAlpha", "globalCompositeOperation", "imageSmoothingEnabled", "imageSmoothingQuality", "font", "textAlign", "textBaseline"];
    const state = { on: false, mute: false, ops: null, canvases: null, images: null, blobs: null, depth: 0 };
    const pens = new WeakMap();

    const blob = (bytes) => { state.blobs.push(bytes); return state.blobs.length - 1; };
    const canvasOf = (canvas) => {
        const known = state.canvases.get(canvas);
        if (known !== undefined) return known;
        const id = state.canvases.size;
        state.canvases.set(canvas, id);
        const pen = pens.get(canvas), all = [id, "canvas", canvas.width, canvas.height, canvas.id === "village-canvas" ? 1 : 0, -1];
        state.ops.push(all);
        if (!pen || canvas.width === 0 || canvas.height === 0) return id;
        const read = plain.get(pen.constructor), { data } = read.getImageData.call(pen, 0, 0, canvas.width, canvas.height);
        if (new Uint32Array(data.buffer).some((pixel) => pixel !== 0)) all[5] = blob(new Uint8Array(data.buffer));
        for (const name of settings) state.ops.push([id, "=" + name, pen[name]]);
        const at = read.getTransform.call(pen), dash = read.getLineDash.call(pen);
        state.ops.push([id, "setTransform", at.a, at.b, at.c, at.d, at.e, at.f]);
        if (dash.length) state.ops.push([id, "setLineDash", dash]);
        return id;
    };
    const imageOf = (image) => {
        let known = state.images.get(image);
        if (known === undefined) { known = { id: state.images.size, url: image.currentSrc || image.src, width: image.naturalWidth, height: image.naturalHeight, image }; state.images.set(image, known); }
        return known.id;
    };
    const coded = (given) => {
        if (given instanceof HTMLImageElement) return { image: imageOf(given) };
        if (given instanceof HTMLCanvasElement || given instanceof OffscreenCanvas) return { canvas: canvasOf(given) };
        if (given instanceof ImageData) return { pixels: blob(new Uint8Array(given.data)), width: given.width, height: given.height };
        return Array.isArray(given) ? given.slice() : given;
    };

    for (const kind of kinds) {
        for (const [name, one] of Object.entries(Object.getOwnPropertyDescriptors(kind.prototype))) {
            if (name !== "constructor" && typeof one.value === "function") {
                kind.prototype[name] = function (...given) {
                    const text = name === "fillText" || name === "strokeText";
                    if (state.on && !(text && state.mute) && !["getTransform", "getLineDash", "createImageData"].includes(name)) {
                        const id = canvasOf(this.canvas), all = given.map(coded);
                        state.ops.push([id, name, ...all]);
                    }
                    return text && state.mute ? undefined : one.value.apply(this, given);
                };
            } else if (one.set && settings.includes(name)) {
                Object.defineProperty(kind.prototype, name, { ...one, set(value) {
                    if (state.on) state.ops.push([canvasOf(this.canvas), "=" + name, value]);
                    one.set.call(this, value);
                } });
            }
        }
    }
    for (const kind of [HTMLCanvasElement, OffscreenCanvas]) {
        const get = kind.prototype.getContext;
        kind.prototype.getContext = function (...given) { const pen = get.apply(this, given); if (given[0] === "2d" && pen) pens.set(this, pen); return pen; };
        for (const name of ["width", "height"]) {
            const one = own(kind.prototype, name);
            Object.defineProperty(kind.prototype, name, { ...one, set(value) {
                // Before the pen is asked for, a size is the canvas's own: it is read when the canvas is first seen
                if (state.on && pens.has(this)) state.ops.push([canvasOf(this), "=" + name, value]);
                one.set.call(this, value);
            } });
        }
    }

    const text64 = (bytes) => { let all = ""; for (let i = 0; i < bytes.length; i += 32768) all += String.fromCharCode.apply(null, bytes.subarray(i, i + 32768)); return btoa(all); };
    const packed = async (bytes) => text64(new Uint8Array(await new Response(new Blob([bytes]).stream().pipeThrough(new CompressionStream("deflate"))).arrayBuffer()));
    const drawn = (image) => {
        const canvas = new OffscreenCanvas(image.naturalWidth, image.naturalHeight), pen = canvas.getContext("2d"), read = plain.get(OffscreenCanvasRenderingContext2D);
        read.drawImage.call(pen, image, 0, 0);
        return new Uint8Array(read.getImageData.call(pen, 0, 0, canvas.width, canvas.height).data.buffer);
    };

    globalThis.tape = {
        state,
        begin({ mute = false } = {}) { Object.assign(state, { on: true, mute, ops: [], canvases: new Map(), images: new Map(), blobs: [] }); },
        frame() { state.ops.push([-1, "frame"]); },
        /** Stops there. `canvas` is the one compared: its pixels, as getImageData has them, go with the tape. */
        async end(canvas) {
            state.on = false;
            const id = canvasOf(canvas), pen = pens.get(canvas), read = plain.get(pen.constructor);
            const seen = read.getImageData.call(pen, 0, 0, canvas.width, canvas.height).data, images = [], blobs = [];
            for (const { url, width, height, image } of state.images.values()) {
                let png = null;
                try { png = text64(new Uint8Array(await (await fetch(url)).arrayBuffer())); } catch { /* its address was given back: its pixels are left */ }
                images.push({ width, height, png, pixels: png ? null : await packed(drawn(image)) });
            }
            for (const bytes of state.blobs) blobs.push(await packed(bytes));
            state.mute = false;
            return JSON.stringify({ ops: state.ops, images, blobs, compared: id, width: canvas.width, height: canvas.height, seen: await packed(new Uint8Array(seen.buffer)) });
        },
    };
})();
