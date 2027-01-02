// What a panel the game draws itself shows, the same way for the two sides: the JavaScript has elements for it (bag.js,
// palette.js), the C# a canvas whose panel says what is on it (Panel.State). All are written into a real page too
// (page/pair.mjs), as their text: they use nothing of this file.

/** The bag of the JavaScript. `find`: the element of that id. */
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

/** What the hand does, in words, or "": the JavaScript writes its key after it, the C# has a cap of its own for it, and with a finger one large button that stays. */
export function handByPage(find) {
    return find("village-deed").hidden ? "" : find("village-deed").textContent.replace(/ \(F\)$/, "");
}
export function handByBar(find) {
    const deed = find("village-deed"), finger = find("village-canvas").parentElement.hasAttribute("data-finger");
    if (deed.hidden) return "";
    if (finger) return deed.disabled ? "" : deed.children[deed.children.length - 1].textContent;
    return deed.children[0].textContent === "F" ? deed.textContent.slice(1) : "no cap for its key";
}

/** The button of build mode: whether it is there, and pressed. The JavaScript hides it while that is open, the C# closes it with it. */
export function buildWay(find, isPage) {
    const way = find("village-build-open"), open = way.getAttribute("aria-expanded") === "true";
    return [isPage ? !way.hidden || open : !way.hidden, open];
}

/** Build mode of the JavaScript, the same way. */
export function builtByPage(find) {
    const of = (id) => find("village-build-" + id), pressed = (one) => one.getAttribute("aria-pressed") === "true", items = [...of("items").children], painting = of("find").hidden;
    return {
        tools: [...of("items").parentElement.querySelectorAll("[data-tool]")].filter((one) => !one.hidden).map((one) => [one.dataset.tool, one.textContent, pressed(one)]),
        note: of("note").textContent, wrong: of("note").hasAttribute("data-wrong"), sure: !of("sure").hidden,
        kind: painting ? null : of("kind").value, kinds: painting ? null : [...of("kind").children].map((one) => one.value), typed: painting ? null : of("search").value,
        items: items.map((one) => [one.dataset.key, one.textContent, pressed(one)]), none: items.length ? "" : of("items").textContent,
    };
}

/** And of the C#. */
export function builtByPanel(panel) {
    const parts = panel.State, all = (from) => parts.filter((part) => part.key.startsWith(from)), one = (key) => parts.find((part) => part.key === key), after = (part) => part.key.slice(part.key.indexOf(":") + 1), builder = panel._builder;
    return {
        tools: all("tool:").map((part) => [after(part), part.words, part.on]), note: one("note").words, wrong: builder.IsWrong, sure: !!one("sure"),
        kind: one("kind")?.words ?? null, kinds: one("kind") ? builder.Kinds() : null, typed: one("search") ? panel.Fields[0].Value : null,
        items: all("item:").map((part) => [after(part), part.words, part.on]), none: one("none")?.words ?? "",
    };
}
