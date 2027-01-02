// The legendary accessories and the backpack Ad Infinitum, from the website's vision-data.js,
// aurora-data.js and infinitum-data.js, each as one more "weapon". Its stages are what has to come
// one after the other, and the last ends in the Mystic Forge.
import { readData } from "./website.mjs";

const list = (x) => (x === undefined ? [] : [].concat(x));

/** The website's data with a number for every id, so that step keys are the same everywhere. */
export const readAccessories = (folder) => ["vision", "aurora", "infinitum"].map((name) => read(folder, name));

function read(folder, name) {
  const accessory = readData(folder, `${name}-data.js`);
  // The website calls the step in the Mystic Forge by the accessory's name. The achievement for having it will do.
  const forge = accessory.collections.at(-1);
  if (forge.achievementId !== name || forge.steps.length !== 1) throw new Error(`The last collection of ${name} isn't the Mystic Forge any more`);
  const made = Number(forge.steps[0].doneBy);
  for (const c of accessory.collections) {
    if (c.steps.some((s) => list(s.waits).some((w) => String(w).split(":")[0] === name))) throw new Error(`A step waits for the Mystic Forge; accessories.mjs has to rename that too`);
    if (c === forge) c.achievementId = made;
    if (!Number.isInteger(c.achievementId)) throw new Error(`"${c.achievementId}" is no id for ${c.name}`);
  }
  accessory.notes = Object.fromEntries(Object.entries(accessory.notes).map(([key, note]) => [key.replace(`${name}:`, `${made}:`), note]));
  return { ...accessory, made };
}

/** Adds them to the route data and the notes. Run this after the corrections, which are about the weapons. */
export function addAccessories(data, notes, accessories) {
  const groups = accessories.flatMap((a) => a.groups.map((g) => g.id));
  if (new Set(groups).size < groups.length) throw new Error("Two accessories have a group with the same id");
  data.accessories = accessories.map((a) => add(data, notes, a));
}

function add(data, notes, accessory) {
  const visions = accessory.collections.filter((c) => c.name.startsWith("Visions of ")).map((c) => c.achievementId);
  const step = (c, { group, gone, ...s }) => ({
    ...s,
    ...(group ?? c.group ? { groups: list(group ?? c.group) } : {}),
    // Done once one of these achievements is open. The Trance Stone opens all the Visions.
    ...(gone === "unlocked" ? { gone: [c.achievementId, ...(s.bit === "trance" ? visions : [])] } : {}),
  });
  const collections = accessory.collections.map(({ group, steps, ...c }) => ({ ...c, steps: steps.map((s) => step({ ...c, group }, s)) }));
  data.weapons.push({ weapon: accessory.weapon, gen: 0, collections });

  for (const [target, place] of Object.entries(accessory.places)) {
    const known = data.places[target];
    if (known && (known.area !== place.area || known.waypoint !== place.waypoint)) throw new Error(`${target} is in ${known.area} already, and in ${place.area} for ${accessory.weapon}`);
    data.places[target] = { ...known, ...place };
  }
  Object.assign(notes, accessory.notes);

  const { weapon: name, made, groups, counted, gates, materials, text } = accessory;
  return { name, made, groups, counted, gates, materials: materials.map(([name, per]) => ({ name, per })), text };
}
