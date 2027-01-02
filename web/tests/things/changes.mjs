// What tests/mutants.mjs changes to see that these tests can fail: [the test that must see it, the class it is in or null, what is there, what comes instead]
export default [
    ["hand", "Pockets", "this.Put(hand, true);", "this.Put(hand, false);"],
    ["hand", "Pockets", "!this._things.includes(key) ? key : ", "true ? key : "],
    ["hand", "BagKeeper", "if (this.Near != null) {", "if (false) {"],
    ["hand", "BagKeeper", "if (key === this.Worn.hand) {", "if (false) {"],
    ["hand", "Pockets", "at < 0 && way < 0 ? 0 : at", "at"],
    ["hand", "Pockets", "key !== \"\" && key !== from", "key !== \"\""],
    ["hand", "BagKeeper", "this._wanted === key || ", "true || "],
    ["hand", "BagKeeper", "this._wanted != null && !this.IsAsking", "this._wanted != null"],
    ["hand", "Builder", "this._options.Clear == null || ", "true || "],
    ["hand", "HandBar", "this._bag.MayTurn", "true"],
    ["hand", "HandBar", "if (!this._bag.IsListening) {", "if (false) {"],
    ["hand", "HandBar", "if (e.button === 0) {", "if (true) {"],
    ["hand", "HandBar", "if (e.detail === 0) {", "if (true) {"],
    ["hand", "HandBar", "\"pointerdown\"", "\"click\""],
    ["hand", "Items", "if (nearId !== Village.Items.s_near) {", "if (false) {"],
];
