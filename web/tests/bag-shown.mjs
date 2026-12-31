// What the bag shows, the same way for the two sides: the JavaScript has elements for it (bag.js), the C# a canvas whose
// panel says what is on it (Panel.State). Both are written into a real page too (page/pair.mjs), as their text: they use
// nothing of this file.

/** Of the JavaScript. `find`: the element of that id. */
export function shownByPage(find) {
    const slot = (one) => (one.dataset.thing ? [one.getAttribute("aria-label"), one.getAttribute("aria-pressed") === "true"] : null), words = (id) => find("village-bag-" + id).textContent;
    return {
        on: [...find("village-bag-on").children].map(slot), things: [...find("village-bag-things").children].map(slot), name: words("name"), about: words("note") || words("hint"),
        does: ["use", "hold", "lay", "every"].filter((id) => !find("village-bag-" + id).hidden).map((id) => [id, words(id), find("village-bag-" + id).disabled]),
    };
}

/** And of the C#. */
export function shownByPanel(panel) {
    const parts = panel.State, slot = (part) => (part.press ? [part.words, part.on] : null), words = (...keys) => parts.find((part) => keys.includes(part.key))?.words;
    return {
        on: parts.filter((part) => /^(on|none):/.test(part.key)).map(slot), things: parts.filter((part) => /^(thing:|room)/.test(part.key)).map(slot), name: words("name"), about: words("note", "hint"),
        does: parts.filter((part) => ["use", "hold", "lay", "every"].includes(part.key)).map((part) => [part.key, part.words, part.off]),
    };
}
