// Records what the website's JavaScript planner answers, for the C# tests to match.
//
//   node tools/make-golden.mjs [website folder]
//
// Each file in tests/LegendaryPlanner.Tests/Golden holds one case: a JSON line with
// the input, then the whole plan as text, one line per trip, stop or preparation.
import { mkdirSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import { availableParallelism } from "node:os";
import { join } from "node:path";
import { fileURLToPath } from "node:url";
import { Worker, isMainThread, parentPort, workerData } from "node:worker_threads";
import { addNeeds, nameCrafts } from "./more-needs.mjs";
import { movePlaces } from "./more-places.mjs";
import { addStops } from "./more-stops.mjs";
import { addVision, readVision } from "./vision.mjs";
import { REPO, importCore, importWeb, readData, websiteFolder } from "./website.mjs";

const folder = isMainThread ? websiteFolder() : workerData.folder;
const { plan, byAction } = await importCore(folder);
const { visionLeft, visionMaterials } = await importWeb(folder, "legendary-vision.js");
const data = readData(folder, "legendary-data.js");
// The same corrections as the module's data, so both planners get the same.
const notes = readData(folder, "notes-data.js");
addStops(data, notes);
addNeeds(data.weapons);
movePlaces(data);
nameCrafts(data.weapons, notes);
const vision = readVision(folder);
addVision(data, notes, vision);

// What web/legendary.js does before it calls the planner (stepsLeft and remaining).
function input({ weapons: names, progress, ticks, off = [] }) {
  const byId = new Map(progress.map((a) => [a.id, a]));
  const ticked = new Set(ticks);
  const stepsLeft = (c) => {
    const mine = byId.get(c.achievementId);
    if (mine?.done) return [];
    const done = new Set(mine?.bits ?? []);
    const had = (bit) => done.has(bit) || ticked.has(`${c.achievementId}:${bit}`);
    return c.steps.filter((s) => !had(s.bit) && !s.for?.every(had));
  };
  const started = [];
  const weapons = [];
  for (const w of data.weapons.filter((w) => w.weapon !== vision.weapon)) {
    if (!names.includes(w.weapon)) continue;
    const collections = w.collections.map((c) => {
      const steps = stepsLeft(c);
      if (steps.length < c.steps.length || byId.get(c.achievementId)?.unlocked) started.push(c.achievementId);
      return { ...c, steps: steps.map((s) => ({ ...s })) };
    });
    if (collections.some((c) => c.steps.length)) weapons.push({ weapon: w.weapon, collections });
  }
  if (names.includes(vision.weapon)) {
    const { collections } = visionLeft(vision, byId, ticked, new Set(off));
    started.push(...collections.map((c) => c.achievementId)); // nothing of it is unlocked at Hobbs
    if (collections.some((c) => c.steps.length)) weapons.push({ weapon: vision.weapon, collections });
  }
  return { weapons, started };
}

/** What the website's card for Vision says. */
function card({ progress, ticks, off }) {
  const byId = new Map(progress.map((a) => [a.id, a]));
  const { left, groups, kneels } = visionLeft(vision, byId, new Set(ticks), new Set(off));
  return { left, kneels: kneels.done, groups: groups.map((g) => `${g.id} ${g.state} ${g.left}/${g.total}`), materials: visionMaterials(vision, groups).map(([name, count]) => `${count} ${name}`) };
}

const serves = (list) => list.map((s) => `${s.weapon}/${s.part}`).join(", ");
const listing = (l) => `${l.weapon}/${l.part} | ${l.steps.map((s) => s.key).join(" ")} | ${byAction(l.steps).map(([verb, names]) => `${verb}: ${names}`).join(" · ")}`;

function text({ summary, trips, atTheEnd }) {
  const lines = [
    `summary weapons=${summary.weapons} stops=${summary.visitsAligned}/${summary.visitsSeparately} minimum=${summary.visitsMinimumPossible} trips=${summary.tripsAligned}/${summary.tripsSeparately}`,
  ];
  for (const t of trips) {
    lines.push(`trip ${t.area}`);
    lines.push(...t.finish.map((l) => `  finish ${listing(l)}`));
    if (t.unlock.length) lines.push(`  unlock ${serves(t.unlock)}`);
    lines.push(...t.make.map((l) => `  make ${listing(l)}`));
    for (const s of t.stops)
      lines.push(
        `  stop ${s.target}${s.returnVisit ? " (return)" : ""} | ${s.waypoint ?? "-"} ${s.code ?? "-"} | ${serves(s.serves)} | ${s.steps.map((x) => x.key).join(" ")} | ${s.bring.map((b) => (b.how ? `${b.name} (${b.how})` : b.name)).join(", ")}`,
      );
  }
  lines.push(...atTheEnd.map((l) => `end ${listing(l)}`));
  return lines.join("\n");
}

// ── Cases ───────────────────────────────────────────────────────────────────

let seed = 20;
const random = () => (seed = (seed * 48271) % 2147483647) / 2147483647;

/** Made-up account progress: some collections finished, some part way, some hand ticks. */
function someProgress(names) {
  const progress = [];
  const ticks = [];
  for (const w of data.weapons.filter((w) => names.includes(w.weapon)))
    for (const c of w.collections) {
      const roll = random();
      const bits = c.steps.filter((s) => typeof s.bit === "number" && random() < 0.4).map((s) => s.bit);
      if (roll < 0.15) progress.push({ id: c.achievementId, done: true });
      else if (roll < 0.5) progress.push({ id: c.achievementId, done: false, bits, unlocked: true });
      else if (roll < 0.6) progress.push({ id: c.achievementId, done: false, unlocked: true });
      else if (roll < 0.7) progress.push({ id: c.achievementId, done: false, bits });
      for (const s of c.steps) if (random() < 0.1) ticks.push(`${c.achievementId}:${s.bit}`);
    }
  return { progress, ticks };
}

/** The same for Vision, with what only it looks at: counts, masteries and the switches. */
function someVisionProgress(much) {
  const progress = [];
  const ticks = [];
  for (const c of vision.collections.filter((c) => c.achievementId > 0)) {
    const roll = random();
    const bits = c.steps.filter((s) => typeof s.bit === "number" && random() < much).map((s) => s.bit);
    if (roll < much / 2) progress.push({ id: c.achievementId, done: true });
    else if (roll < 0.5) progress.push({ id: c.achievementId, done: false, bits, unlocked: random() < 0.5, current: Math.floor(random() * 3) });
    for (const s of c.steps) if (random() < much / 4) ticks.push(`${c.achievementId}:${s.bit}`);
  }
  if (random() < much) progress.push({ id: -21, done: false, bits: random() < 0.5 ? [0] : [0, 1, 2] });
  return { progress, ticks, off: vision.groups.filter((g) => g.name && random() < 0.25).map((g) => g.id) };
}

const all = data.weapons.map((w) => w.weapon).filter((w) => w !== vision.weapon);
const fresh = { progress: [], ticks: [] };
const cases = all.map((w) => ({ name: `one ${w}`, weapons: [w], ...fresh, runs: 60 }));
for (let i = 1; i <= 12; i++) {
  const weapons = all.filter(() => random() < 0.1 + i * 0.05);
  if (!weapons.length) weapons.push(all[i]);
  cases.push({ name: `mixed ${String(i).padStart(2, "0")}`, weapons, ...someProgress(weapons), runs: 40 });
}
cases.push({ name: "generation 1", weapons: data.weapons.filter((w) => w.gen === 1).map((w) => w.weapon), ...fresh, runs: 30 });
cases.push({ name: "generation 2", weapons: data.weapons.filter((w) => w.gen === 2).map((w) => w.weapon), ...fresh, runs: 600 });
cases.push({ name: "vision", weapons: [vision.weapon], ...fresh, off: [], runs: 60 });
cases.push({ name: "vision with a skyscale", weapons: [vision.weapon], progress: [{ id: 4745, done: true }, { id: -21, done: false, bits: [0, 1] }], ticks: [], off: [], runs: 60 });
for (let i = 1; i <= 6; i++) {
  const weapons = all.filter(() => random() < 0.15);
  const mine = someProgress(weapons);
  const its = someVisionProgress(i * 0.12);
  cases.push({ name: `vision ${i}`, weapons: [...weapons, vision.weapon], progress: [...mine.progress, ...its.progress], ticks: [...mine.ticks, ...its.ticks], off: its.off, runs: 40 });
}
// The one the module really runs for "Select all": same number of tries as the website.
cases.push({ name: "everything", weapons: all, ...fresh, runs: 600 });

// ── Run them, a few at a time ───────────────────────────────────────────────

const out = join(REPO, "tests", "LegendaryPlanner.Tests", "Golden");

if (isMainThread) {
  const shipped = JSON.parse(readFileSync(join(REPO, "src", "LegendaryPlanner", "ref", "route.json"), "utf8"));
  if (JSON.stringify([shipped.weapons, shipped.places]) !== JSON.stringify([data.weapons, data.places])) {
    console.error("The module's data differs from the website's. Run tools/refresh-data.mjs first.");
    process.exit(1);
  }
  rmSync(out, { recursive: true, force: true });
  mkdirSync(out, { recursive: true });
  const cards = Array.from({ length: 60 }, (_, i) => ({ ...someVisionProgress(i / 60) })).map((c) => ({ ...c, card: card(c) }));
  writeFileSync(join(out, "vision-cards.json"), `[\n${cards.map((c) => JSON.stringify(c)).join(",\n")}\n]\n`);
  // Taken from the end, so the longest case starts first.
  const queue = cases.map((_, i) => i);
  const next = () =>
    new Promise((resolve, reject) => {
      if (!queue.length) return resolve();
      const worker = new Worker(fileURLToPath(import.meta.url), { workerData: { folder, index: queue.pop() } });
      worker.on("message", (line) => console.log(line));
      worker.on("error", reject);
      worker.on("exit", (code) => (code ? reject(new Error(`A case failed (${code})`)) : resolve(next())));
    });
  await Promise.all(Array.from({ length: Math.min(6, availableParallelism()) }, next));
} else {
  const { name, ...c } = cases[workerData.index];
  const { weapons, started } = input(c);
  const result = plan(weapons, data.places, { runs: c.runs, started: new Set(started) });
  writeFileSync(join(out, `${name.replace(/[^A-Za-z0-9 -]/g, "")}.txt`), `${JSON.stringify(c)}\n${text(result)}\n`);
  parentPort.postMessage(`${name}: ${result.summary.visitsAligned} stops, ${result.summary.tripsAligned} trips`);
}
