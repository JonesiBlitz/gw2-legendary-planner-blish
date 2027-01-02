// Rebuilds the data the module ships (src/LegendaryPlanner/ref/*.json) from the
// website repo's generated files, plus map ids from the public Guild Wars 2 API.
//
//   node tools/refresh-data.mjs [website folder]
//
// Run tools/make-golden.mjs afterwards, so the tests compare against the same data.
import { writeFileSync } from "node:fs";
import { join } from "node:path";
import { addAccessories, readAccessories } from "./accessories.mjs";
import { addNeeds, nameCrafts } from "./more-needs.mjs";
import { movePlaces } from "./more-places.mjs";
import { addStops } from "./more-stops.mjs";
import { REPO, readData, websiteFolder } from "./website.mjs";

const folder = websiteFolder();
const legendary = readData(folder, "legendary-data.js");
const notes = readData(folder, "notes-data.js");
console.log(`Added ${addStops(legendary, notes)} stops to fetch something first (more-stops.mjs).`);
console.log(`Added ${addNeeds(legendary.weapons)} things steps need first (more-needs.mjs).`);
console.log(`Corrected ${movePlaces(legendary)} places (more-places.mjs).`);
const crafted = readData(folder, "crafted-data.js");
console.log(`Said "craft" instead of "buy" for: ${nameCrafts(legendary.weapons, notes).join(", ") || "nothing"}.`);
addAccessories(legendary, notes, readAccessories(folder));

// ── Waypoint order ──────────────────────────────────────────────────────────
// The JavaScript planner sorts stops with localeCompare. .NET Framework collates
// differently (punctuation, mostly), so the order is worked out here and shipped.
// "~" is what the planner uses for "no waypoint".
const waypointOrder = [...new Set(["~", ...Object.values(legendary.places).map((p) => p.waypoint).filter(Boolean)])].sort((a, b) => a.localeCompare(b));
for (let i = 1; i < waypointOrder.length; i++)
  if (waypointOrder[i - 1].localeCompare(waypointOrder[i]) === 0) throw new Error(`"${waypointOrder[i - 1]}" and "${waypointOrder[i]}" sort as equal; the module needs a strict order`);

// ── Map ids ─────────────────────────────────────────────────────────────────
// The route knows maps by name; Blish HUD reports the current map's id.
const NOT_A_MAP = ["Instances and other places", "Crystal Desert, wherever Elisa is this week"];
const res = await fetch("https://api.guildwars2.com/v2/maps?ids=all");
if (!res.ok) throw new Error(`The Guild Wars 2 API answered ${res.status} for the map list. Nothing was changed; try again later.`);
const maps = await res.json();

function idsFor(name) {
  const named = maps.filter((m) => m.name === name);
  const open = named.filter((m) => m.type === "Public");
  // Fractals are all instances called "Fractals of the Mists". Elsewhere an instance
  // that shares a map's name is a story copy of it, where the stops don't exist.
  return (open.length ? open : named).map((m) => m.id).sort((a, b) => a - b);
}

const areas = [...new Set([...Object.values(legendary.places).map((p) => p.area), ...crafted.vendors.flatMap((v) => v.zones)])].sort();
const mapIds = Object.fromEntries(areas.filter((a) => !NOT_A_MAP.includes(a)).map((a) => [a, idsFor(a)]));
const unknown = Object.keys(mapIds).filter((a) => !mapIds[a].length);
if (unknown.length) throw new Error(`No map id for: ${unknown.join(", ")}`);

// Stops without a map of their own, where the stop itself is one (Obsidian Sanctum).
const targetMapIds = {};
for (const [target, place] of Object.entries(legendary.places)) {
  const ids = NOT_A_MAP.includes(place.area) ? idsFor(target) : [];
  if (ids.length) targetMapIds[target] = ids;
}

// ── Crafted weapons ─────────────────────────────────────────────────────────
// Recipe materials are left out on purpose (other sites do that better); only the
// number of shards per craft is kept, for the Tribute totals.
const shards = (w, ingredients) => ingredients.find((i) => i.name === w.shard)?.count ?? 0;
const slimCrafted = {
  generatedAt: crafted.generatedAt,
  weapons: crafted.weapons.map((w) => ({
    weapon: w.weapon,
    precursor: w.precursor,
    shard: w.shard,
    tribute: w.tribute,
    tributeCost: w.tributeCost,
    crafts: [
      ...w.tiers.map((t) => ({ item: t.item, sheetCost: t.sheetCost, disciplines: t.disciplines, rating: t.rating, shards: shards(w, t.ingredients) })),
      { item: w.gift.item, shards: shards(w, w.gift.ingredients) },
    ],
  })),
  vendors: crafted.vendors.map(({ vendor, zones, currency }) => ({ vendor, zones, currency })),
};

// ── Hand-in lists ───────────────────────────────────────────────────────────
// "Trade the following to a Master Weaponsmith: 10 Bronze Horns, 10 Iron Horns, …" is a
// material list too. Only lines right after such a lead count: "Defeat Tequatl (65)" looks
// the same but is an event with its level.
const ON_WIKI = "The list is on the wiki page.";
const LEAD = /^(trade|give|show|supply)\b/i;
const AMOUNT = /^(\d[\d,]*x? \S.*|\S.* \(\d[\d,]*\))$/;

function withoutLists(lines) {
  const kept = [];
  for (let i = 0; i < lines.length; i++) {
    let end = i + 1;
    if (LEAD.test(lines[i])) while (end < lines.length && AMOUNT.test(lines[end])) end++;
    if (end - i <= 2) {
      kept.push(lines[i]);
      continue;
    }
    kept.push(lines[i].endsWith(ON_WIKI) ? lines[i] : `${lines[i].replace(/[:.]$/, "")}. ${ON_WIKI}`);
    i = end - 1;
  }
  return kept;
}
let stripped = 0;
for (const note of Object.values(notes)) {
  if (!note.how) continue;
  const how = withoutLists(note.how);
  if (how.length < note.how.length) stripped++;
  note.how = how;
}
console.log(`Left out the item list of ${stripped} notes.`);

// ── Checks and output ───────────────────────────────────────────────────────

const steps = legendary.weapons.flatMap((w) => w.collections.flatMap((c) => c.steps.map((s) => ({ ...s, key: `${c.achievementId}:${s.bit}` }))));
const lost = steps.filter((s) => s.target && !legendary.places[s.target]);
if (lost.length) throw new Error(`No place for: ${lost.map((s) => s.target).join(", ")}`);
const silent = steps.filter((s) => !notes[s.key]);
if (silent.length) console.warn(`${silent.length} steps have no note, e.g. ${silent[0].name}. Did the website's build:notes run after build:legendary?`);

const route = { generatedAt: legendary.generatedAt, weapons: legendary.weapons, accessories: legendary.accessories, places: legendary.places, waypointOrder, mapIds, targetMapIds };
for (const [file, content] of [["route.json", route], ["notes.json", notes], ["crafted.json", slimCrafted]]) {
  const text = JSON.stringify(content);
  writeFileSync(join(REPO, "src", "LegendaryPlanner", "ref", file), text + "\n");
  console.log(`${file}: ${(text.length / 1024).toFixed(0)} KB`);
}
console.log(`${legendary.weapons.length - legendary.accessories.length} weapons with collections and ${legendary.accessories.map((a) => a.name).join(" and ")} (${steps.length} steps), ${crafted.weapons.length} crafted, ${areas.length} maps. Website data from ${legendary.generatedAt}.`);
