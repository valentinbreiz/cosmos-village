// What tests/mutants.mjs changes to see that these tests can fail: [the test that must see it, the class it is in or null, what is there, what comes instead]
export default [
    ["hand", "Pockets", "this.Put(hand, true);", "this.Put(hand, false);"],
    ["hand", "Pockets", "!this._things.includes(key) ? key : ", "true ? key : "],
    ["hand", "BagKeeper", "if (this.Near != null) {", "if (false) {"],
    ["hand", "BagKeeper", "if (key === this.Worn.hand) {", "if (false) {"],
    ["hand", "Builder", "this._options.Clear == null || ", "true || "],
    ["hand", "HandBar", "this._bag.MayTurn", "true"],
    ["hand", "HandBar", "if (!this._bag.IsListening) {", "if (false) {"],
    ["hand", "Items", "if (nearId !== Village.Items.s_near) {", "if (false) {"],
];
