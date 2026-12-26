// What steps need first, where the website's data doesn't say so.
//
// The website reads this from links on the wiki pages, and misses it where a note only
// describes the item ("throw a trickster's pie") or doesn't link it. Each rule below comes
// from the step's own wiki note, or from the item's recipe in the game's API.
//
// It also says "Buy" for things whose recipe you buy; see nameCrafts.
//
// A rule: weapon, stage, which steps, and what they need: step names, or a pattern for them.
//   item:  something to bring that isn't a step of the collection
//   after: steps to finish first that give you nothing to bring

const RULES = [
  ["Frostfang", 1, /^Distilled Essence of (.+)$/, { needs: ["Essence of $1"] }],

  ["Quip", 1, /^Birding with /, { needs: ["Jar of Harpy Pheromones"] }],
  ["Quip", 1, /^(No Respect for You|Soil the Cleansed|Clear the (Temple|Stage|Chamber))$/, { item: { name: "Piece of Candy Corn", how: "at least 5" } }],
  ["Quip", 3, /^Prank (Tequatl|the Claw of Jormag|the \w+ Great Jungle Wurm|the Karka Queen|Otyugh|Drakin Cinderspire|the Sand Giant|a Risen Giant|Old Tom|the Jade Maw)$/, { needs: ["Trickster's Cream Pie"] }],
  ["Quip", 3, /^Prank (Queen Jennah|Smodur|Knut|the Pale Tree|the Arcane Council|the Skritt King|Kiel|Evon Gnashblade|the Voice of Koda|Lawson Marriner)$/, { needs: ["Confetti Pouch"] }],
  ["Quip", 3, /^Trickery of /, { item: { name: "Superior Sigil of Mischief", how: null } }],

  ["HOPE", 1, /^Filtered Honey$/, { needs: ["Raw Honey"] }],
  ["HOPE", 1, /^Vial of Potent Hylek Poison$/, { needs: ["Deadly Nightshade", "Mosquito Blood", "Hylek Dart Poison Gland"] }],
  ["HOPE", 1, /^Vial of Healing Breath$/, { needs: ["Michotl Tribe's Herbs", "Jar of Wurmswort", "Filtered Honey", "Mamnoon Aloe"] }],
  ["HOPE", 1, /^Sun God's Breath Flask$/, { needs: ["Fire Bug Larva", "Sun God's Vial", "Frog's Breath", "Bloomhunger Sap"] }],
  ["HOPE", 3, /^Experimental Reactor$/, { needs: ["Damaged Reactor Housing", "Golem Capacitor", "Old Tom's New Reactor", "Aspect Elemental Reactor", "Aetherized Capacitor"] }],
  ["HOPE", 3, /^Perpetual Energy Coil$/, { needs: ["Energized Branded Crystal", "Experimental Reactor", "Infinitely Spiraled Device", "Sabotaged Weapon Parts"] }],
  ["HOPE", 3, /^Alkaline Solution$/, { needs: ["Charged Auric Particles", "Golden Oxide Compound", "Ley-Line Mercuric Compound", "Nuhoch Saliva"] }],
  ["HOPE", 4, /^(Fleshreaver's|Karka Queen's|Fleshgrazer's) Magic$/, { needs: ["Dwarven Spell Trap"] }],
  ["HOPE", 4, /^Charged Dwarven Spell Trap$/, { needs: [/^(Fleshreaver's|Karka Queen's|Fleshgrazer's) Magic$/] }],
  ["HOPE", 4, / Soul Energy$/, { needs: ["Soul Battery Fragment"] }],
  ["HOPE", 4, /^Energized Soul Battery Fragment$/, { needs: [/ Soul Energy$/] }],
  ["HOPE", 4, / Ichor$/, { after: ["Ichor Extraction Technique"] }],
  ["HOPE", 4, /^(Gargantula|(Toxic|Canyon|Enraged) Spider Queen)'s Venom$/, { after: ["Spider Venom Extraction Technique"] }],
  ["HOPE", 4, /^(Mushroom Emperor's Volatile Spores|Bloodsucker Enzymes|Beetle Juice|Frothy Troll Saliva|Malodorous Mucus|Salivary Stone)$/, { needs: ["M-PEC"] }],
  ["HOPE", 4, /^Concentrated Maguuma Bacteria$/, { needs: ["Mushroom Emperor's Volatile Spores", "Beetle Juice"] }],
  ["HOPE", 4, /^(Blademaster|Axemaster|Stavemaster|Mordremoth)'s Core$/, { needs: ["Incomplete Catalytic Converter"] }],

  ["The Bifrost", 1, /^The Jotun Star$/, { needs: [/^The .+ Star Fragment$/] }],

  ["The Juggernaut", 3, /^Tiny Chromatic Ooze$/, { needs: [/^House a /] }],
  ["The Juggernaut", 3, /^Mystic Chromatic Ooze$/, { needs: [/^(Intoxicated|Expanding|Inscrutable|Incubated|Stimulated|Experimental|Disgruntled) Ooze$/] }],

  ["The Minstrel", 3, /^Ode to /, { after: ["Learn the Minstrel's Song"] }],

  ["The Flameseeker Prophecies", 3, /^(?!The Flameseeker Prophecies Vol|Perfected Shield)/, { item: { name: "Anthology of Heroes", how: "buy" } }],

  ["The Dreamer", 3, /^(Ventari's Dream|Dream of Ancient Orr|Scarlet's Dream)$/, { item: { name: "Superior Sigil of Dreams", how: null } }],

  ["Nevermore", 4, /^Chaos Treatment$/, { needs: ["Raven Egg"] }],
  ["Nevermore", 4, /^Tamed Spirit$/, { after: [/^(Bring the .+ to Rest|Friend of |Power over |Embody |Bow to Raven)/] }],

  ["Chuka and Champawat", 1, /^Completed Hunter's Journal$/, { after: [/^Hunter's Journal: Entry /] }],
  // Tiger tracks only show up once the entry before is written.
  ["Chuka and Champawat", 1, /^Hunter's Journal: Entry 1$/, { needs: ["Hunter's Journal"] }],
  ...Array.from({ length: 18 }, (_, i) => ["Chuka and Champawat", 1, new RegExp(`^Hunter's Journal: Entry ${i + 2}$`), { after: [`Hunter's Journal: Entry ${i + 1}`] }]),
  ["Chuka and Champawat", 3, /^Naturalist's Journal: Entry /, { needs: ["Naturalist's Journal"] }],
  ["Chuka and Champawat", 3, /^Naturalist's Journal: Entry 9$/, { after: ["Naturalist's Journal: Entry 8"] }],
  ["Chuka and Champawat", 3, /^Naturalist's Journal: Entry 15$/, { after: [/^Naturalist's Journal: Entry (\d|1[0-4])$/] }],
  ["Chuka and Champawat", 3, /^Completed Naturalist's Journal$/, { after: [/^Naturalist's Journal: Entry /] }],

  ["Astralaria", 3, /^Wondrous Compass$/, { needs: ["Elder Dragons and Star Navigation Theories Vol. III"] }],
  ["Astralaria", 3, /^Meteorite Ingot$/, { needs: ["Ultrahot Sphere"] }],
  ["Astralaria", 3, /^Rune Enchanted Rings$/, { needs: ["Pact Airship Strut", "Divinity's Reach's Garden Rings", "Meteorite Ingot"] }],
  ["Astralaria", 3, /^Runed Sphere Casing$/, { needs: ["Tail of the Star God Fragment"] }],
  ["Astralaria", 4, /^Star Charter's Bag$/, { needs: ["Krait Oil", "Swamp-Cured Leather", "Soft Fur"] }],
  ["Astralaria", 4, /^Counterweighting Mechanism$/, { needs: ["Weighted Golem Cube"] }],
  ["Astralaria", 4, /^Finely Tuned Watchwork Mechanism$/, { needs: ["Tuning Instruments", "Watchwork Pivots"] }],
  ["Astralaria", 4, /^Tyrian Constellation Almanac$/, { needs: [/^(Human|Charr|Norn) Constellation Chapter$/] }],
  ["Astralaria", 4, /^Human Constellation Chapter$/, { needs: [/^Star Chart: (Eye of Grenth|Gnarl of Melandru|Hounds of Balthazar|Kormir's Scales of Order)$/] }],
  ["Astralaria", 4, /^Charr Constellation Chapter$/, { needs: [/^Star Chart: (Cauldron|Unnamed Soldier|Siege Devourer|Claw of the Khan-Ur)$/] }],
  ["Astralaria", 4, /^Norn Constellation Chapter$/, { needs: [/^Star Chart: Great Spirit /] }],
  ["Astralaria", 4, /^Magic of the Elder Dragons$/, { needs: [/^(Zhaitan|Jormag|Kralkatorrik|Mordremoth)'s Magic$/] }],
  ["Astralaria", 4, /^Power of the Ley Lines$/, { needs: ["Ley-Line Hub Energy", "Ley-Line Stream Energy", "Exalted Energy", "Ley-Line Font Energy"] }],
  ["Astralaria", 4, /^Energy of the Mists$/, { needs: ["Whisper of Jade Wind", "Memory of the Ages", "Echo of the Foefire", "Tomb of the Primeval Kings Fragment"] }],

  ["Incinerator", 1, /^Lump of Aluminum$/, { needs: ["Jar of Lye", "Bauxite Ore"] }],
  ["Incinerator", 1, /^Lump of Beryllium Copper$/, { needs: ["Pile of Beryl Dust"] }],
  ["Incinerator", 1, /^Lump of Aluminum Bronze$/, { needs: ["Lump of Aluminum"] }],
  ["Incinerator", 1, /^Lump of Invar$/, { needs: ["Nickel Ore"] }],
  ["Incinerator", 1, /^Lump of Mizin$/, { needs: ["Zinc Ore"] }],

  ["Kraitkin", 3, /^Krait Focusing Crystal$/, { needs: ["Humming Krait Crystal"] }],
];

/** Adds the rules to the data; throws when one no longer fits it. Answers how many it added. */
export function addNeeds(weapons) {
  let added = 0;
  for (const [weapon, part, which, { needs = [], after = [], item }] of RULES) {
    const rule = `${weapon} ${part} ${which}`;
    const steps = weapons.find((w) => w.weapon === weapon).collections.filter((c) => c.part === part).flatMap((c) => c.steps);
    const users = steps.filter((s) => which.test(s.name));
    if (!users.length) throw new Error(`No step for the rule ${rule}`);
    for (const step of users) {
      const add = (name, more) => {
        if (step.needs.some((n) => n.name === name)) return;
        step.needs.push({ name, how: null, ...more });
        added++;
      };
      const named = (wanted) => {
        const name = typeof wanted === "string" ? wanted.replace("$1", () => step.name.match(which)[1]) : wanted;
        const found = steps.filter((s) => (typeof name === "string" ? s.name === name : name.test(s.name)));
        if (!found.length) throw new Error(`${rule} needs ${name}, which isn't a step`);
        return found.map((s) => s.name);
      };
      for (const name of needs.flatMap(named)) add(name);
      for (const name of after.flatMap(named)) add(name, { after: true });
      if (item) add(item.name, item);
    }
    // The planner drops one of two steps that need each other, which would hide a wrong rule.
    // (It never waits for a "Completed ..." journal: the entries only mention it.)
    const byName = new Map(steps.map((s) => [s.name, s]));
    const reaches = (from, to, seen = new Set()) =>
      !seen.has(from) && seen.add(from) && from.needs.some((n) => n.name !== from.name && !n.name.startsWith("Completed ") && byName.has(n.name) && (n.name === to.name || reaches(byName.get(n.name), to, seen)));
    for (const s of users) if (reaches(s, s)) throw new Error(`${rule}: ${s.name} ends up needing itself`);
  }
  return added;
}

/** "Purchase the recipe for this jar" is something to craft, not to buy. Answers which steps it corrected. */
export function nameCrafts(weapons, notes) {
  const steps = weapons.flatMap((w) => w.collections.flatMap((c) => c.steps.map((step) => ({ step, note: notes[`${c.achievementId}:${step.bit}`]?.note ?? "" }))));
  const wrong = steps.filter(({ step, note }) => step.verb === "Buy" && /^purchase (the|this) recipe/i.test(note)).map((s) => s.step);
  for (const step of wrong) step.verb = "Buy the recipe and craft";
  return wrong.map((s) => s.name);
}
