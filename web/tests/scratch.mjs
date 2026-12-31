// Where the page is, the bundle that is tried, and a directory of a tool's own, out of the repository.
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

export const TESTS = path.dirname(fileURLToPath(import.meta.url)), WEB = path.resolve(TESTS, "..");
export const BUNDLE = path.resolve(process.env.BUNDLE ?? path.join(WEB, "out.js"));
export function scratch(...names) {
    const dir = path.join(WEB, "work", ...names);
    fs.mkdirSync(dir, { recursive: true });
    return dir;
}
