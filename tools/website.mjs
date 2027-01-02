// Reads the website repo (gw2-wardrobe-expansions). Never writes to it.
import { readFileSync, existsSync } from "node:fs";
import { dirname, join, resolve } from "node:path";
import { fileURLToPath, pathToFileURL } from "node:url";

export const REPO = resolve(dirname(fileURLToPath(import.meta.url)), "..");

/** The website folder: the first argument, or the folder next to this repo. */
export function websiteFolder(arg = process.argv[2]) {
  const folder = resolve(arg ?? join(REPO, "..", "gw2-wardrobe-expansions"));
  if (!existsSync(join(folder, "web", "legendary-data.js"))) {
    console.error(`No website repo at ${folder}\nPass its folder: node ${process.argv[1]} <folder>`);
    process.exit(1);
  }
  return folder;
}

/** The object a generated `export default {...};` file holds. Parsed as JSON, not run. */
export function readData(folder, file) {
  const text = readFileSync(join(folder, "web", file), "utf8");
  return JSON.parse(text.slice(text.indexOf("export default ") + 15).trim().replace(/;$/, ""));
}

export const importWeb = (folder, file) => import(pathToFileURL(join(folder, "web", file)).href);
export const importCore = (folder) => importWeb(folder, "legendary-core.js");
