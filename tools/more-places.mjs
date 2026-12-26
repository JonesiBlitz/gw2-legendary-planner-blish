// Where steps are done, where the website's data has the wrong place.
//
// The website gives each step a target (a boss, an event, an NPC), and steps with the same
// target become one stop. That goes wrong when the name isn't one place: "Shark" is in Plains
// of Ashford and in Southsun Cove, and "Defeat the champion" is a different event on every
// map. Each correction below comes from the step's own wiki note; the waypoint is the one the
// note names, or else the nearest one in the game's API.

// Places that are missing, or on the wrong map: target, map, waypoint, its code.
const PLACES = [
  ["Shark", "Kessex Hills", "Overlake Haven Waypoint", "[&BBMAAAA=]"],
  ["Shark (Southsun Cove)", "Southsun Cove", "Camp Karka Waypoint", "[&BNcGAAA=]"],

  ["Champion Ice Drake Broodmother", "Frostgorge Sound", "Skyheight Steading Waypoint", "[&BIECAAA=]"],
  ["Frostmaw", "Lornar's Pass", "Stonescatter Waypoint", "[&BJcBAAA=]"],

  ["Ice Elemental (Snowden Drifts)", "Snowden Drifts", "Snowdrift Haven Waypoint", "[&BLkAAAA=]"],
  ["Ice Elemental (Lornar's Pass)", "Lornar's Pass", "Thunderhorns Waypoint", "[&BOsAAAA=]"],
  ["Ice Elemental (Timberline Falls)", "Timberline Falls", "Iron Veil Waypoint", "[&BFMCAAA=]"],
  ["Ice Elemental (Frostgorge Sound)", "Frostgorge Sound", "Earthshake Waypoint", "[&BHoCAAA=]"],
  ["Ice Elemental (Fireheart Rise)", "Fireheart Rise", "Snow Ridge Camp Waypoint", "[&BCECAAA=]"],
  ["Ice Elemental (Gendarran Fields)", "Gendarran Fields", "Icegate Waypoint", "[&BJMBAAA=]"],
  ["Sector Zuhl", "Timberline Falls", "Foundation 86 Waypoint", "[&BE4CAAA=]"],

  ["Legendary Champawat (Caledon Forest)", "Caledon Forest", "Brigid's Overlook Waypoint", "[&BDgBAAA=]"],
  ["Legendary Champawat (Dredgehaunt Cliffs)", "Dredgehaunt Cliffs", "Sorrow's Embrace Waypoint", "[&BD8FAAA=]"],
  ["Legendary Champawat (Diessa Plateau)", "Diessa Plateau", "Redreave Mill Waypoint", "[&BMYDAAA=]"],
  ["Legendary Champawat (Fields of Ruin)", "Fields of Ruin", "Rosko's Campsite Waypoint", "[&BNgAAAA=]"],
  ["Cascade Descent", "Tangled Depths", "SCAR Camp Waypoint", "[&BAAIAAA=]"],

  ["Veteran Oakheart (Fireheart Rise)", "Fireheart Rise", "Apostate Waypoint", "[&BB0CAAA=]"],
  ["Veteran Longhorn Sheep (Harathi Hinterlands)", "Harathi Hinterlands", "Demetra Waypoint", "[&BKsAAAA=]"],
  ["Veteran Eagle Griffon (Harathi Hinterlands)", "Harathi Hinterlands", "Grey Gritta's Waypoint", "[&BKkAAAA=]"],

  ["Chicken (Queensdale)", "Queensdale", "Vale Waypoint", "[&BPQAAAA=]"],
  ["Raven (Queensdale)", "Queensdale", "Phinney Waypoint", "[&BPMAAAA=]"],

  ["Cereboth Canyon", "Kessex Hills", "Cereboth Waypoint", "[&BBIAAAA=]"],
  ["Fort Salma", "Kessex Hills", "Fort Salma Waypoint", "[&BAMAAAA=]"],
  // Both steps count in Orr; Sparkfly Fen, where it was, isn't Orr.
  ["Champion Risen Megalodon", "Straits of Devastation", "Underbelly Waypoint", "[&BFkGAAA=]"],
  ["Veteran Fleshreaver", "Fireheart Rise", "Switchback Waypoint", "[&BB8CAAA=]"],
  ["Branded Human", "Blazeridge Steppes", "Tumok's Waypoint", "[&BPsBAAA=]"],
  // Anywhere on the map while the sandstorm blows.
  ["Sandstorm!", "Dry Top", null, null],
];

// Steps that belong at another target: weapon, stage, step, target.
const MOVES = [
  ["Kamohoali'i Kotaki", 1, "Sawtooth Shark Tooth", "Shark (Southsun Cove)"],

  ["Bolt", 3, "Bottle of Oola Energy", "Old Oola Lab"],
  ["Chuka and Champawat", 3, "Frostgorge Leopard Refuge Sign", "Champion Ice Drake Broodmother"],
  ["Kraitkin", 3, "Mire Sea Talisman", "Restless Deeps"],
  ["Kraitkin", 3, "Wrathwave Deeps Talisman", "Splintered Coast"],
  ["The Flameseeker Prophecies", 3, "Frostmaw's End", "Frostmaw"],

  ["Frostfang", 3, "Snowden Living Ice", "Ice Elemental (Snowden Drifts)"],
  ["Frostfang", 3, "Lornar's Living Ice", "Ice Elemental (Lornar's Pass)"],
  ["Frostfang", 3, "Timberline Living Ice", "Ice Elemental (Timberline Falls)"],
  ["Frostfang", 3, "Frostgorge Living Ice", "Ice Elemental (Frostgorge Sound)"],
  ["Frostfang", 3, "Fireheart Living Ice", "Ice Elemental (Fireheart Rise)"],
  ["Frostfang", 3, "Gendarran Living Ice", "Ice Elemental (Gendarran Fields)"],
  ["Frostfang", 3, "Sector Zuhl Ice Shavings", "Sector Zuhl"],
  // The world boss, not any ice elemental.
  ["Frostfang", 3, "Ice Elemental Residue", "Champion Svanir Shaman Chief"],
  ["Meteorlogicus", 1, "Icy Rime", "Champion Svanir Shaman Chief"],
  ["Incinerator", 3, "Icy Core", "Champion Svanir Shaman Chief"],

  ["Chuka and Champawat", 1, "Hunter's Journal: Entry 4", "Legendary Champawat (Caledon Forest)"],
  ["Chuka and Champawat", 1, "Hunter's Journal: Entry 10", "Legendary Champawat (Dredgehaunt Cliffs)"],
  ["Chuka and Champawat", 1, "Hunter's Journal: Entry 13", "Legendary Champawat (Diessa Plateau)"],
  ["Chuka and Champawat", 1, "Hunter's Journal: Entry 18", "Legendary Champawat (Fields of Ruin)"],

  ["Rodgort", 3, "Burn a Fireheart Rise Oakheart", "Veteran Oakheart (Fireheart Rise)"],
  ["Rodgort", 3, "Burn a Fireheart Rise Black Bear", "Veteran Oakheart (Fireheart Rise)"],
  ["Rodgort", 3, "Burn a Harathi Hinterlands Longhorn", "Veteran Longhorn Sheep (Harathi Hinterlands)"],
  ["Rodgort", 3, "Burn a Harathi Hinterlands Eagle Griffon", "Veteran Eagle Griffon (Harathi Hinterlands)"],

  ["Howler", 1, "Chicken Pelt", "Chicken (Queensdale)"],
  ["Howler", 1, "Raven Feather", "Raven (Queensdale)"],

  ["Twilight", 3, "Cereboth's Darkness", "Cereboth Canyon"],
  ["Kudzu", 1, "Crimson Sunflower", "Craze's Folly"],
  // One of the gardens its note lists, and the one The Dreamer goes to.
  ["Kudzu", 3, "Unbreakable Garden Trowel", "Pirate Vintner"],
  ["The Flameseeker Prophecies", 3, "The Ruins of Fort Salma", "Fort Salma"],
  ["The Juggernaut", 3, "Phytotoxic Ooze", "Crimson Great Jungle Wurm"],
  // The fog is there until the Lady in White is defeated.
  ["Meteorlogicus", 1, "Fog's Damp", "Lady in White"],
];

/** Puts the steps where they are done; throws when a correction no longer fits the data. Answers how many it changed. */
export function movePlaces({ weapons, places }) {
  let changed = 0;
  for (const [target, area, waypoint, code] of PLACES) {
    const old = places[target];
    if (old?.area === area && old.waypoint === waypoint) continue;
    places[target] = { zone: area, area, waypoint, code };
    changed++;
  }
  for (const [weapon, part, name, target] of MOVES) {
    const found = weapons.find((w) => w.weapon === weapon).collections.filter((c) => c.part === part).flatMap((c) => c.steps).filter((s) => s.name === name);
    if (found.length !== 1) throw new Error(`${weapon} ${part} has ${found.length} steps called ${name}`);
    if (!places[target]) throw new Error(`No place for ${target}, where ${name} should be`);
    if (found[0].target === target) continue;
    found[0].target = target;
    changed++;
  }
  const used = new Set(weapons.flatMap((w) => w.collections.flatMap((c) => c.steps.map((s) => s.target))));
  for (const [target] of PLACES) if (!used.has(target)) throw new Error(`No step is done at ${target}`);
  for (const target of Object.keys(places)) if (!used.has(target)) delete places[target];
  return changed;
}
