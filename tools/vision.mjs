// The legendary accessory Vision, from the website's vision-data.js, as one more "weapon" with a
// stage for Vision I and everything it needs, and one for Vision II and the Mystic Forge.
import { readData } from "./website.mjs";

const list = (x) => (x === undefined ? [] : [].concat(x));
const FORGE = "vision"; // the website's id for the step in the Mystic Forge, which isn't an achievement
const FORGE_ID = 0; // the module's ids are numbers

/** The website's data with a number for every id, so that step keys are the same everywhere. */
export function readVision(folder) {
  const vision = readData(folder, "vision-data.js");
  for (const c of vision.collections) {
    if (c.steps.some((s) => list(s.waits).some((w) => String(w).split(":")[0] === FORGE))) throw new Error("A step waits for the Mystic Forge; vision.mjs has to rename that too");
    if (c.achievementId === FORGE) c.achievementId = FORGE_ID;
    if (!Number.isInteger(c.achievementId)) throw new Error(`"${c.achievementId}" is no id for ${c.name}`);
  }
  vision.notes = Object.fromEntries(Object.entries(vision.notes).map(([key, note]) => [key.replace(`${FORGE}:`, `${FORGE_ID}:`), note]));
  return vision;
}

/** Adds it to the route data and the notes. Run this after the corrections, which are about the weapons. */
export function addVision(data, notes, vision) {
  const visions = vision.collections.filter((c) => c.name.startsWith("Visions of ")).map((c) => c.achievementId);
  const step = (c, { group, gone, ...s }) => ({
    ...s,
    ...(group ?? c.group ? { groups: list(group ?? c.group) } : {}),
    // Done once one of these achievements is open. The Trance Stone opens all the Visions.
    ...(gone === "unlocked" ? { gone: [c.achievementId, ...(s.bit === "trance" ? visions : [])] } : {}),
  });
  const collections = vision.collections.map(({ group, steps, ...c }) => ({ ...c, steps: steps.map((s) => step({ ...c, group }, s)) }));
  data.weapons.push({ weapon: vision.weapon, gen: 0, collections });

  for (const [target, place] of Object.entries(vision.places)) {
    const known = data.places[target];
    if (known && (known.area !== place.area || known.waypoint !== place.waypoint)) throw new Error(`${target} is in ${known.area} for the weapons and in ${place.area} for Vision`);
    data.places[target] = { ...known, ...place };
  }
  Object.assign(notes, vision.notes);

  const { groups, counted, gates } = vision;
  data.vision = { groups, counted, gates, materials: vision.materials.map(([name, per]) => ({ name, per })) };
}
