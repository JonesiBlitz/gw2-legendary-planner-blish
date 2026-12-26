// Things that are fetched on one map and handed in on another, where the website's data only
// has the hand-in: "Give a Black Pearl to Peneloopee" sent you to Lion's Arch without one.
//
// Each becomes a stop of its own, the way the website does it for crafts (extraStops.mjs
// there): a step that isn't part of the achievement and goes once the steps it is `for` are
// done. Sources are the wiki's pages for the items.
//
//   for:   the steps that use it
//   needs: what fetching it takes
//   at:    where those steps are done, if the data has them at the place of the item

const GARDEN = "Hidden Garden";
const ORR = "Only while The Dreamer I is unlocked.";
const KUDZU = "Only while Kudzu III is unlocked.";

const STOPS = [
  { weapon: "The Dreamer", part: 1, item: "Black Pearl", for: ["Quaggan Love"], target: "The Wreck of the Golden Vanity",
    note: `Kill Risen until one drops a Black Pearl. Any Risen in Orr can drop it, so you can also do this at your other stops there. ${ORR}` },
  { weapon: "The Dreamer", part: 1, item: "Shiny Orb", for: ["Love of Shinies"], target: "The Wreck of the Golden Vanity",
    note: `Take it from the glowing orb above the wreck in Cursed Shore. ${ORR}` },
  { weapon: "The Dreamer", part: 1, item: "Stein of Ancient Deldrimor Ale", for: ["True Love of the Dwarves"], target: "Arcanist Vance",
    note: "Buy from Arcanist Vance in the ruins of the Granite Citadel in Dredgehaunt Cliffs, after helping him study the dwarven relics." },
  { weapon: "The Dreamer", part: 1, item: "Red Iris Flower", for: ["Love of an Ascalonian Girl"], target: "Urban Battleground Fractal", at: "Stronghold of Ebonhawke",
    note: "Pick it at the end of the Urban Battleground Fractal, among the arrow carts." },
  { weapon: "Nevermore", part: 4, item: "Red Iris Flower", for: ["Bring the Red Iris Flower to Rest"], target: "Urban Battleground Fractal", at: "The Viewing Hill",
    note: "Pick it at the end of the Urban Battleground Fractal, among the arrow carts." },

  { weapon: "Incinerator", part: 3, item: "Mordrem Thrasher Gas Bladder", for: ["Unstable Miasma"], target: "Mordrem Vinewrath",
    note: "Get 2 Pieces of Mordrem Thrasher Gas Bladder from the Champion Mordrem Mangler (the middle lane of the Vinewrath) or the Champion Mordrem Thrasher in The Silverwastes, then double-click to combine them. With Mordrem Bladder Extraction Devices one Vinewrath event can be enough." },

  { weapon: "Kudzu", part: 3, item: "Fish Carcass", for: ["Fertilized with a Fish Carcass"], target: "Shark",
    note: "Kill sharks in Viathan's Arm in Kessex Hills until one drops it. Sharks, drakes and tuna in Sawtooth Bay, Southsun Cove, drop it too." },
  { weapon: "Kudzu", part: 3, item: "Cow Pie", for: ["Fertilized with Cow Pies"], target: "Altar Brook Vale",
    note: `Pick up a cow pie at Altar Brook Vale in Queensdale. There are more in Diessa Plateau. ${KUDZU}` },
  { weapon: "Kudzu", part: 3, item: "Tequatl's Bone Meal", for: ["Fertilized with Tequatl's Bone Meal"], target: "Tequatl the Sunless", at: GARDEN,
    note: "Defeat Tequatl the Sunless in Sparkfly Fen." },
  { weapon: "Kudzu", part: 3, item: "Megalodon Bone Meal", for: ["Fertilized with Megalodon Bone Meal"], target: "Champion Risen Megalodon", at: GARDEN,
    note: `Kill a Champion Risen Megalodon in Terzetto Bay in Straits of Devastation, or in the Mausollus Sea in Cursed Shore. ${KUDZU}` },
  { weapon: "Kudzu", part: 3, item: "High Wizard's Bone Meal", for: ["Fertilized with the High Wizard's Bone Meal"], target: "Risen High Wizard", at: GARDEN,
    note: "Kill the Risen High Wizard at the Gates of Arah in Cursed Shore." },
  { weapon: "Kudzu", part: 3, item: "Royal Bone Meal", for: ["Fertilized with Royal Bone Meal"], target: "Champion Risen King", at: GARDEN,
    note: `Kill the Champion Risen King in the Royal Tombs in Cursed Shore. The events start when you talk to Explorer Loana outside the Reliquary Vault, who appears every 30 to 60 minutes. ${KUDZU}` },
  { weapon: "Kudzu", part: 3, item: "Giant Bone Meal", for: ["Fertilized with Giant Bone Meal"], target: "Veteran Risen Giant", at: GARDEN,
    note: `Kill a Veteran Risen Giant in Cursed Shore. Several come with the Risen High Wizard at the Gates of Arah. ${KUDZU}` },

  // Five empty buckets, four of them filled on the way. The Cluster of Waves is next to the garden.
  { weapon: "Kudzu", part: 3, item: "Water Bucket", target: "Milton Book", at: GARDEN,
    for: ["Watered with Oasis Water", "Watered with Pure Grove Water", "Watered with Ancient Waters of Hope", "Watered with Mineral Water", "Watered with the Cluster of Waves"],
    usedBy: ["Bucket of Oasis Water", "Bucket of Pure Grove Water", "Bucket of the Ancient Waters of Hope", "Bucket of Mineral Water", "Watered with the Cluster of Waves"],
    note: "Buy five from Milton Book in Gendarran Fields for karma, after finishing his heart: one for each kind of water. They don't stack." },
  { weapon: "Kudzu", part: 3, item: "Bucket of Oasis Water", for: ["Watered with Oasis Water"], target: "Uplands Oasis",
    note: "Stand in the pool under the waterfall north of the farm at Uplands Oasis in Dry Top with an empty Water Bucket, and fill it." },
  { weapon: "Kudzu", part: 3, item: "Bucket of Pure Grove Water", for: ["Watered with Pure Grove Water"], target: "The House of Aife",
    note: "From Ronan's Waypoint in The Grove go north into the small pond, through the underwater tunnel, to the big stone fountain. Fill an empty Water Bucket there." },
  { weapon: "Kudzu", part: 3, item: "Bucket of the Ancient Waters of Hope", for: ["Watered with Ancient Waters of Hope"], target: "Hope Falls",
    note: "Swim under the falling water at Hope Falls in Malchor's Leap with an empty Water Bucket, and fill it." },
  { weapon: "Kudzu", part: 3, item: "Bucket of Mineral Water", for: ["Watered with Mineral Water"], target: "Driftglass Springs",
    note: "Stand near the pools at Driftglass Springs, west of Steampipe Steading in Southsun Cove, with an empty Water Bucket, and fill it." },
];

const slug = (item) => item.toLowerCase().replace(/[^a-z0-9]+/g, "-");

/** Adds the stops, their notes, and what needs them. Throws when one no longer fits the data. Answers how many it added. */
export function addStops({ weapons }, notes) {
  let added = 0;
  for (const { weapon, part, item, target, at, note, ...stop } of STOPS) {
    const collections = weapons.find((w) => w.weapon === weapon).collections.filter((c) => c.part === part);
    const find = (name) => {
      const found = collections.flatMap((collection) => collection.steps.filter((s) => s.name === name).map((step) => ({ collection, step })));
      if (found.length !== 1) throw new Error(`${weapon} ${part} has ${found.length} steps called ${name}, for ${item}`);
      return found[0];
    };
    const served = stop.for.map(find);
    const { collection } = served[0];
    if (served.some((s) => s.collection !== collection)) throw new Error(`${item} is for steps of more than one collection`);
    if (at) for (const { step } of served) step.target = at;
    if (collection.steps.some((s) => s.name === item)) continue; // the website has it by now
    collection.steps.push({ bit: slug(item), name: item, target, needs: [], for: served.map((s) => s.step.bit) });
    notes[`${collection.achievementId}:${slug(item)}`] = { note };
    added++;
  }
  // Once all of them are there: a stop can need another one (the empty bucket).
  for (const { weapon, part, item, usedBy, ...stop } of STOPS) {
    const steps = weapons.find((w) => w.weapon === weapon).collections.filter((c) => c.part === part).flatMap((c) => c.steps);
    for (const name of usedBy ?? stop.for) {
      const { needs } = steps.find((s) => s.name === name);
      if (!needs.some((n) => n.name === item)) needs.push({ name: item, how: null });
    }
  }
  return added;
}
