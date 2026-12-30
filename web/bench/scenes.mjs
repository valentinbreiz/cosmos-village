// The scenes both versions play, frame for frame: same clock, same dice, same steps.
// `before` runs once in the page, `each` before each frame n (text of functions of the page).
const DAY = 1798652760000, NIGHT = 1798650000000, RAIN = 1798678880000, STORM = 1798679780000;
const key = (type, k, shift = false) => `dispatchEvent(new KeyboardEvent("${type}", { key: "${k}", bubbles: true, shiftKey: ${shift} }))`;
// Goes around: 100 frames each way, on a sprint
const around = `(n) => { const ways = ["ArrowRight", "ArrowDown", "ArrowLeft", "ArrowUp"], c = document.getElementById("village-canvas"); if (n % 100 === 0) { const w = ways[(n / 100) % 4], b = ways[(n / 100 + 3) % 4]; c.dispatchEvent(new KeyboardEvent("keyup", { key: b, bubbles: true, shiftKey: true })); c.dispatchEvent(new KeyboardEvent("keydown", { key: w, bubbles: true, shiftKey: true })); } }`;
const crowd = (many) => `(n) => { (${around})(n); if (n % 6 === 0) cosmosVillage.engine.setPresences(Array.from({ length: ${many} }, (_, i) => ({ userId: "@u" + i + ":x", name: "Member " + i, avatarUrl: "", buildingId: null, x: Math.round(cosmosVillage.view.x) - 9 + (i * 7) % 19 + Math.round(4 * Math.sin((n + i * 40) / 60)) / 4, y: Math.round(cosmosVillage.view.y) - 6 + (i * 5) % 13, facing: i % 4 })));
    if (n % 45 === 0) cosmosVillage.engine.pushBubble("@u" + (n / 45) % ${many} + ":x", "Somebody says something long enough to need two lines of it " + n, "$" + n); }`;
export const SCENES = [
    { name: "commons, fair day", date: DAY, map: "1", at: [26, 25], each: around },
    { name: "commons, fair night", date: NIGHT, map: "1", at: [26, 25], each: around },
    { name: "commons, storm at night", date: STORM, map: "1", at: [26, 25], each: around },
    { name: "forest, rain at dusk", date: RAIN, map: "1", at: [144, 45], each: around },
    { name: "commons, 40 people talking", date: DAY, map: "1", at: [26, 25], each: crowd(40) },
    { name: "zooming in and out", date: DAY, map: "1", at: [26, 25], each: `(n) => { if (n % 40 === 0) cosmosVillage.engine.zoomTo([1, 0.5, 1.5, 0.65][(n / 40) % 4]); }` },
    { name: "inside, town hall", date: DAY, map: "2", at: [11, 12], each: around },
    { name: "castle, night", date: NIGHT, map: "7", at: [23, 40], each: around },
];
