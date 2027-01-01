// In the page: the small drawings. Each says how far apart the two may be (`most`, in levels of 255, and the
// share of pixels over 8) and why; without that, one level: the rounding of a product by an alpha.
(() => {
    const all = [], W = 120, H = 90;
    const draw = (name, does, allow = null, width = W, height = H) => all.push({ name, does, allow, width, height });
    const rim = (over8 = 0.03, most = 72) => ({ most, over8, why: "a rim that fades by its distance, not by its area; Skia rounds single pixels of it by up to 65 of 255" });
    const row = (over8 = 0.01, most = 60) => ({ most, over8, why: "the area of a slope, exact here to a sixteenth: Skia rounds single pixels of it" });
    const letters = (over8 = 0.02, most = 130) => ({ most, over8, why: "letters: FreeType's hinting done again, simpler, so that a curve may be bent otherwise" });
    const bilinear = (most = 4) => ({ most, over8: 0, why: "smoothing: the GPU has 256 steps between two pixels, Skia sixteen" });

    const surface = (width, height, does) => { const c = new OffscreenCanvas(width, height), x = c.getContext("2d"); does?.(x); return c; };
    let dice = 1;
    const chance = () => (dice = (dice * 16807) % 2147483647) / 2147483647;
    const pick = (list) => list[Math.floor(chance() * list.length)];
    const colour = (alpha = 1) => `rgba(${Math.floor(chance() * 256)}, ${Math.floor(chance() * 256)}, ${Math.floor(chance() * 256)}, ${alpha})`;
    /** Artwork: pixels of many colours, some see-through, some half. */
    const paint = (x, width, height, seed = 5) => { dice = seed; for (let j = 0; j < height; j++) for (let i = 0; i < width; i++) { const one = chance(); if (one < 0.2) continue; x.fillStyle = colour(one < 0.35 ? 0.5 : 1); x.fillRect(i, j, 1, 1); } };
    const smooth = (x, width, height) => { for (let j = 0; j < height; j++) for (let i = 0; i < width; i++) { x.fillStyle = `rgb(${Math.floor(128 + 127 * Math.sin(i / 5 + j / 9))}, ${Math.floor(255 * i / width)}, ${Math.floor(128 + 127 * Math.cos(j / 4))})`; x.fillRect(i, j, 1, 1); } };
    const image = async (width, height, does) => { const c = document.createElement("canvas"); c.width = width; c.height = height; does(c.getContext("2d")); const one = new Image(); one.src = URL.createObjectURL(await new Promise((ok) => c.toBlob(ok))); await one.decode(); return one; };
    const ground = (x) => { x.fillStyle = "#3a6b52"; x.fillRect(0, 0, W, H); x.fillStyle = "#c08a40"; x.fillRect(20, 10, 60, 50); x.fillStyle = "#e8e4f0"; x.fillRect(50, 40, 50, 40); };
    const made = {};
    const ready = async () => { made.art ??= await image(32, 24, (x) => paint(x, 32, 24)); made.solid ??= await image(40, 30, (x) => smooth(x, 40, 30)); made.photo ??= await image(300, 200, (x) => smooth(x, 300, 200)); made.wide ??= await image(2600, 40, (x) => smooth(x, 2600, 40)); };

    // --- rectangles ---
    draw("rect, whole pixels", (x) => { x.fillStyle = "#336699"; x.fillRect(10, 10, 50, 30); x.fillStyle = "#abc"; x.fillRect(40, 20, 60, 60); });
    draw("rect, alpha", (x) => { ground(x); x.fillStyle = "rgba(200, 40, 90, 0.4)"; x.fillRect(5, 5, 70, 60); x.globalAlpha = 0.33; x.fillStyle = "#10ff80"; x.fillRect(30, 30, 80, 50); });
    draw("rect, alpha on nothing", (x) => { x.fillStyle = "rgba(200, 40, 90, 0.4)"; x.fillRect(5, 5, 70, 60); x.globalAlpha = 0.33; x.fillStyle = "#10ff80"; x.fillRect(30, 30, 80, 50); });
    draw("rect, colours", (x) => { ["#f80", "#ff8800", "#ff880080", "#f808", "rgb(1, 2, 3)", "rgba(10,20,30,0.65)", "rgba(10 20 30 / 65%)", "hsl(200, 60%, 40%)", "hsla(20, 100%, 50%, 0.5)", "transparent", "white", "Red", "no colour", "rgb(300, -5, 12.6)", "rgb(10%, 50%, 90%)", "hsl(-40, 30%, 80%)"].forEach((one, n) => { x.fillStyle = "#123456"; x.fillStyle = one; x.fillRect((n % 8) * 14, Math.floor(n / 8) * 20, 12, 18); }); });
    draw("rect, between pixels", (x) => { x.fillStyle = "#fff"; x.fillRect(10.3, 10.6, 20.5, 15.25); x.fillRect(50.5, 20.5, 0.4, 20); x.fillRect(60, 20, 20, 0.3); x.fillRect(90.7, 50.1, 0.6, 0.7); }, { most: 2, over8: 0, why: "Skia counts in 256ths, and rounds twice" });
    draw("rain: many alike between pixels", (x) => { ground(x); dice = 3; for (let n = 0; n < 200; n++) { x.fillStyle = `rgba(206, 226, 244, ${(0.2 + chance() * 0.6).toFixed(2)})`; x.fillRect(Math.floor(chance() * 40) * 2.6 - 0.4, Math.floor(chance() * 30) * 2.6 - 0.2, 2.6, n % 5 ? 2.6 : 7.8); } }, { most: 6, over8: 0, why: "up to seven rectangles over one another, a rounding each" });
    draw("rect, turned over and scaled", (x) => { x.translate(60, 40); x.scale(-1.5, 2); x.fillStyle = "#48c"; x.fillRect(-10, -10, 30, 15); x.fillStyle = "#c84"; x.fillRect(0, 0, -15, 12); });
    draw("rect, rotated", (x) => { x.translate(60, 45); x.rotate(0.4); x.fillStyle = "#fff"; x.fillRect(-30, -20, 60, 40); }, rim(0.03, 40));
    draw("clearRect", (x) => { ground(x); x.clearRect(30, 20, 40, 40); x.clearRect(75.5, 10.25, 20, 20); });
    draw("clearRect under a transform", (x) => { ground(x); x.translate(10, 10); x.scale(2, 2); x.clearRect(5, 5, 20, 10); });
    draw("strokeRect", (x) => { x.strokeStyle = "#fff"; x.strokeRect(10, 10, 30, 20); x.lineWidth = 2; x.strokeRect(50, 10, 30, 20); x.lineWidth = 1.5; x.strokeRect(10.2, 40.4, 41.6, 29.12); x.lineWidth = 7; x.strokeRect(70, 50, 30, 20); x.lineWidth = 9; x.strokeRect(95, 15, 5, 6); });
    draw("strokeRect, alpha, round corners", (x) => { ground(x); x.strokeStyle = "rgba(255, 255, 255, 0.5)"; x.lineWidth = 8; x.lineJoin = "round"; x.strokeRect(20, 20, 70, 50); }, rim(0.03, 24));
    draw("strokeRect, dashed", (x) => { x.strokeStyle = "#5d8f4c"; x.lineWidth = 1.5; x.setLineDash([8, 6]); x.strokeRect(10.8, 9.4, 80.4, 58.24); x.setLineDash([]); x.strokeRect(2, 2, 110, 80); }, { most: 60, over8: 0.001, why: "where a dash turns a corner" });
    draw("strokeRect, dashed, thick", (x) => { x.strokeStyle = "rgba(255, 200, 90, 0.6)"; x.lineWidth = 4; x.setLineDash([7, 5]); x.strokeRect(20, 20, 70, 50); }, { most: 3, over8: 0, why: "two roundings" });
    // Larger than what one sees, as the line around a map: the dashes one does see are where they would be
    draw("strokeRect, dashed, most of it out of sight", (x) => { x.strokeStyle = "rgba(119, 239, 187, 0.8)"; x.lineWidth = 2; x.setLineDash([7, 5]); x.strokeRect(-1003, 11, 3520, 60); x.strokeRect(17, -640, 61, 1312); }, { most: 3, over8: 0, why: "two roundings" });
    draw("lines, dashed, most of them out of sight", (x) => { x.strokeStyle = "#fff"; x.lineWidth = 3; x.setLineDash([9, 4, 6]); x.beginPath(); x.moveTo(-900, -500); x.lineTo(700, 420); x.lineTo(-1500, 60); x.stroke(); }, rim(0.04, 90));

    // --- blends, a rectangle and a picture each, on a ground that is opaque on the left only ---
    for (const way of ["source-over", "lighter", "multiply", "screen", "lighten", "source-in", "source-out", "source-atop", "destination-over", "destination-in", "destination-out", "destination-atop", "xor", "copy"]) {
        const two = { most: 2, over8: 0, why: "two roundings under alpha" };
        const half = (x) => { x.fillStyle = "#3a6b52"; x.fillRect(0, 0, 60, H); x.fillStyle = "rgba(200, 120, 220, 0.6)"; x.fillRect(40, 20, 60, 40); };
        draw(`blend ${way}, a colour`, (x) => { half(x); x.globalCompositeOperation = way; x.fillStyle = "#d0a040"; x.fillRect(30, 10, 50, 60); }, way === "lighten" ? { most: 30, over8: 0.08, why: "a maximum is exact over what is opaque or empty, not over what is half there" } : two);
        draw(`blend ${way}, alpha`, (x) => { half(x); x.globalCompositeOperation = way; x.globalAlpha = 0.6; x.fillStyle = "#d0a040"; x.fillRect(30, 10, 50, 60); }, way === "lighten" ? { most: 20, over8: 0.08, why: "exact over what is opaque or empty, not over what is half there" } : two);
        draw(`blend ${way}, a picture`, (x) => { half(x); x.globalCompositeOperation = way; x.imageSmoothingEnabled = false; x.drawImage(made.art, 30, 10, 64, 48); }, way === "lighten" ? { most: 64, over8: 0.12, why: "exact over what is opaque or empty, not over what is half there" } : two);
    }
    draw("lighten over what is opaque", (x) => { ground(x); x.globalCompositeOperation = "lighten"; x.fillStyle = "#907fd0"; x.fillRect(5, 5, 60, 50); x.fillStyle = "#ffffff"; x.globalAlpha = 0.4; x.fillRect(40, 30, 40, 40); x.globalAlpha = 0.7; x.fillStyle = "#808080"; x.fillRect(10, 40, 100, 40); }, { most: 2, over8: 0, why: "three steps, a rounding each" });
    draw("lighten, pictures over one another", (x) => { ground(x); const own = surface(20, 20, (o) => { o.fillStyle = "rgb(97, 110, 178)"; o.fillRect(0, 0, 20, 20); o.fillStyle = "rgb(240, 240, 255)"; o.fillRect(6, 6, 8, 8); }); x.globalCompositeOperation = "lighten"; x.globalAlpha = 0.55; for (let n = 0; n < 6; n++) x.drawImage(own, 10 + n * 12, 20 + (n % 3) * 9); }, { most: 3, over8: 0, why: "three steps for each, one over the other" });
    draw("lighten in part, pictures apart", (x) => { ground(x); const own = surface(20, 20, (o) => { o.fillStyle = "rgb(97, 110, 178)"; o.fillRect(2, 2, 16, 16); o.fillStyle = "rgb(240, 240, 255)"; o.fillRect(6, 6, 8, 8); }); x.globalCompositeOperation = "lighten"; x.globalAlpha = 0.55; x.drawImage(own, 2, 4); x.drawImage(own, 95, 8); x.drawImage(own, 40, 66); }, { most: 3, over8: 0, why: "three steps, a rounding each" });
    draw("lighten in part, colours apart", (x) => { ground(x); x.globalCompositeOperation = "lighten"; x.globalAlpha = 0.5; x.fillStyle = "#907fd0"; x.fillRect(3, 3, 14, 12); x.fillRect(100, 5, 12, 20); x.fillRect(50, 70, 20, 12); }, { most: 3, over8: 0, why: "three steps, a rounding each" });
    draw("lighten in part, a disc", (x) => { ground(x); x.globalCompositeOperation = "lighten"; x.globalAlpha = 0.5; x.fillStyle = "#907fd0"; x.beginPath(); x.arc(60, 45, 30, 0, Math.PI * 2); x.fill(); }, { most: 16, over8: 0.001, why: "three steps, a rounding each, and a rim that fades by its distance, not by its area" });
    draw("night: lamps on a light, multiplied", (x) => { ground(x); const light = surface(W, H, (l) => { l.fillStyle = "rgb(60, 70, 120)"; l.fillRect(0, 0, W, H); const lamp = surface(61, 61, (o) => { o.globalCompositeOperation = "lighter"; for (let n = 0; n < 16; n++) { o.fillStyle = "rgb(16, 13, 9)"; o.fillRect(n * 2, n * 2, 61 - n * 4 > 0 ? 61 - n * 4 : 1, 61 - n * 4 > 0 ? 61 - n * 4 : 1); } }); l.globalCompositeOperation = "lighter"; l.globalAlpha = 0.62; l.drawImage(lamp, 10, 5); l.drawImage(lamp, 45, 25); }); x.globalCompositeOperation = "multiply"; x.imageSmoothingEnabled = false; x.drawImage(light, 0, 0); }, { most: 2, over8: 0, why: "the same sum added twice, and a product" });
    draw("blend color", (x) => { ground(x); x.drawImage(made.art, 30, 20); x.globalCompositeOperation = "color"; x.fillStyle = "rgb(255, 196, 112)"; x.fillRect(10, 10, 60, 60); }, { most: 3, over8: 0, why: "worked out otherwise, to the same formula" });
    draw("blend soft-light", (x) => { ground(x); x.drawImage(made.art, 30, 20); x.globalCompositeOperation = "soft-light"; x.fillStyle = "#fff2c8"; x.fillRect(10, 10, 60, 60); x.fillStyle = "rgba(20, 40, 200, 0.5)"; x.fillRect(50, 30, 60, 50); }, { most: 3, over8: 0, why: "worked out otherwise, to the same formula" });
    draw("copy then source-in: a mask in a colour", (x) => { const mask = surface(W, H, (m) => { for (let n = 0; n < 20; n++) { m.fillStyle = `rgba(0, 0, 0, ${n / 20})`; m.fillRect(n * 6, 0, 6, H); } }); x.fillStyle = "#fff"; x.fillRect(0, 0, 50, 50); x.globalCompositeOperation = "copy"; x.drawImage(mask, 0, 0); x.globalCompositeOperation = "source-in"; x.fillStyle = "rgb(120, 90, 200)"; x.fillRect(0, 0, W, H); });

    // --- pictures ---
    draw("picture, pixel for pixel", (x) => { ground(x); x.drawImage(made.art, 7, 9); x.drawImage(made.solid, 50, 20); });
    draw("picture, sharp, twice and more", (x) => { x.imageSmoothingEnabled = false; x.drawImage(made.art, 4, 4, 64, 48); x.drawImage(made.art, 5, 6, 7, 8, 70, 10, 35, 40); });
    draw("picture, sharp, between pixels", (x) => { x.imageSmoothingEnabled = false; x.drawImage(made.art, 0, 0, 32, 24, 3.4, 2.7, 83.2, 62.4); });
    draw("picture, sharp, made smaller", (x) => { x.imageSmoothingEnabled = false; x.drawImage(made.photo, 0, 0, 77, 51.3); x.drawImage(made.solid, 80, 0, 20, 15); x.drawImage(made.solid, 80, 30, 27, 13); });
    draw("picture, sharp, the zoom of the game", (x) => { x.imageSmoothingEnabled = false; x.drawImage(made.photo, 85.769, 57.3076, 46.1538, 34.615, 0, 0, 120, 90); });
    draw("picture, alpha", (x) => { ground(x); x.globalAlpha = 0.45; x.drawImage(made.art, 7, 9); x.drawImage(made.solid, 50, 20); });
    draw("picture, a piece past its side", (x) => { x.imageSmoothingEnabled = false; x.drawImage(made.solid, -10, -5, 30, 20, 10, 10, 60, 40); x.drawImage(made.solid, 30, 20, 30, 30, 70, 40, 30, 30); });
    draw("picture, turned over", (x) => { x.imageSmoothingEnabled = false; x.save(); x.translate(60, 0); x.scale(-1, 1); x.drawImage(made.art, 4, 5, 48, 36); x.restore(); x.translate(0, 85); x.scale(1.3, -1.3); x.drawImage(made.solid, 4, 2); });
    draw("picture, turned by quarters", (x) => { x.imageSmoothingEnabled = false; for (let n = 0; n < 4; n++) { x.save(); x.translate(30 + (n % 2) * 50, 25 + Math.floor(n / 2) * 40); x.rotate(n * Math.PI / 2); x.drawImage(made.art, -16, -12); x.restore(); } });
    draw("picture, turned, sharp", (x) => { x.imageSmoothingEnabled = false; x.translate(60, 45); x.rotate(0.5); x.drawImage(made.solid, -40, -30, 80, 60); }, { most: 130, over8: 0.05, why: "the fading side, and pixels whose middle falls between two of the picture" });
    draw("picture, turned, smooth", (x) => { x.translate(60, 45); x.rotate(0.5); x.drawImage(made.solid, -40, -30, 80, 60); }, { most: 60, over8: 0.03, why: "the fading side" });
    draw("picture, smooth, larger", (x) => { x.drawImage(made.solid, 0, 0, 120, 90); }, bilinear());
    draw("picture, smooth, a piece larger", (x) => { x.imageSmoothingEnabled = false; x.drawImage(made.solid, 60, 0); x.imageSmoothingEnabled = true; x.drawImage(made.art, 8, 8, 8, 8, 5, 5, 50, 50); x.drawImage(made.solid, 10, 10, 3, 3, 60, 40, 40, 40); }, { most: 32, over8: 0.08, why: "noise, six times larger: Skia knows sixteen places between two pixels, the GPU 256" });
    draw("picture, smooth, between pixels", (x) => { x.drawImage(made.solid, 10.4, 7.3); }, bilinear());
    draw("picture, smooth, a little smaller", (x) => { x.drawImage(made.photo, 0, 0, 200, 133, 0, 0, 110, 73); }, bilinear(5));
    draw("photograph made small, high", (x) => { x.imageSmoothingQuality = "high"; x.drawImage(made.photo, 0, 0, 60, 40); x.drawImage(made.photo, 50, 0, 200, 200, 70, 5, 24, 24); }, { most: 24, over8: 0.03, why: "a side of 75 pixels halved to 37: three pixels to one in Skia, two and a bit here" });
    draw("photograph larger, high", (x) => { x.imageSmoothingQuality = "high"; x.drawImage(made.solid, 0, 0, 120, 90); }, { most: 12, over8: 0.01, why: "a browser draws a curve through four pixels here, a GPU a line between two" });
    draw("picture wider than a texture", (x) => { x.imageSmoothingEnabled = false; x.drawImage(made.wide, 2000, 0, 110, 40, 2, 2, 110, 40); x.drawImage(made.wide, 2020, 0, 60, 20, 0, 46, 120, 40); });
    draw("picture wider than a texture, smooth", (x) => { x.drawImage(made.wide, 2030, 0, 40, 20, 0, 0, 120, 60); x.drawImage(made.wide, 0, 0, 2600, 40, 0, 65, 120, 20); }, bilinear(8));
    draw("canvas on canvas, and again", (x) => { const small = surface(40, 30, (s) => { paint(s, 40, 30, 9); }), other = surface(50, 40, (o) => { o.fillStyle = "rgba(80, 200, 120, 0.5)"; o.fillRect(5, 5, 40, 30); o.drawImage(small, 3, 3); }); x.drawImage(small, 5, 5); x.drawImage(other, 60, 5); small.getContext("2d").clearRect(10, 10, 20, 10); x.drawImage(small, 5, 45); other.getContext("2d").drawImage(small, 10, 10); x.drawImage(other, 60, 46); });
    draw("canvas on itself", (x) => { ground(x); x.drawImage(made.art, 5, 5); x.drawImage(x.canvas, 0, 0, 50, 40, 60, 40, 50, 40); x.drawImage(x.canvas, 15, 10); });
    draw("canvas given a size again", (x) => { const one = surface(30, 30, (o) => { o.fillStyle = "#f00"; o.fillRect(0, 0, 30, 30); o.translate(5, 5); o.globalAlpha = 0.5; }); x.drawImage(one, 0, 0); one.width = 20; one.getContext("2d").fillRect(0, 0, 10, 10); x.drawImage(one, 40, 0); one.height = 25; x.drawImage(one, 70, 0); });
    draw("a canvas nobody drew on", (x) => { ground(x); x.drawImage(new OffscreenCanvas(20, 20), 5, 5); });

    // --- paths ---
    draw("arc, filled", (x) => { x.fillStyle = "#fff"; for (let n = 0; n < 8; n++) { x.beginPath(); x.arc(15 + (n % 4) * 28 + n * 0.13, 20 + Math.floor(n / 4) * 40 + n * 0.21, 3 + n * 1.5, 0, Math.PI * 2); x.fill(); } }, rim(0.04));
    draw("arc, tiny", (x) => { x.fillStyle = "#fff"; for (let n = 0; n < 12; n++) { x.beginPath(); x.arc(8 + n * 9 + n * 0.17, 20 + n * 0.3, 0.3 + n * 0.2, 0, Math.PI * 2); x.fill(); } }, row(0.02));
    draw("ellipse, shadow", (x) => { ground(x); x.fillStyle = "rgba(0, 0, 0, 0.28)"; x.beginPath(); x.ellipse(60.6, 40.4, 11.98, 4.79, 0, 0, Math.PI * 2); x.fill(); x.beginPath(); x.ellipse(40, 65, 25, 10, 0.6, 0, Math.PI * 2); x.fill(); }, rim(0.01, 16));
    draw("arc, pieces", (x) => { x.fillStyle = "#fff"; x.beginPath(); x.arc(30, 30, 20, 0.3, 2.5); x.fill(); x.beginPath(); x.moveTo(80, 30); x.arc(80, 30, 22, -1, 1.4); x.closePath(); x.fill(); x.beginPath(); x.arc(35, 65, 15, 0.5, 3, true); x.fill(); }, rim());
    draw("roundRect and arcTo", (x) => { ground(x); x.fillStyle = "rgba(16, 18, 26, 0.88)"; x.beginPath(); x.roundRect(5.3, 6.2, 70, 30, 6); x.fill(); x.beginPath(); x.moveTo(20, 50); x.arcTo(100, 50, 100, 80, 9); x.arcTo(100, 80, 20, 80, 9); x.arcTo(20, 80, 20, 50, 4); x.arcTo(20, 50, 100, 50, 4); x.closePath(); x.fill(); }, rim(0.02, 40));
    draw("polygon, convex", (x) => { x.fillStyle = "#fff"; x.beginPath(); x.moveTo(10, 20); x.lineTo(60, 5); x.lineTo(110, 50); x.lineTo(50, 80); x.closePath(); x.fill(); }, rim(0.03, 40));
    draw("polygon, star, both rules", (x) => { x.fillStyle = "#fff"; for (const [cx, rule] of [[30, "nonzero"], [90, "evenodd"]]) { x.beginPath(); for (let n = 0; n < 5; n++) x.lineTo(cx + 27 * Math.sin(n * 4 * Math.PI / 5), 45 - 27 * Math.cos(n * 4 * Math.PI / 5)); x.closePath(); x.fill(rule); } }, row(0.01, 40));
    draw("curves", (x) => { x.fillStyle = "#fff"; x.beginPath(); x.moveTo(10, 80); x.quadraticCurveTo(60, -40, 110, 80); x.quadraticCurveTo(60, 40, 10, 80); x.fill(); }, row(0.015));
    draw("rects in one path", (x) => { x.fillStyle = "rgba(255, 255, 255, 0.5)"; x.beginPath(); x.rect(10, 10, 40, 40); x.rect(30, 30, 40, 40); x.fill(); x.beginPath(); x.rect(80, 10, 30, 30); x.rect(85, 15, 20, 20); x.fill("evenodd"); });
    draw("a rectangle as a path, between pixels", (x) => { x.fillStyle = "#fff"; x.beginPath(); x.rect(10.3, 10.6, 20.5, 15.25); x.fill(); x.beginPath(); x.rect(40.3, 10.35, 20.5, 15.1); x.rect(70.7, 10.1, 20, 20.7); x.fill(); }, { most: 2, over8: 0, why: "Skia counts in 256ths, and rounds twice" });
    draw("path under a transform that changes", (x) => { x.fillStyle = "#fff"; x.beginPath(); x.moveTo(10, 10); x.scale(2, 1.5); x.lineTo(50, 10); x.rotate(0.3); x.lineTo(50, 20); x.fill(); }, rim(0.03, 90));

    // --- lines ---
    draw("line, thin and thick", (x) => { x.strokeStyle = "#fff"; x.beginPath(); x.moveTo(5, 10); x.lineTo(110, 25); x.stroke(); x.lineWidth = 5; x.beginPath(); x.moveTo(10, 40); x.lineTo(100, 70); x.stroke(); x.lineWidth = 0.5; x.beginPath(); x.moveTo(5, 60); x.lineTo(40, 85); x.stroke(); }, rim(0.04, 60));
    draw("line, upright", (x) => { x.strokeStyle = "#fff"; x.lineWidth = 3; x.beginPath(); x.moveTo(10, 20); x.lineTo(100, 20); x.stroke(); x.lineWidth = 1; x.beginPath(); x.moveTo(30.5, 30); x.lineTo(30.5, 80); x.stroke(); });
    draw("line, corners", (x) => { x.strokeStyle = "rgba(255, 255, 255, 0.7)"; x.lineWidth = 7; ["miter", "round", "bevel"].forEach((join, n) => { x.lineJoin = join; x.beginPath(); x.moveTo(10 + n * 38, 70); x.lineTo(25 + n * 38, 20); x.lineTo(38 + n * 38, 70); x.stroke(); }); }, rim(0.06, 48));
    draw("line, ends", (x) => { x.strokeStyle = "#fff"; x.lineWidth = 8; ["butt", "round", "square"].forEach((cap, n) => { x.lineCap = cap; x.beginPath(); x.moveTo(20, 20 + n * 25); x.lineTo(90, 25 + n * 25); x.stroke(); }); }, rim(0.03));
    draw("ring around a token", (x) => { ground(x); x.strokeStyle = "#ffe07f"; x.lineWidth = 2; x.beginPath(); x.arc(40.3, 40.7, 14.97, 0, Math.PI * 2); x.stroke(); x.lineWidth = 2.9; x.strokeStyle = "rgba(255, 255, 255, 0.55)"; x.beginPath(); x.arc(85, 45, 20, 0, Math.PI * 2); x.stroke(); }, rim(0.03));
    draw("bubble with a thin side", (x) => { ground(x); x.strokeStyle = "rgba(255, 255, 255, 0.18)"; x.lineWidth = 1; x.fillStyle = "rgba(16, 18, 26, 0.88)"; x.beginPath(); x.roundRect(10.4, 12.6, 90, 40, 7); x.fill(); x.stroke(); x.beginPath(); x.moveTo(50, 52.6); x.lineTo(54, 58); x.lineTo(58, 52.6); x.closePath(); x.fill(); }, rim(0.02, 40));
    // A whole turn left open: its two ends touch, and nothing may show between them (it was 232 levels apart there)
    draw("ring, where it ends", (x) => { x.fillStyle = "#000"; x.fillRect(0, 0, W, H); x.strokeStyle = "#fff"; x.lineWidth = 8; for (let n = 0; n < 4; n++) { x.beginPath(); x.arc(20 + n * 27, 45.25 + n * 0.25, 10, 0, Math.PI * 2); x.stroke(); } }, rim(0.04));
    draw("line, dashed curve", (x) => { x.strokeStyle = "#fff"; x.lineWidth = 3; x.setLineDash([6, 4]); x.beginPath(); x.arc(60, 45, 30, 0, Math.PI * 2); x.stroke(); }, rim(0.04, 90));
    draw("line under a squeeze", (x) => { x.strokeStyle = "#fff"; x.lineWidth = 6; x.translate(60, 45); x.scale(2, 0.7); x.beginPath(); x.arc(0, 0, 20, 0, Math.PI * 2); x.stroke(); }, { most: 90, over8: 0.04, why: "a thick line along the sides of its curve, where Skia curves it again: a third of a pixel at most" });

    // --- clips ---
    draw("clip, a rectangle", (x) => { ground(x); x.save(); x.beginPath(); x.rect(20, 20, 50, 40); x.clip(); x.fillStyle = "#c33"; x.fillRect(0, 0, 40, 90); x.drawImage(made.solid, 45, 30); x.restore(); x.fillRect(100, 0, 10, 10); });
    draw("clip, a circle, a picture", (x) => { ground(x); x.save(); x.beginPath(); x.arc(50.3, 42.2, 25, 0, Math.PI * 2); x.closePath(); x.clip(); x.imageSmoothingEnabled = false; x.drawImage(made.photo, 50, 0, 200, 200, 25.3, 17.2, 50, 50); x.restore(); x.fillStyle = "#c33"; x.fillRect(100, 0, 10, 10); }, rim(0.03));
    draw("clip, round corners, a photograph", (x) => { ground(x); x.save(); x.beginPath(); x.roundRect(20, 15, 80, 56, 6); x.clip(); x.imageSmoothingQuality = "high"; x.drawImage(made.photo, 0, 0, 300, 200, 20, 15, 80, 56); x.restore(); }, { most: 60, over8: 0.01, why: "the four corners" });
    draw("clip, a stack of rectangles", (x) => { ground(x); x.save(); x.beginPath(); for (let n = 0; n < 6; n++) x.rect(30 - n * 3, 20 + n * 6, 40 + n * 6, 6); x.clip(); x.imageSmoothingEnabled = false; x.drawImage(made.art, 10, 10, 96, 72); x.restore(); });
    draw("clip, in a clip", (x) => { ground(x); x.beginPath(); x.arc(50, 45, 30, 0, Math.PI * 2); x.clip(); x.beginPath(); x.rect(30, 30, 80, 50); x.clip(); x.beginPath(); x.arc(75, 50, 28, 0, Math.PI * 2); x.clip(); x.fillStyle = "#fff"; x.fillRect(0, 0, W, H); }, rim(0.03, 60));
    draw("clip, not convex", (x) => { ground(x); x.beginPath(); for (let n = 0; n < 5; n++) x.lineTo(60 + 40 * Math.sin(n * 4 * Math.PI / 5), 47 - 40 * Math.cos(n * 4 * Math.PI / 5)); x.closePath(); x.clip("evenodd"); x.fillStyle = "#fff"; x.fillRect(0, 0, 60, H); x.imageSmoothingEnabled = false; x.drawImage(made.solid, 60, 0, 60, 90); x.fillStyle = "rgba(200, 0, 0, 0.5)"; x.beginPath(); x.arc(60, 45, 20, 0, Math.PI * 2); x.fill(); }, row(0.03, 60));
    draw("clip that lets nothing through", (x) => { ground(x); x.beginPath(); x.rect(10, 10, 20, 20); x.clip(); x.beginPath(); x.rect(50, 50, 20, 20); x.clip(); x.fillStyle = "#fff"; x.fillRect(0, 0, W, H); });
    draw("clip and copy", (x) => { ground(x); x.beginPath(); x.rect(20, 20, 60, 40); x.clip(); x.globalCompositeOperation = "copy"; x.drawImage(made.solid, 30, 25); });

    // --- pixels ---
    draw("putImageData, half seen", (x) => { ground(x); const data = x.createImageData(30, 30); for (let n = 0; n < 900; n++) data.data.set([n % 256, (n * 7) % 256, 200, (n * 3) % 256], n * 4); x.translate(30, 30); x.globalAlpha = 0.2; x.beginPath(); x.rect(0, 0, 5, 5); x.clip(); x.putImageData(data, 10, 10); x.putImageData(data, 100, 75); x.putImageData(data, -10, 50); });
    draw("putImageData, then drawn", (x) => { const one = surface(30, 30, (o) => { const data = o.createImageData(30, 30); for (let n = 0; n < 900; n++) data.data.set([n % 256, 255 - n % 256, 90, (n * 5) % 256], n * 4); o.putImageData(data, 0, 0); }); ground(x); x.imageSmoothingEnabled = false; x.drawImage(one, 10, 10, 60, 60); });
    draw("getImageData, put elsewhere", (x) => { ground(x); x.drawImage(made.art, 5, 5); x.putImageData(x.getImageData(0, 0, 40, 40), 70, 40); });

    // --- letters ---
    const said = (font, text = "Hello, village 42!") => (x) => { x.fillStyle = "#22304a"; x.fillRect(0, 0, W * 2, H); x.fillStyle = "#fff"; x.font = font; x.textBaseline = "top"; x.fillText(text, 4, 5); x.fillText(text, 4.5, 30.4); };
    for (const font of ["11px sans-serif", "500 13px sans-serif", "600 11px sans-serif", "600 16px sans-serif", "600 30px sans-serif", "18px sans-serif"]) draw("letters, " + font, said(font), letters(), W * 2, H);
    draw("letters, dark on light", (x) => { x.fillStyle = "#f2f4f8"; x.fillRect(0, 0, W * 2, H); x.fillStyle = "#101820"; x.font = "14px sans-serif"; x.fillText("Dark letters, AVAVA Tomato", 5, 30); x.fillText("éàçüñ ŒÆß ¿¡ — “quotes”", 5, 60); }, letters(), W * 2, H);
    draw("letters, stroked under filled", (x) => { ground(x); x.font = "600 12px sans-serif"; x.textAlign = "center"; x.textBaseline = "top"; x.lineJoin = "round"; x.lineWidth = 3.6; x.strokeStyle = "rgba(0, 0, 0, 0.72)"; x.strokeText("Member 12", 60, 30); x.fillStyle = "#fff"; x.fillText("Member 12", 60, 30); }, letters());
    draw("letters, where they stand", (x) => { x.fillStyle = "#fff"; x.font = "15px sans-serif"; ["top", "middle", "alphabetic", "bottom", "hanging", "ideographic"].forEach((line, n) => { x.textBaseline = line; x.textAlign = ["start", "center", "end", "left", "right", "center"][n]; x.fillText("Hx", 20 + n * 32, 45); }); }, letters(), W * 2, H);
    draw("letters, scaled and turned", (x) => { x.fillStyle = "#fff"; x.font = "10px sans-serif"; x.save(); x.scale(2, 2); x.fillText("twice", 5, 12); x.restore(); x.translate(60, 60); x.rotate(0.3); x.fillText("turned", 0, 0); }, letters());
    draw("letters, Fusion Pixel", (x) => { x.fillStyle = "#fff"; x.font = "12px \"Fusion Pixel\", sans-serif"; x.fillText("Fusion Pixel 0123", 5, 20); x.font = "24px \"Fusion Pixel\", sans-serif"; x.fillText("Pixels", 5, 60); }, null);
    draw("letters, a font not understood", (x) => { x.fillStyle = "#fff"; x.font = "600 20px sans-serif"; x.font = "600 11px var(--font-family, sans-serif)"; x.fillText("As before", 5, 40); }, letters());

    globalThis.drawings = all;
    globalThis.playDrawing = async (n) => {
        await ready();
        const one = all[n], canvas = document.createElement("canvas");
        canvas.width = one.width; canvas.height = one.height;
        const pen = canvas.getContext("2d");
        dice = 1;
        tape.begin();
        one.does(pen);
        return JSON.stringify({ name: one.name, ...(one.allow ? { allow: one.allow } : {}), ...JSON.parse(await tape.end(canvas)) });
    };
    globalThis.widths = () => {
        const pen = document.createElement("canvas").getContext("2d"), out = [];
        const texts = ["", " ", "a", "AV", "AVAVAV", "To Yo Wa", "Hello, village!", "fi fl ffi", "éàçüñ", "Member 12", "“quotes” — dash…", "1.1.1.1", "P. T. Barnum", "a\tb\nc", "Ł’Ø"];
        for (let i = 33; i < 127; i++) texts.push(String.fromCharCode(i));
        for (const a of "AFLPTVWYrvwy1") for (const b of "AaeovwyTVWY.,-1") texts.push(a + b);
        for (const font of ["10px sans-serif", "500 11px sans-serif", "600 11px sans-serif", "bold 30px sans-serif", "14.5px sans-serif"]) { pen.font = font; for (const text of texts) out.push([font, text, pen.measureText(text).width]); }
        pen.font = "12px \"Fusion Pixel\""; for (const text of texts.filter((one) => /^[ -~]*$/.test(one))) out.push([pen.font, text, pen.measureText(text).width]);
        return JSON.stringify(out);
    };
})();
