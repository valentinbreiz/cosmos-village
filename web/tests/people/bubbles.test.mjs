import { clock, done, pass, pen, port, same, sameDrawing, check, site } from "../village.mjs";
import { even, exact, picker, picture, SIZES, TEXTS, wrapBubbleText } from "./people.mjs";
const V = port(), B = V.Bubbles, S = await site("bubbles.js");
const pick = picker(11), PX = [4, 8, 16, 20.8, 29.9, 30, 32, 41.6, 44, 60, 64, 100, 192];

same("what is told of them", [S.WIDE, S.HIGH, S.LESS_WIDE, S.LESS_HIGH, S.MOST_WIDE, S.MOST_HIGH, S.LEAST, S.BEFORE],
    [B.Wide, B.High, B.LessWide, B.LessHigh, B.MostWide, B.MostHigh, B.Least, B.Before]);

const sizeOf = (name, args) => { const a = S.fit(...args), b = B.Fit(...args); exact(name, [a.width, a.height, a.sw, a.sh], [b.Width, b.Height, b.Sw, b.Sh]); };
for (const [wide, high] of SIZES) for (const px of PX) for (const share of [undefined, 1, S.BEFORE, 0.3]) sizeOf(`fit ${wide}x${high} ${px} ${share}`, [wide, high, px, share]);
for (let n = 0; n < 4000; n++) sizeOf(`fit ${n}`, [Math.ceil(pick.next() ** 3 * 4000), Math.ceil(pick.next() ** 3 * 4000), pick.between(3, 200), pick.among([1, 0.5])]);

// An image that stands still, or one of the page that is told where it goes
const told = [[], []];
const moving = (side, size) => ({ naturalWidth: size[0], naturalHeight: size[1], place(...at) { told[side].push([this.naturalWidth, ...at]); } });
const pair = (n) => { const size = SIZES[n % SIZES.length]; if (n % 3 === 0) return [moving(0, size), moving(1, size)]; const one = picture(size, n); return [one, one]; };

const ids = [];
let drawn = 0, cuts = 0;
for (let n = 0; n < 9000; n++) {
    if (n % 5 === 0) {
        const id = pick.next() < 0.15 && ids.length ? pick.among(ids) : pick.among(["$" + n, n]), who = pick.among(["@a", "@b", "@c", 7]), [one, two] = pair(n), words = pick.among([...TEXTS, undefined]), at = n % 2 ? undefined : clock.now;
        ids.push(id);
        S.keepPicture(id, who, one, words, at);
        B.KeepPicture(id, who, two, words, at);
    }
    const id = pick.next() < 0.9 ? pick.among(ids.slice(-9)) : pick.among([...ids.slice(-60), "$none", undefined, null]);
    const px = pick.among(PX), center = pick.between(-100, 1400), bottom = pick.between(-50, 900), alpha = pick.among([1, 1, 0.4, 0, -0.2, 1.7, pick.next()]), tail = n % 2 === 0;
    const lines = sameDrawing(`bubble ${n} of ${id}, ${px}px`, (ctx) => S.drawPictured(ctx, id, px, center, bottom, alpha, tail, wrapBubbleText),
        (ctx) => B.DrawPictured(ctx, id, px, center, bottom, alpha, tail, wrapBubbleText));
    drawn += lines > 0;
    same(`what the page is told ${n}`, told[0], told[1]);
    told[0].length = told[1].length = 0;
    pass(pick.among([16.6, 100, 700, 3000]));
    if (n % 1500 === 1499) pass(59000);
}
check("bubbles were drawn", drawn > 5000, String(drawn));

// Each text at each size, the last picture of somebody and one before it, and what `wrap` is asked for
for (const [n, words] of TEXTS.entries()) for (const px of PX) for (const size of [[128, 128], [2, 500], [900, 3]]) {
    const [one, two] = n % 2 ? [moving(0, size), moving(1, size)] : Array(2).fill(picture(size, n));
    for (const [id, who] of [["old", "@x"], ["new", "@x"]]) { S.keepPicture(id, who, one, words); B.KeepPicture(id, who, two, words); }
    const asked = [[], []], wrap = (side) => (ctx, text, most) => { asked[side].push(text, most); return wrapBubbleText(ctx, text, most); };
    for (const id of ["old", "new"]) {
        sameDrawing(`text ${n} ${px} ${size} ${id}`, (ctx) => S.drawPictured(ctx, id, px, 300, 400, 1, true, wrap(0)), (ctx) => B.DrawPictured(ctx, id, px, 300, 400, 1, true, wrap(1)));
        const ctx = pen(), known = told[1].length;
        B.DrawPictured(ctx, id, px, 300, 400, 1, true, wrapBubbleText);
        told[1].length = known;     // drawn once more, only to look at
        cuts += ctx.log.lines.some((line) => line.includes("\u2026"));
    }
    same(`what is cut into lines ${n} ${px}`, asked[0], asked[1]);
    same(`what the page is told of ${n} ${px}`, told[0], told[1]);
    told[0].length = told[1].length = 0;
    pass(20);
}
check("some words were too long", cuts > 100, String(cuts));

// Past a minute a picture is let go, when another comes: at 60 s it is still there, a hair later no more
for (const wait of [59999, 60000, 60000.5, 61000]) {
    S.keepPicture("$kept", "@z", picture([9, 9])); B.KeepPicture("$kept", "@z", picture([9, 9]));
    pass(wait);
    S.keepPicture("$next", "@z", picture([9, 9])); B.KeepPicture("$next", "@z", picture([9, 9]));
    const lines = sameDrawing(`after ${wait}`, (ctx) => S.drawPictured(ctx, "$kept", 32, 0, 0, 1, true, wrapBubbleText), (ctx) => B.DrawPictured(ctx, "$kept", 32, 0, 0, 1, true, wrapBubbleText));
    check(`kept until then ${wait}`, (lines > 0) === (wait <= 60000));
}
// At another hour than the page's
for (const [from, to] of [[0, 60000], [0, 60001], [5, 60000]]) {
    for (const [id, at] of [["$then", from], ["$later", to]]) { S.keepPicture(id, "@y", picture([9, 9]), "", at); B.KeepPicture(id, "@y", picture([9, 9]), "", at); }
    sameDrawing(`by its own hour ${from} ${to}`, (ctx) => S.drawPictured(ctx, "$then", 32, 0, 0, 1, true, wrapBubbleText), (ctx) => B.DrawPictured(ctx, "$then", 32, 0, 0, 1, true, wrapBubbleText));
}
// Words exactly as wide as the room there is, one letter less, one more: 120 or 128 pixels
for (const px of [16, 30, 32]) for (const wide of [8, 10, 12, 4]) for (let letters = 1; letters < 60; letters++) for (const words of ["m".repeat(letters), "\u{1F47B}".repeat(letters), "ab ".repeat(letters)]) {
    S.keepPicture("$even", "@e", picture([64, 64]), words); B.KeepPicture("$even", "@e", picture([64, 64]), words);
    sameDrawing(`as wide as the room ${px} ${wide} ${letters}`, (ctx) => S.drawPictured(even(ctx, wide), "$even", px, 200, 200, 1, true, wrapBubbleText), (ctx) => B.DrawPictured(even(ctx, wide), "$even", px, 200, 200, 1, true, wrapBubbleText));
}
done("bubbles");
