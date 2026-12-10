// Builds Docs/proposal/Proposal.docx. Run from the scratchpad (where docx is installed).
const fs = require('fs');
const path = require('path');
const {
  Document, Packer, Paragraph, TextRun, HeadingLevel, AlignmentType, ImageRun, Table, TableRow,
  TableCell, WidthType, ShadingType, BorderStyle, LevelFormat, PageBreak, TableOfContents,
  Footer, PageNumber, Header, TabStopType,
} = require('docx');

const ROOT = 'E:/Thesis/Docs/proposal';
const FIG = path.join(ROOT, 'figures');
const FONT = 'Arial';
const MONO = 'Consolas';
const TEXT_W = 9026; // A4 width 11906 minus 2 x 1440 margins

// ---------------------------------------------------------------- text helpers
// Inline markup: **bold**, *italic*, `code`.
function runs(text, base = {}) {
  const out = [];
  const re = /(\*\*[^*]+\*\*|`[^`]+`|\*[^*]+\*)/g;
  let last = 0, m;
  while ((m = re.exec(text)) !== null) {
    if (m.index > last) out.push(new TextRun({ text: text.slice(last, m.index), ...base }));
    const t = m[0];
    if (t.startsWith('**')) out.push(new TextRun({ text: t.slice(2, -2), bold: true, ...base }));
    else if (t.startsWith('`')) out.push(new TextRun({ text: t.slice(1, -1), font: MONO, size: 19, ...base }));
    else out.push(new TextRun({ text: t.slice(1, -1), italics: true, ...base }));
    last = m.index + t.length;
  }
  if (last < text.length) out.push(new TextRun({ text: text.slice(last), ...base }));
  return out;
}
const P = (text, opts = {}) => new Paragraph({ children: runs(text), spacing: { after: 120, line: 288 }, alignment: AlignmentType.JUSTIFIED, ...opts });
const H1 = (t) => new Paragraph({ heading: HeadingLevel.HEADING_1, children: [new TextRun(t)], pageBreakBefore: true });
const H2 = (t) => new Paragraph({ heading: HeadingLevel.HEADING_2, children: [new TextRun(t)] });
const H3 = (t) => new Paragraph({ heading: HeadingLevel.HEADING_3, children: [new TextRun(t)] });
const B = (t, level = 0) => new Paragraph({ numbering: { reference: 'bullets', level }, children: runs(t), spacing: { after: 60, line: 276 } });
const N = (t, ref = 'num1') => new Paragraph({ numbering: { reference: ref, level: 0 }, children: runs(t), spacing: { after: 60, line: 276 } });
const EQ = (t) => new Paragraph({ alignment: AlignmentType.CENTER, spacing: { before: 80, after: 140 }, children: [new TextRun({ text: t, font: 'Cambria Math', italics: true, size: 22 })] });
const CODE = (lines) => lines.map((l, i) => new Paragraph({
  spacing: { after: 0, line: 240 }, shading: { type: ShadingType.CLEAR, fill: 'F1F5F9', color: 'auto' },
  indent: { left: 240 }, children: [new TextRun({ text: l || ' ', font: MONO, size: 17 })],
})).concat([new Paragraph({ spacing: { after: 100 }, children: [] })]);

// ---------------------------------------------------------------- figures and tables
const figures = [];
const tables = [];
function pngSize(file) {
  const b = fs.readFileSync(file);
  return { w: b.readUInt32BE(16), h: b.readUInt32BE(20) };
}
function FIGURE(file, caption, maxW = 600, maxH = 520) {
  const full = path.join(FIG, file);
  const { w, h } = pngSize(full);
  let width = maxW, height = Math.round(h * maxW / w);
  if (height > maxH) { height = maxH; width = Math.round(w * maxH / h); }
  figures.push(caption);
  const n = figures.length;
  return [
    new Paragraph({ alignment: AlignmentType.CENTER, spacing: { before: 120, after: 60 }, keepNext: true,
      children: [new ImageRun({ type: 'png', data: fs.readFileSync(full), transformation: { width, height },
        altText: { title: `Figure ${n}`, description: caption, name: file } })] }),
    new Paragraph({ alignment: AlignmentType.CENTER, spacing: { after: 200 },
      children: [new TextRun({ text: `Figure ${n}: `, bold: true, size: 19 }), ...runs(caption, { size: 19 })] }),
  ];
}
const border = { style: BorderStyle.SINGLE, size: 4, color: 'A3B1C2' };
const borders = { top: border, bottom: border, left: border, right: border };
function cell(text, width, opts = {}) {
  const paras = String(text).split('\n').map((line) => new Paragraph({
    spacing: { after: 20, line: 252 }, alignment: opts.align || AlignmentType.LEFT,
    children: runs(line, { size: 18, bold: !!opts.bold, color: opts.color }),
  }));
  return new TableCell({
    borders, width: { size: width, type: WidthType.DXA },
    shading: opts.fill ? { type: ShadingType.CLEAR, fill: opts.fill, color: 'auto' } : undefined,
    margins: { top: 60, bottom: 60, left: 100, right: 100 }, children: paras,
  });
}
// rows[0] is the header. widths in DXA, summing to the table width.
function TABLE(caption, widths, rows, opts = {}) {
  tables.push(caption);
  const n = tables.length;
  const total = widths.reduce((a, b) => a + b, 0);
  const body = rows.map((r, i) => new TableRow({
    tableHeader: i === 0,
    children: r.map((c, j) => cell(c, widths[j], i === 0
      ? { bold: true, fill: '1E3A5F', color: 'FFFFFF' }
      : { fill: opts.fills && opts.fills(i, j, c) || (i % 2 === 0 ? 'F8FAFC' : undefined), align: opts.align && opts.align(j) })),
  }));
  return [
    new Paragraph({ spacing: { before: 160, after: 80 }, keepNext: true,
      children: [new TextRun({ text: `Table ${n}: `, bold: true, size: 19 }), ...runs(caption, { size: 19 })] }),
    new Table({ width: { size: total, type: WidthType.DXA }, columnWidths: widths, rows: body }),
    new Paragraph({ spacing: { after: 160 }, children: [] }),
  ];
}

// ---------------------------------------------------------------- content
const cover = [
  new Paragraph({ spacing: { before: 2200, after: 200 }, alignment: AlignmentType.CENTER,
    children: [new TextRun({ text: 'Project Proposal', size: 28, color: '475569' })] }),
  new Paragraph({ alignment: AlignmentType.CENTER, spacing: { after: 160 },
    children: [new TextRun({ text: 'An Adaptive Wave Director for a Maze Tower Defense', bold: true, size: 44, color: '1E3A5F' })] }),
  // The cover as submitted (the student's edit of the built file, October 2026), plus the revision date.
  ...['Phakaphol Lapmahapaisan', 'ID: 66360501809', '', 'DT430 Special Topic 3', 'Advisor: Asst.Prof.Dr. Varunyu Vorachart', '', 'Creative Technology', 'College of Multidisciplinary Sciences', 'King Mongkut\u2019s University of Technology Thonburi', '', 'December 2026']
    .map((t) => new Paragraph({ alignment: AlignmentType.CENTER, spacing: { after: 60 }, children: [new TextRun({ text: t, size: 24 })] })),
];

const toc = [
  new Paragraph({ pageBreakBefore: true, spacing: { after: 200 }, children: [new TextRun({ text: 'Table of Contents', bold: true, size: 32, color: '1E3A5F' })] }),
  new TableOfContents('Table of Contents', { hyperlink: true, headingStyleRange: '1-3' }),
];

const abstract = [
  new Paragraph({ pageBreakBefore: true, spacing: { after: 200 }, children: [new TextRun({ text: 'Abstract', bold: true, size: 32, color: '1E3A5F' })] }),
  P('In a maze tower defense game, the player builds walls to make the enemies walk a longer path and places towers along that path to shoot them. Most players soon find one layout that works and then keep it for the rest of the game. They have no reason to change it, because the waves are fixed and test the same thing every time. This project builds an **adaptive wave director**, a part of the game that looks at the player’s base before each wave and decides what kind of attack to send next, aimed at a weak point of that base. The director changes the kind of each wave and keeps its strength: every wave it sends is exactly as strong as the normal wave it replaces.'),
  P('The director makes each choice in three steps. First, fixed rules remove any attack that is not allowed or not fair. Next, hand-written rules give each remaining attack a score, based on six numbers that describe the player’s base. Last, a small learning part nudges each score up or down by at most 1, using what it has learned about this player. The learning part is a *contextual bandit* that uses *Thompson sampling*; both are explained in the glossary. It is rewarded when the player changes the base after a wave, not when the player loses.'),
  P('A fair test needs a game that behaves the same way every time. The game rules therefore run in a separate C# program that always gives the same result for the same input, and Unity only draws the game and reads the mouse and keyboard. The same game can then run without Unity, which is how the automatic tests, the replays and about a million practice games are run. Every session saves a replay and one line of data per wave.'),
  P('The idea is tested in two stages: first with computer-controlled players (checkpoints G1–G4), then with about 24 real players, who each play both the normal and the adaptive version. The claim is about the players: that they rebuild more. How often the director wins is not the goal. Rebuilding is measured by where players build across the map: a player who keeps changing the base builds in many places, while one who repeats a layout builds in the same few.'),
  P('The game, the director and the test bench are built. In tests with computer players, the learner works (G1) and the director never slows the game down (G2). Two results went the other way: a simple yes/no reward taught the learner faster than the graded reward (G3 fails), and the full director did not beat the hand-written one. Before the trial study, the game will be balanced further and two decisions will be made with the supervisor (Sections 3.7 and 4.5).'),
];

// 1 Introduction
const intro = [
  H1('1. Introduction'),
  H2('1.1 Background and Problem Statement'),
  P('Tower defense is a strategy game in which the player places towers to stop waves of enemies from reaching a target. In a *maze* tower defense the player also builds walls, so the path itself becomes part of the plan: the longer the path, the longer the enemies are under fire. The genre rewards planning, but it has a weakness. Once a player finds a layout that works, the fixed waves keep testing the same thing, and the best move is simply to keep that layout. From then on the player only repairs what breaks.'),
  P('Games have adjusted themselves to the player for a long time, but mostly by changing how hard they are. Dynamic difficulty adjustment (DDA) makes enemies stronger or weaker depending on how well the player is doing (Hunicke, 2005; Yannakakis & Togelius, 2018). The “AI director” in *Left 4 Dead* sends more or fewer enemies depending on how stressed the players seem (Booth, 2009). Neither tries to change *how* the player plays. A harder wave that the same layout can still stop gives nobody a reason to rebuild, and a harder game spoils any comparison, because “it was harder” could explain every difference.'),
  P('This project aims at the player’s choices. Before each wave, the director looks for a weak point in the base: a thin wall, a defence that depends on one or two towers, unguarded ore collectors, or no defence against flying enemies. It then sends a wave aimed at that weak point, using exactly as much enemy strength as the normal wave would. The director has done its job when the player answers by changing the base. This leads to the research question:'),
  new Paragraph({ indent: { left: 567, right: 567 }, spacing: { before: 80, after: 160 }, shading: { type: ShadingType.CLEAR, fill: 'EEF2F7', color: 'auto' },
    children: runs('**Research question.** If a wave director changes the *kind* of each attack to match the player’s base, while keeping the difficulty the same, do players change their defences more often than when the waves simply get stronger in a fixed way?') }),
  P('Answering this question raises two practical problems, and most of the technical work in this proposal is there to solve them. The first is that the director has very little to learn from. A game has no last wave, but a player usually lasts 20 to 35 waves, so the director gets only that many chances per player. The second is fairness: the two versions must be compared on equal terms, with the same map, the same ore deposits, the same places where enemies enter, and the same enemy strength at every wave.'),

  H2('1.2 Goals and Objectives'),
  P('The project delivers a playable game, a director inside it, tests of the director with computer-controlled players, and a study with real players. Each item can be checked in the finished work.'),
  N('A repeatable game: the same map, random seed and player input always give exactly the same game, inside Unity and outside it. This is checked by saving a fingerprint (hash) of the whole game at every step (rule I1).', 'num1'),
  N('A playable maze tower defense on top of it, with walls that enemies can dig through rather than walls that block them, towers, an economy based on ore, several kinds of enemy movement, and a normal version in which the waves simply get stronger. The design is described in the separate Game Design Document (GDD).', 'num1'),
  N('A way to describe the player’s base in numbers: six measurements, such as how long the maze is and how many ore collectors are unguarded (Section 3.5.1).', 'num1'),
  N('Five attack types with one shared price list for enemies, so that every attack costs the same enemy strength at the same wave (rule I2).', 'num1'),
  N('A director that decides in three steps: fixed rules, hand-written scores and a small learned correction.', 'num1'),
  N('Saved data and replays: one line of data per wave and one replay file per session, so every result can be calculated again.', 'num1'),
  N('A test bench where computer-controlled players play many games, to check the director (checkpoints G1–G3) before any real player is involved.', 'num1'),
  N('A study with real players who each play both versions: a trial with 5 players, then about 24 players, to check G5–G7.', 'num1'),

  H2('1.3 Hypotheses'),
  P('The project tests five hypotheses (Table 1). H3 is the main one; the others check that the parts it depends on work.'),
  ...TABLE('Hypotheses and how each is tested', [1200, 4426, 3400], [
    ['ID', 'Hypothesis', 'Test'],
    ['H1', 'The learner finds the best attack for a situation when one attack is clearly best.', 'With computer players, on a test problem with a known answer: it picks the best attack at least 85% of the time within 300 games (G1).'],
    ['H2', 'A reward that gives partial credit teaches the learner faster than a simple yes/no reward.', 'With computer players, over 20 repeated runs: how many games each reward needs to reach the G1 level (G3).'],
    ['H3 (main)', 'Players change their base more with the adaptive director than with the normal waves.', 'Each player plays both versions. Compare how spread out their building is with a Wilcoxon signed-rank test: p < .05 and effect size dz ≥ 0.5 (G5).'],
    ['H4', 'Players do not find the adaptive version less fair.', 'Its fairness rating is no more than 0.5 lower on a 7-point scale (G6).'],
    ['H5', 'Players notice that the enemies adapt.', 'At least 70% say so without being asked directly (G7).'],
  ]),

  H2('1.4 Scope'),
  H3('In scope'),
  B('A single-player maze tower defense for Windows PC, played with mouse and keyboard and made in Unity 6.'),
  B('A 48 × 48 tile map generated from a random seed, with rocks, ore deposits and entry points on the edge. Enemies come from two entry points at first, then one more every four waves, up to five.'),
  B('Walls and towers that enemies can dig through. A path to the core therefore always exists, and enemies choose between walking around and digging through by comparing costs.'),
  B('An economy based on ore: collectors on deposits that run dry, a build menu with fixed prices, research that unlocks tower upgrades, and power that every tower must get from the core, a collector or a pylon.'),
  B('Several kinds of enemies: walkers, sappers (dig through walls cheaply), flyers (fly straight over everything), raiders (go for the ore collectors) and siege enemies (shoot towers from outside their range). Siege enemies are in the game, but the study’s director does not send them.'),
  B('The director, the test bench, the saved data, the replay tools and the analysis scripts.'),
  H3('Out of scope'),
  B('Making the game harder or easier as a goal. The difficulty is kept the same on purpose, and a change that makes the game harder without changing how players build counts as a step backwards.'),
  B('Deep reinforcement learning, neural networks and behaviour written by large language models (LLMs). A player gives only 20 to 35 decisions, far too few to train them, and they would make exact replays impossible (Section 2.4).'),
  B('Multiplayer, mobile versions, in-game purchases and final art. Art, sound and screens only need to be good enough for the study.'),
  H3('Limitations and requirements'),
  B('The study version runs on 64-bit Windows with Unity’s Mono runtime, because that is where the repeatable game was tested. The build process refuses any other target.'),
  B('Minimum computer: one that runs Unity 6 at 1920 × 1080 and 60 frames per second (a four-core processor, 8 GB of memory and a DirectX 11 graphics card).'),
  B('The director decides once per wave, so it adapts from wave to wave, not second by second.'),
  B('The director’s settings and the definition of the main measurement are fixed before the trial study. Once the final build is fixed, only crash fixes are allowed.'),

  H2('1.5 How to Read This Document'),
  P('The gameplay itself (screens, controls, towers, enemies and economy) is described in the separate Game Design Document; this proposal covers it only where the technical design needs it. Names taken from the program code are written in `this font`. The project’s fixed rules are numbered I1–I12 (Table 6) and the checkpoints G1–G7 (Table 9). Technical words are explained in the glossary at the end (Appendix A).'),
];

// 2 Literature review
const lit = [
  H1('2. Literature Review'),
  H2('2.1 Adaptive Game AI'),
  P('**Dynamic difficulty adjustment.** Hunicke (2005) argued that a game should adjust its difficulty while it is being played, without the player noticing. Yannakakis and Togelius (2018) place this work under *player modelling*: most systems estimate the player’s skill from results such as health lost, time taken or wins, and then move the difficulty toward a target. Sutoyo et al. (2015) did this in a tower defence game, adjusting the difficulty from the player’s remaining lives, the enemies’ health and the skill points the player chose. Like them, this project decides once per wave. Unlike them, it keeps the difficulty fixed and changes what each wave is made of.'),
  P('**AI directors.** The director in *Left 4 Dead* estimates how stressed each player is, then raises, holds or lowers the number of enemies to create a rhythm of tension and relief (Booth, 2009). It follows fixed rules and does not learn about the individual player, but it keeps “what to send” apart from “how the enemies behave”, and this project makes the same split (Section 3.4).'),
  P('**Dynamic Scripting.** Spronck et al. (2006) let computer opponents improve during play. Each behaviour rule has a weight, and after each fight the weights of the rules that were used go up or down depending on the result. It is the work closest to this project, which differs from it in three ways: it keeps probabilities that are updated from evidence instead of plain weights, it keeps separate results for different kinds of player base instead of one list for everyone, and its goal is to make players change their bases, where Dynamic Scripting aims to balance the difficulty.'),
  H2('2.2 Related Works'),
  P('Table 2 puts these systems side by side. This project is the only one that keeps the difficulty the same.'),
  ...TABLE('Comparison with related adaptive systems', [1900, 1700, 1500, 1500, 2426], [
    ['System', 'What it changes', 'Learns about each player', 'Goal', 'Keeps difficulty the same'],
    ['Hunicke (2005), DDA', 'Items and enemy strength', 'No (fixed rules)', 'Keep the player at a target difficulty', 'No: difficulty is what it changes'],
    ['Left 4 Dead director (Booth, 2009)', 'Number of enemies and pacing', 'No (fixed rules)', 'Exciting pacing', 'No'],
    ['Dynamic Scripting (Spronck et al., 2006)', 'Weights of opponent rules', 'Yes, one list for everyone', 'Win rate and balance', 'Partly'],
    ['Sutoyo et al. (2015), DDA in tower defence', 'Lives, enemy health, skill points', 'No', 'Match difficulty to skill', 'No'],
    ['**This project**', 'The *kind* of wave: enemy types, entry points, targets', 'Yes, a separate score per situation and attack type', 'Player changes the base', '**Yes:** same enemy strength (I2)'],
  ]),
  P('Two more works shape how the project is tested. Al Enezi and Verbrugge (2023) had players face several guard patrol behaviours in a stealth game and asked whether they could tell them apart in difficulty and enjoyment; mostly they could. Their study is the closest model for this one, which also asks whether players notice the adaptation (G7) and how fair it feels (G6). To check whether the learner’s probabilities are realistic, the project uses the Brier score (Brier, 1950) and the expected calibration error (Guo et al., 2017).'),

  H2('2.3 Algorithms and Techniques'),
  H3('2.3.1 Finding paths with a flow field'),
  P('Many tower defense games find a separate path for each enemy, often with the A-star method. When hundreds of enemies head for the same target, it is cheaper to compute one *flow field* instead. Starting from the target, every tile on the map stores its distance to the target and which neighbouring tile to step to next (Emerson, 2019). Each enemy then just follows the arrows, which costs almost nothing per step.'),
  P('This project builds the flow field by spreading outward from the core across the whole map, like a flood, and keeping the cheapest cost found for each tile. This is the queue-based version of the shortest-path method of Bellman (1958) and Moore (1959), often called SPFA. A step to a neighbouring tile costs 10 straight or 14 diagonally, multiplied by how hard that tile is to cross:'),
  EQ('cost(n) = min over neighbours m of [ cost(m) + step(n, m) × terrain(n) ],   step ∈ {10, 14}'),
  P('The unusual rule is that walls and towers do not block the path. They are expensive ground: a wall costs 15, 30 or 45 depending on its strength, an ore collector 20 and a mountain 60, and towers stand on walls or rocks. An enemy that reaches such a tile chews through it. Since every tile can be crossed at some cost, there is always a path to the core, and enemies choose between walking around and digging through by comparing costs, with no extra code for that choice. One more rule stops enemies from slipping diagonally between two solid tiles.'),
  P('The same method builds four flow fields. Walkers use the first. Sappers use the second, in which the player’s walls cost only a fifth, while mountains keep their full price so that sappers do not tunnel through the same rock every time. The third leads raiders to the ore collectors, and the fourth pulls enemies toward towers with the “lure” ability. Flyers use none of them and fly straight. All four fields are rebuilt together after every change. Rebuilding the walker and sapper fields took 0.3–0.6 milliseconds without Unity and 0.8–1.1 milliseconds inside the Unity editor, on a 38 × 38 map with up to a quarter of it built. More complicated versions, such as splitting the map into pieces or using background threads, are therefore not needed. The director’s whole decision at a wave is also quick, at most 2.4 milliseconds (Section 4.5).'),
  ...FIGURE('p_flow3.png', 'The flow-field view on a 48 × 48 map made from a seed: the colour shows the cost to reach the core (green is near, red is far); dark tiles are rocks; the pink line is the path walkers will take.'),

  H3('2.3.2 A repeatable game'),
  P('Both the testing and the study need the same input to give the same game every time. The director is tested on replays and on about a million practice games, and the study has to show that both versions sent comparable waves. Unity’s normal game loop cannot promise this: results change with the frame rate and the speed setting, the order in which objects update is not fixed, and timers jump to the next frame. The game rules were therefore moved out of Unity into a separate C# program that moves forward in fixed steps (ticks) of 0.02 seconds. Each method below is standard, and the game is only repeatable when all of them are used together:'),
  B('**Seeded random numbers.** All randomness comes from the PCG32 random number generator (O’Neill, 2014). Each purpose (the map, the deposits, the waves, the director) has its own stream, so adding a new use of randomness never changes the old ones.'),
  B('**Maths that gives the same answer on every computer.** Built-in functions such as logarithm, power, sine and cosine can differ slightly between computers, so the project uses its own versions and rounds long calculations at every step.'),
  B('**A fingerprint of the game.** After every tick, the whole game state is turned into a 64-bit FNV-1a hash (Noll et al., 2026): a short number that changes whenever anything in the game changes. A replay stores the seed, every player command with its tick, and these fingerprints, so a replay that goes differently is caught at once.'),
  B('**Hits decided in whole ticks.** A tower’s hit lands at once or after a delay fixed when it fires. The flying projectile is only drawn on screen, so the frame rate never affects the result (rule I12).'),

  H3('2.3.3 Learning which attack works: contextual bandits and Thompson sampling'),
  P('Choosing an attack each wave, seeing how it went and then choosing again is known as a *contextual bandit* problem. The name comes from slot machines (“one-armed bandits”). There are several options to choose from (here, the attack types), a situation to look at before choosing (the player’s base), and a reward that depends on both.'),
  P('*Thompson sampling* (Thompson, 1933) is a simple way to make that choice. For each option it draws a random guess of how good the option is, based on what it has learned so far, and then picks the option with the best guess. An option it knows little about produces widely varying guesses, so it still gets tried now and then, while an option that is clearly good wins most of the time. It needs no extra setting to balance trying new options against using good ones (Russo et al., 2018). Chapelle and Li (2011) showed on simulated and real data that it performs very well against other methods, and Agrawal and Goyal (2013) proved how well it does when the reward follows a straight-line formula.'),
  P('That straight-line case does not fit this game. A widely used straight-line method, LinUCB (Li et al., 2010), assumes that the reward of each option rises or falls evenly as the situation changes. Here the reward can jump at a *threshold*: a maze is either long enough to make sappers worth sending, or it is not. A straight line cannot show such a jump, and an open-source bandit program that was examined failed in exactly this way (katopz, n.d.).'),
  P('The learner therefore sorts situations into **groups (bins)**. One measurement of the base, `chokepoint_reliance` (how much the damage depends on one or two towers), is split into 5 ranges. For each range and each of the five attack types, the learner keeps a separate score table, which makes 5 × 5 = 25 tables. Each table is a Beta distribution: two counts, α (roughly the successes) and β (roughly the failures). The random guesses are drawn from these tables with the method of Marsaglia and Tsang (2000). The ranges are set from the values seen in play and fixed after the trial study.'),
  P('Early in a game most tables are nearly empty. When a table has fewer than 4 results, the learner borrows from similar situations it has seen recently. It takes a weighted average of the last 128 results in which situations that are more alike count more, a method known as the Nadaraya–Watson estimate (Nadaraya, 1964; Watson, 1964). Two other measurements, `tower_concentration` and `maze_length`, decide how alike two situations are. The borrowed estimate Q̂ then counts as 2 results (k = 2) in the table’s starting counts:'),
  EQ('Q̂(x, a) = Σᵢ K(x, xᵢ) rᵢ / Σᵢ K(x, xᵢ),     α₀ = 1 + k·Q̂,   β₀ = 1 + k·(1 − Q̂)'),
  P('The player also learns during the game, so old results gradually become less useful. The learner therefore slowly forgets: before each update, both counts shrink back toward the starting point Beta(1, 1), in the same way as bandits made for changing situations (Garivier & Moulines, 2011). The reward r is a number between 0 and 1, so it is first turned into a success or a failure by a weighted coin flip, which keeps the counting exact:'),
  EQ('r̃ ~ Bernoulli(r),   α ← 1 + G(α − 1) + r̃,   β ← 1 + G(β − 1) + (1 − r̃),   G = 0.95'),

  H3('2.3.4 Measuring how much players rebuild'),
  P('The thesis claims that players rebuild more, so it needs a number for how much a player rebuilds. The main measurement is the Shannon entropy (Shannon, 1948) of where the player builds, which shows how spread out the building is. The map is divided into a 6 × 6 grid of regions, and every tile the player builds after wave 1 is counted in its region. Walls and towers both count, even if they are later sold or destroyed:'),
  EQ('H = − Σᵣ pᵣ ln pᵣ / ln K'),
  P('Here pᵣ is the share of built tiles in region r, and K is the number of regions where building is possible. H = 0 means everything was built in one region, as when a player keeps repairing the same spot. H = 1 means building was spread evenly over the map. Because H is calculated afterwards from the saved data, its definition can still be adjusted until it is fixed before the trial study. It has one known weakness: a player who slowly grows one maze across the whole map also scores high, so two other numbers check for this: how much the base changes after each wave, and how many tiles and towers the player sells.'),

  H2('2.4 Approaches Considered and Rejected'),
  P('Table 3 lists the approaches that were considered and rejected, with the reason for each.'),
  ...TABLE('Rejected approaches and the reason', [2700, 6326], [
    ['Approach', 'Why it was rejected'],
    ['Straight-line contextual bandit (LinUCB; Li et al., 2010)', 'Cannot show the sudden jumps this game is full of; an examined program failed for exactly this reason (katopz, n.d.).'],
    ['Deep reinforcement learning / neural networks (Sutton & Barto, 2018)', 'A player gives only 20 to 35 decisions, far too few to train one.'],
    ['ε-greedy exploration (Sutton & Barto, 2018)', 'It tries other options at a fixed rate (ε) that has to be tuned. Thompson sampling tries an option more often the less sure it is about it, with nothing to tune (Russo et al., 2018).'],
    ['Behaviour written by LLMs or online decision services', 'Cannot be replayed exactly, because their randomness cannot be controlled and they can change remotely; they also do not learn about the individual player.'],
    ['Walls that fully block the path', 'Need extra code to check and undo every placement. Walls that can be dug through always leave a path, which removed a whole group of bugs.'],
    ['Splitting the flow field into pieces or background threads', 'A full rebuild already takes about a millisecond, so the extra complexity would gain nothing measurable.'],
  ]),

  H2('2.5 Tools for Development'),
  P('Table 4 lists the tools used to build and test the project.'),
  ...TABLE('Development tools', [2400, 6626], [
    ['Tool', 'Use'],
    ['Unity 6 (6000.4.10f1), URP (Unity Technologies, 2026)', 'Shows the game, reads the mouse and keyboard, draws the screens and makes the study build.'],
    ['C# / .NET 9 (Microsoft, n.d.)', 'The game rules, the director and the test bench, which run both inside Unity and on their own.'],
    ['NUnit (NUnit Project, n.d.) and the Unity Test Framework', 'One set of 907 automatic tests, run both in Unity and with `dotnet test`.'],
    ['Thesis command-line tool (made in this project)', 'Runs games and tests without Unity: replays, practice games, the main measurement, the learner’s test problem, the enemy price measurement, the comparison of versions, the checkpoints and the balancing tools.'],
    ['Git (Git, n.d.) and GitHub', 'Keeps every version of the code; every result file records the exact version and command that produced it.'],
    ['Python (Python Software Foundation, n.d.)', 'Analysing the game data and the study results.'],
    ['Graphviz (Ellson et al., 2002)', 'Drawing the diagrams in this document.'],
  ]),
];

// 3 Deliverable details
const deliver = [
  H1('3. Deliverable Details'),
  H2('3.1 Project Overview'),
  P('The game is a single-player maze tower defense played on a 48 × 48 map generated from a random seed and seen from above at a 52° angle (Figures 2–5). A game goes like this. The player first places the core, the building that must be protected (Figure 2). Between waves, the player earns ore from collectors built on ore deposits; each deposit holds 30 ore and then runs dry. With that ore the player builds walls of three strengths to lengthen the enemies’ path, and places towers on walls or rocks to shoot them (Figure 3). Everything is bought from a build menu at fixed prices. Research unlocks tower upgrades, and a tower only fires while it gets power from the core, a collector or a pylon.'),
  P('Each wave enters from two to five points on the edge of the map, more as the game goes on, and follows the flow field to the core. The next wave is shown before it starts, so the player can prepare for it (Figure 4). The game is lost when enough enemies reach the core; there is no last wave. The full design is in the GDD.'),
  ...FIGURE('p_core.png', 'Start of a session: the player chooses where the core goes, inside the gold frame. Brown discs are ore deposits, dark tiles are rocks; the pink line is the path of the first wave.'),
  ...FIGURE('f_build.png', 'Building between waves. Towers stand on walls around the core and the collectors. The right panel shows ore, powered towers, research level, the next wave, and how much damage each tower did last wave.'),
  ...FIGURE('f_raid_plan.png', 'A wave planned against unprotected collectors: the icons show 7 armoured enemies and 2 raiders, and a second path line (green) shows where the raiders will go. The banner at the top appears only in the development build; the study build shows the icons and path lines alone.'),
  ...FIGURE('f_wave2.png', 'A wave in progress: fast enemies follow the path past the wall line while the cannon shoots at them; the damage panel fills up during the wave.'),

  H2('3.2 System Architecture'),
  P('The code is split into two parts: a C# core that holds every game rule, and a thin Unity layer around it (Figure 6). The core lives in `Assets/Thesis` and is not allowed to use Unity at all (rule I3, checked automatically). The Unity layer only turns clicks into commands, runs the core in fixed steps and draws what the core reports. Because the core does not need Unity, the same code also runs on its own, which is how the tests, the replay tools and the test bench work. Table 5 shows how large each part is.'),
  ...FIGURE('d_architecture.png', 'The parts of the program and how they depend on each other.'),
  ...TABLE('Size of the code', [3400, 2000, 3626], [
    ['Part', 'Lines of C#', 'Contents'],
    ['Game core (`Assets/Thesis`)', '≈ 18,800', 'Game rules, learner, director, saved data, test bench'],
    ['Unity layer (`Assets/Scripts`)', '≈ 10,500', 'Running the core, drawing, screens, study start screen, editor tools'],
    ['Tests (`Assets/Tests`)', '≈ 18,600', '907 tests, run in Unity and on their own'],
  ], { align: (j) => j === 1 ? AlignmentType.RIGHT : AlignmentType.LEFT }),

  H2('3.3 Game Core'),
  P('Inside the core, one function, `Simulation.Tick()`, moves the whole game forward by one step. It always does things in the same order, and the tests check that order (Figure 7). Player input never changes the game directly. A click becomes a command stamped with the tick at which it happened, and the core applies it at that tick. Whether something may be built is decided by a single function, `Placement.CanPlace`. The building preview uses the same function, so the preview can never disagree with a real click (rule I9). The speed buttons only change how many ticks run per screen frame (at most 40), never what a tick does.'),
  ...FIGURE('d_tick.png', 'What happens in one game step, and the two files a session leaves behind.', 470, 500),
  P('The design rests on twelve fixed rules, which are written down and checked by tests (Table 6).'),
  ...TABLE('Fixed rules of the project', [700, 4500, 3826], [
    ['#', 'Rule', 'Why'],
    ['I1', 'The same map, seed and input always give the same game. Time moves in fixed steps, and only the project’s own random number generator is used.', 'Makes replays, automatic tests and a fair comparison possible.'],
    ['I2', 'Every attack type costs the same enemy strength at the same wave.', 'Otherwise “the adaptive version was harder” could explain the result.'],
    ['I3', 'The learner and the game rules do not use Unity.', 'So they can run a million practice games and be tested on their own.'],
    ['I4', 'The learned part only adds a correction of at most ±1 to a hand-written score.', 'The director is safe while the learner knows nothing, and a version without learning comes for free.'],
    ['I5', 'Fixed rules remove a choice (score −∞) before the learner is asked.', 'What is allowed and fair is never left to learning.'],
    ['I6, I7', 'Settings are fixed before the trial study; after the final build, only crash fixes are allowed.', 'Every player plays the same game.'],
    ['I8', 'The director never runs every frame, and takes at most 16 ms per wave.', 'The player never sees it slow the game down (G2).'],
    ['I9', '`Placement.CanPlace` alone decides what may be built.', 'The preview, a click and the test bench always agree.'],
    ['I10', 'Anything random offered to the player depends only on the seed, the wave and the number of rerolls. Not in use, because the game has no random shop.', 'Both versions would see the same offers.'],
    ['I11', 'The director only shapes waves. It never changes prices, tower strength or the player’s ore. **Broken on purpose:** the raid attack can destroy unguarded collectors, which lowers the player’s income in the adaptive version only (Section 4.4).', 'The player’s power is the same in both versions.'],
    ['I12', 'Tower hits are decided in whole ticks; projectiles are only drawn.', 'The frame rate never affects the rules.'],
  ]),
  P('Rule I1 was tested on 2 October 2026. Games were recorded inside Unity and outside it, and each was replayed on the other side. A 25-wave game of 111,861 ticks and 466 player commands matched at every single tick, in both directions. Games played through Unity’s real game loop also matched, at every speed up to 20 ticks per frame, with pauses, and when quit in the middle of a wave. Ten saved replays are played again by every test run, so any change that alters the rules is noticed at once.'),

  H2('3.4 How a Wave is Planned'),
  P('Everything that decides a wave sits behind one interface, so the normal waves, the development director and the study’s director can replace one another without changing the rest of the game:'),
  ...CODE([
    'public interface IWavePlanner {',
    '    string Name { get; }                          // saved in the data as the version',
    '    WavePlan PlanWave(WaveContext context);       // may only read; the game state is checked afterwards',
    '    void OnWaveResolved(WaveOutcome outcome);     // receives a copy of the result',
    '}',
  ]),
  P('The next wave is planned as soon as the building phase starts. The player can therefore see it coming, as enemy icons and one path line for each kind of enemy, and prepare before pressing Start. Several safety checks surround the planner. The game takes a fingerprint of its whole state before and after `PlanWave` and stops with an error if the planner changed anything. `ValidatePlan` checks that the plan makes sense. Every planner also runs inside a `SafePlanner`, which falls back to the normal waves and logs an error if the planner fails, so a bug in a planner can never ruin a session.'),
  P('The normal waves (`EscalationPlanner`) simply get more enemies, more speed and more health every wave. For the study, the normal version (`SpreadStaticPlanner`) sends these same enemies but spreads them over as many entry points as the director uses at that wave. The two versions then come from the same number of places and differ only in what the enemies are and where they go.'),
  P('A rough director (`RoughDirector`, seen in Figure 4) exists for play-testing only. It does not learn and has no shared price list, so it breaks rule I2 and is not used in the study. The study’s director (`WaveDirector`, Section 3.5) has two versions: one without learning (steps 1 and 2) and the full one (steps 1 to 3). The study’s start screen chooses between the normal version and the full director.'),

  H2('3.5 Adaptive Director'),
  P('The director runs once per wave, in the steps shown in Figure 8. It describes the base in numbers, rules out some attacks, scores the rest, corrects the scores with what it has learned, and plans the wave. Every value it uses is saved in that wave’s line of data, so a question such as “why did it choose this at wave 7?” can be answered by reading one line.'),
  ...FIGURE('d_director.png', 'The steps of the director. The reward for wave N is only known when wave N+1 is planned, after the player has had time to rebuild.'),
  H3('3.5.1 Base analysis'),
  P('To aim at a weak point, the director first describes the base with six measurements, taken as the building phase begins (Table 7). Each one looks for a different weakness, and each attack type in Section 3.5.2 answers one of them.'),
  ...TABLE('The six measurements of the player’s base', [2300, 6726], [
    ['Measurement', 'What it means'],
    ['`maze_length`', 'How much longer the walkers’ path to the core is than it would be on an empty map. It is averaged over all entry points, not only the ones the next wave uses.'],
    ['`breach_vulnerability`', 'How much of that path depends on walls, towers and rocks that must be dug through. A high value means the maze stands or falls with a few walls.'],
    ['`chokepoint_reliance`', 'Whether last wave’s damage came from one or two towers or was shared by all of them. A high value means the defence depends on a few towers.'],
    ['`tower_concentration`', 'Whether the towers stand close together or are spread over the area the player has built on.'],
    ['`damage_type_mix`', 'Whether last wave’s damage was mostly one type (physical, fire or frost) or a mix.'],
    ['`collector_exposure`', 'The share of ore collectors that no tower can reach: how much of the player’s income is unguarded.'],
  ]),
  P('These numbers describe only what the player *chose* to build. Luck plays no part in them, because towers come from a fixed build menu instead of a random shop. The only luck left in the game is the map, its deposits and the entry points; all of these come from the seed, and both versions use the same seeds (Section 4.3).'),
  H3('3.5.2 Attack types and the shared enemy price list'),
  P('An attack type turns an amount of enemy strength into a wave aimed at one weakness. There are five, and each sends a pair of enemy types:'),
  B('`breach_thin_wall`: sappers with brutes, at the thinnest wall (answers `breach_vulnerability`).'),
  B('`swarm_chokepoint`: many weak enemies with runners, to overload the few towers the player relies on (answers `chokepoint_reliance`).'),
  B('`split_groups`: walkers with runners, from several sides at once (answers `tower_concentration`).'),
  B('`flying_bypass`: flyers with bats, straight over the maze (answers `maze_length`).'),
  B('`raid_outposts`: raiders with walkers, at unguarded collectors, so that something in the game threatens the player’s income (answers `collector_exposure`).'),
  P('To keep the difficulty the same, every attack has to cost the same. All enemies are priced on one shared price list, and the budget for wave w is the price of the normal wave w. Any plan that misses this budget is refused:'),
  EQ('Budget(w) = Price(EscalationPlanner.Plan(w)),     |ThreatSpent(plan) − Budget(w)| ≤ ε'),
  P('An enemy’s price is its health × its speed × a factor for how it moves. The factors are measured on the test bench, which finds how much stronger a wave of each kind has to be before half of it gets through a computer player’s base, and compares that with walkers. Measured this way, a flyer costs 2.48 times a walker and a sapper 1.10 times; raiders are priced like walkers. Only the shared price list is ever tuned, never a single attack type, so rule I2 cannot slowly wear away.'),
  P('**Mixed waves.** A wave mixes several attack types. The chosen attack type leads and gets half of the budget. The other types that scored above zero share the other half according to their scores, with at least a tenth each. In both versions, waves come from two entry points at first and one more every four waves, up to five. The learner learns only about the leading type.'),
  H3('3.5.3 The three steps of a decision'),
  P('For each wave, the director chooses the leading attack type in three steps.'),
  B('**Step 1, fixed rules.** An attack type is ruled out if it costs too much, if it has led the last two waves, if it would send flyers before wave 6 while no tower can hit them, or if it is a raid before wave 4 or while the player has no collectors. A ruled-out type gets the score −∞, and the learner is never asked about it (rule I5).'),
  B('**Step 2, hand-written score.** Each remaining type gets a score from 0 to 4 from the measurement it answers, scaled over the range of values seen in play. Which attack answers which measurement is a design choice made in advance, not a result of the project. This step is a complete director on its own and is used as the version without learning.'),
  B('**Step 3, learned correction.** For each remaining type, the learner draws a random guess θ from its score table and turns it into a correction of 2(θ − 0.5), which lies between −1 and +1. While a table has no data, the correction is 0. The correction can swap types whose scores are close, but it can never choose on its own (rule I4).'),
  ...CODE([
    'foreach (var a in survivingStrategies) {',
    '    float theta = SampleBeta(alpha[bin, a], beta[bin, a]);',
    '    float corr  = IsCold(a) ? 0f : 2f * (theta - 0.5f);   // between -1 and +1',
    '    score[a]    = Heuristic(a, profile) + corr;',
    '}',
    'Play(ArgMax(score));                                    // ties: the lowest number wins',
  ]),
  P('Each choice also comes with one hand-written line describing the attack, picked by situation group and attack type and never generated. The line is saved with the wave’s data but not shown to the player. Whether players notice the adaptation (G7) therefore depends only on what they see the enemies do.'),
  H3('3.5.4 Reward'),
  P('After the player has had time to respond, the director scores its choice with a reward between 0 and 1:'),
  EQ('r = 0.45·restructure + 0.25·survived + 0.20·pressure + 0.10·novelty'),
  P('The four parts are:'),
  B('`restructure` (45%) is the main goal: how much the base changed after the wave. It is the average change in the three measurements that describe what was built (`maze_length`, `breach_vulnerability` and `tower_concentration`), with full credit at a change of 0.2. The other three measurements are left out because they depend on last wave’s damage, which the director’s own waves change.'),
  B('`survived` (25%) is whether the core is still standing. Without it, an attack could score well by ending the game, and a player who has lost builds nothing more.'),
  B('`pressure` (20%) is the share of the wave that came within 5 tiles of the core, so the wave has to be a real threat.'),
  B('`novelty` (10%) is how different the wave was from the one before.'),
  P('A player may be reacting to the last two or three waves rather than only the last one, so credit for a change is shared backwards, halving for each wave further back. A simple yes/no reward (the base changed enough and the core survived) is also built, as the comparison for checkpoint G3. It won that comparison (Section 4.5), and which reward the study uses is decided with the supervisor. The learner’s tables can be saved and loaded, so a director trained on one player can later be tried on another (the transfer test). The numbers above (the ranges, the 0.2, the 5 tiles and the borrowing) are first choices and are fixed before the trial study.'),

  H2('3.6 Saved Data and Replays'),
  P('Every session leaves two files behind. `replay.json` is the exact record of the game: the seed, the settings, every player command with its tick, and the fingerprints. It also stores every plan the director made, so a session can be replayed without the director’s code, and a separate check confirms that the director still makes the same plans. `telemetry.jsonl` is the data for analysis, one line per wave. Each line records what was sent and what happened (enemies spawned, killed and leaked, damage by type, core health), what the player built, bought and sold, and everything the director used: its measurements, situation group, scores, ruled-out choices, reward and time taken.'),
  P('The data file can be rebuilt from the replay, byte for byte. This works because a line holds nothing that the game rules do not decide (for example, no clock time), and numbers are written the same way on every computer. The file format has a version number, and lines are only ever added, never changed.'),
  ...FIGURE('f_wave.png', 'After a wave: the damage panel shows each tower’s share of the damage, and the next wave is already planned from a different side. The same numbers are saved in the data file.'),
  P('The saved data is also used to balance the game. A 77-wave tester session showed three problems: the core was under no pressure for 66 waves, the economy grew out of control (28 collectors and up to 877 ore saved), and enemy health grew by 8% a wave, which made the end suddenly impossible. Deposits that run dry and a steadier health curve fixed them.'),
  P('A 35-wave tester session then tested the study version itself. It replayed exactly, tick for tick, and the director, rebuilt from the file, made all 28 of its plans again. The waves mixed three to six enemy types, the raid attack led ten of them, and the learner updated 17 of its 25 tables. The player rebuilt, which the computer players never do. The session also showed that the middle of the game was too easy: the tester’s base could have held waves three to seven times as strong between waves 5 and 12, nothing reached the core until wave 29, and ore piled up to 155 by wave 20. A tool (`thesis curve`) measures this from a recorded session. Enemy health therefore grows faster in the middle of the game (14 more per wave, plus 1%), so the same base would start to leak around wave 20.'),

  H2('3.7 Status'),
  P('Table 8 sums up what is built and what remains before the trial study.'),
  ...TABLE('What is built and what remains', [3300, 1500, 4226], [
    ['Part', 'Status', 'Evidence'],
    ['Repeatable game core, replays, command-line tool', 'Done', 'Test result of 2 October 2026; saved replays checked in Unity and on their own by every test run'],
    ['Combat, enemy movement types, economy', 'Done', '8 towers and a pylon, 12 enemy types, ore deposits, research, power'],
    ['Saved data and the main measurement', 'Done', '`thesis entropy`; versioned file format'],
    ['Unity screens and path lines', 'Done', 'Tester sessions'],
    ['Learning part (WP7)', 'Done (10 Nov)', 'Test problem with a known answer: G1 passes narrowly'],
    ['Base analysis, attack types, price list (WP8–WP9)', 'Done (16 Nov)', 'Six measurements, five attack types, measured price factors'],
    ['Director without learning, full director (WP10–WP11)', 'Done (18 Nov)', 'Test scenes for both; plans saved in the replay'],
    ['Test bench, checkpoints G1–G3 (WP12–WP13)', 'Done (24 Nov)', 'G1 and G2 pass, G3 fails; the comparison of versions fails (Section 4.5)'],
    ['Study start screen and session setup (WP14)', 'Done (24 Nov)', 'The participant code gives the group, version and seed'],
    ['Balancing', 'First round done', 'From a tester’s session: enemy health and price factors'],
    ['Before the trial study', 'Open', 'More balancing, a stronger computer player, decisions on raids (I11) and the reward (G3), fixing the settings'],
  ], { fills: (i, j, c) => j === 1 ? (String(c).startsWith('Done') || String(c).startsWith('First') ? 'DCFCE7' : 'FEF3C7') : undefined }),
];

// 4 Methodology
const method = [
  H1('4. Evaluation Methodology'),
  H2('4.1 Checkpoints'),
  P('Each checkpoint has a pass number and a fail number, both fixed before the work is done (Table 9). The fail side also says what happens next, so a failure leads to a decision and the target cannot be moved afterwards.'),
  ...TABLE('Checkpoints', [1500, 3800, 3726], [
    ['Checkpoint', 'Pass', 'Fail → action'],
    ['G1 the learner works', 'Picks the best attack at least 85% of the time within 300 games, and does better than random choice and taking turns', 'Below 70%, or no better than those → either a bug, or the measurements say nothing useful: revisit them'],
    ['G2 no visible slowdown', 'The director takes at most 16 ms per wave', 'A frame takes more than 33 ms → spread the work over several frames'],
    ['G3 partial credit beats yes/no', 'Reaches the G1 level in fewer games than the yes/no reward, over 20 repeated runs', 'No difference → use yes/no and report it'],
    ['G4 enough data per group', 'Trial with 5 players: in a typical session, at least 8 results in each group that was used', 'Fewer than 4 → use 3 groups instead of 5, and report it'],
    ['G5 players rebuild more (main)', 'About 24 players, each playing both versions; Wilcoxon test p < .05 and effect size dz ≥ 0.5', 'p > .05 or dz < 0.2 → report that it did not work'],
    ['G6 not unfair', 'The fairness rating is no more than 0.5 lower on a 7-point scale', 'Worse → the reward or the way attacks are presented is at fault'],
    ['G7 players notice', 'At least 70% say, without being asked directly, that the enemies adapted', 'Below 50% → G5 cannot be interpreted until this is fixed'],
  ]),
  P('Passing G1 does not mean G5 will pass. A learner can work perfectly against computer players and still change nothing about how a real person plays, and if that happens it will be reported as a result.'),
  H2('4.2 Testing With Computer Players'),
  P('Before any real player takes part, the director is tested against computer-controlled players, without Unity. Two computer players play the game properly. `builder` builds a maze and towers and never rebuilds. `reactive` answers the last wave: it builds anti-air after flyers, a longer maze after walkers and fewer walls after sappers, and it powers towers on the side a split wave came from.'),
  P('These players are used to compare four versions, which are expected to rank in this order: random choice, normal waves, hand-written director, full director. They are compared by the reward and by how spread out the computer players’ building becomes. If the full director does not beat the hand-written one, this should show up in semester 1, not during the study.'),
  P('G1 and G3 do not use the game at all. They use a small test problem in which the best attack switches at a known threshold, so the right answer is known and a million games run in seconds. Alongside G1, a calibration report (the Brier score and the expected calibration error) checks whether the learner’s probabilities match what really happened.'),
  H2('4.3 Study With Real Players'),
  P('Each player plays two sessions, one with the normal waves and one with the adaptive director. Half of the players start with each version, and the two map seeds are rotated the same way, so no player sees the same map twice and each version is played equally often on each map and in each position. The study uses seeds 109 and 116, chosen because a computer player lasted about equally long on both, and seed 103 for a practice session first. The participant code alone decides which of the four groups a player is in, and codes given out in order fill the groups evenly.'),
  P('The normal version is the spread-out normal waves of Section 3.4; the adaptive version is the full director, starting with empty tables. Because a game has no last wave, both sessions of a player are cut to the same number of completed waves before they are compared.'),
  P('The main measurement is building spread (Section 2.3.4). Alongside it, the study records how much the base changes after each wave, the tiles and towers sold per wave, and the same spread on other grids (4 × 4, 8 × 8, walls only, towers only); all of these are fixed before the study. A questionnaire asks how fair each version felt (G6), analysed with a non-inferiority test (Walker & Nowacki, 2011), and an open question asks whether the enemies adapted (G7). Each player’s two sessions are compared with the Wilcoxon signed-rank test (Wilcoxon, 1945), and the size of the difference is reported as dz, the effect size for paired data (Lakens, 2013).'),
  H2('4.4 What Could Make the Results Wrong'),
  P('The list below gives each thing that could make the results misleading, and how it is handled.'),
  B('**Difficulty.** The shared price list keeps every wave equally expensive (rule I2), but equal prices do not guarantee equal difficulty: against the computer players, both directors end games sooner than the normal waves. The price list is therefore checked again during the balancing before the trial study.'),
  B('**Map luck.** The map, its ore deposits and the entry points all come from the seed. Both versions use the same seeds in a balanced order, so neither gets easier maps.'),
  B('**Income.** The study’s director sends raiders, which destroy unguarded collectors, so the adaptive version can lower a player’s income while the normal version cannot. This breaks rule I11 on purpose, because the game needs something that threatens the player’s income. It needs the supervisor’s agreement before the trial study; the alternative is to send the same raids in both versions. Siege enemies, which switch towers off, are not sent at all.'),
  B('**Learning and order.** Players get better as they play, which favours whichever session comes second. Balancing the order cancels this out. Because every player plays both versions, differences between players do not affect the comparison.'),
  B('**Hints.** The director’s line is not shown, so a player who rebuilds does so because of what the enemies did, not because they were told to. This also makes G7 harder to pass.'),
  B('**What the measurement shows.** Building spread shows *where* the player builds, not directly how much the base changes. The change in the base after each wave and the number of sales are used to check it.'),
  B('**Tuning after seeing results.** The groups and the definition of the measurement are fixed before the trial study (rule I6), and the game is fixed before the main study (rule I7).'),

  H2('4.5 Results of the Computer Checkpoints'),
  P('Checkpoints G1 to G3 and the comparison of versions have been run (Table 10). Each result file states the expected outcome before the numbers, along with the date, the code version and the command that repeats it.'),
  ...TABLE('Results of the computer checkpoints', [2000, 4300, 2726], [
    ['Checkpoint', 'Result', 'Verdict'],
    ['G1 the learner works', 'On the test problem (5 groups, 4 attack types, the best one switches at a known threshold), over 20 runs, the learner picked the best type in 85.1% of games 251–300. Random choice reached 25.6% and taking turns 25.0%.', 'Pass, narrowly. Shows that the learner can learn a threshold, not that it learns from people.'],
    ['G2 no visible slowdown', 'The full director against the reacting computer player, 109 decisions: 0.33 ms typical, 2.36 ms at most (limit 16 ms).', 'Pass. Measured without Unity.'],
    ['G3 partial credit beats yes/no', 'Over 20 runs, the yes/no reward reached the G1 level in all 20 (500 games typical). The graded reward did so in only 6 within 3,000 games.', 'Fail. By the rule set in advance, the study uses the yes/no reward, subject to the supervisor’s agreement.'],
    ['Comparison of versions (expected: random < normal < hand-written < full)', 'Building spread of the reacting computer player, 20 games each: random 0.218, normal waves 0.332, hand-written 0.247, full 0.235. Games lasted 3.4 to 4.7 waves.', 'Fail. The full director does not beat the hand-written one, and the normal waves come out on top.'],
  ], { fills: (i, j, c) => j === 2 ? (String(c).startsWith('Pass') ? 'DCFCE7' : 'FEE2E2') : undefined }),
  P('The comparison is weak evidence either way, because with the balanced waves the computer players last only three to six waves, which gives the learner only three to six decisions a game. The fix is a stronger computer player. Easier waves would undo the balancing done for real players. As Section 4.1 requires, the failure is reported as it is. Before the trial study, the first thing to try is longer games, then the learner’s settings (the 0.2, the borrowing and the ranges), but never the measurement itself. One result points the other way: the tester who played the full director for 35 waves did rebuild.'),
];

// 5 Plan of action
const S1 = ['W5', 'W6', 'W7', 'W8', 'W9', 'W10', 'W11', 'W12', 'W13', 'W14', 'W15', 'W16'];
function gantt(caption, cols, items, firstW) {
  const widths = [firstW].concat(cols.map(() => Math.floor((TEXT_W - firstW) / cols.length)));
  widths[widths.length - 1] += TEXT_W - widths.reduce((a, b) => a + b, 0);
  const rows = [['Task'].concat(cols)].concat(items.map(([name, from, to, kind]) =>
    [name].concat(cols.map((_, i) => (i >= from && i <= to) ? (kind === 'done' ? '■' : kind === 'gate' ? '◆' : '□') : ''))));
  return TABLE(caption, widths, rows, {
    fills: (i, j, c) => j === 0 || !c ? undefined : (items[i - 1][3] === 'done' ? '86EFAC' : items[i - 1][3] === 'gate' ? 'FCA5A5' : '93C5FD'),
    align: (j) => j === 0 ? AlignmentType.LEFT : AlignmentType.CENTER,
  });
}
const plan = [
  H1('5. Plan of Action'),
  H2('5.1 Tasks'),
  P('The work is divided into packages (Table 11). Everything needed for the trial study is built, and balancing continues.'),
  ...TABLE('Work packages', [1100, 4900, 3026], [
    ['Package', 'Content', 'Status'],
    ['WP0–WP5', 'Move the game rules into a repeatable C# core; connect Unity to it; replays and the command-line tool; prove the game is repeatable', 'Done (2 Oct 2026)'],
    ['WP-H', 'Fixes after the first review: safe planners, repeatable maths, saved replays in the tests', 'Done (2 Oct 2026)'],
    ['WP-C1–C5', 'Combat, enemy movement types, build menu and saved data, tower screens, first set of towers and enemies with a balance check', 'Done (12 Oct 2026)'],
    ['Gameplay rounds', 'Changes after play tests: generated map, ore economy, build menu, research, power, wall strengths, breakable mountains, upgrade paths, development director, mixed waves from more sides, raids, towers that shoot by the tiles they light up, percentage damage gear', 'Done (to 24 Nov 2026), more after each test'],
    ['WP7', 'Learning part: random draws, score tables, borrowing from similar situations, test problem, calibration check', 'Done (10 Nov 2026)'],
    ['WP8', 'Base analysis (six measurements)', 'Done (16 Nov 2026)'],
    ['WP9', 'Attack types, shared enemy price list with measured factors, several entry points', 'Done (16 Nov 2026)'],
    ['WP10', 'Fixed rules and hand-written scores; a director without learning; plans saved in the replay', 'Done (18 Nov 2026)'],
    ['WP11', 'Reward, shared credit, the full director', 'Done (18 Nov 2026)'],
    ['WP12', 'Test bench: a computer player that reacts, and the comparison of directors', 'Done (24 Nov 2026)'],
    ['WP13', 'Checkpoints G1–G3', 'Done (24 Nov 2026): G1, G2 pass; G3 fails'],
    ['WP14', 'The study start screen, participant groups and seeds; a development view of the director’s decisions', 'Done (24 Nov 2026)'],
    ['Balancing', 'Enemy strength over the waves, tower value for ore, price factors; a tool that measures a recorded session', 'First round done; continues before the trial study'],
  ], { fills: (i, j, c) => j === 2 ? (String(c).startsWith('Done') ? 'DCFCE7' : String(c).startsWith('First') ? 'FEF9C3' : undefined) : undefined }),
  new Paragraph({ heading: HeadingLevel.HEADING_2, pageBreakBefore: true, children: [new TextRun('5.2 Schedule')] }),
  P('Semester 1 has twelve weeks (W5–W16); week 5 began on 14 September 2026. Filled squares are done, empty squares are planned, and diamonds are checkpoints.'),
  ...gantt('Semester 1 schedule', S1, [
    ['Repeatable game core, replays (WP0–WP5, WP-H)', 0, 2, 'done'],
    ['Combat, enemy types, build menu, saved data (WP-C1–C3)', 2, 3, 'done'],
    ['Tower screens, first towers and enemies (WP-C4–C5)', 4, 4, 'done'],
    ['Gameplay rounds with testers', 4, 10, 'done'],
    ['Learning part (WP7)', 8, 8, 'done'],
    ['Base analysis, attack types (WP8–WP9)', 8, 9, 'done'],
    ['Decision steps, full director (WP10–WP11)', 9, 9, 'done'],
    ['Test bench, study start screen (WP12, WP14)', 10, 10, 'done'],
    ['Checkpoints G1–G3 (WP13)', 10, 10, 'gate'],
    ['First balancing round', 10, 10, 'done'],
    ['Report and study preparation', 11, 11, 'plan'],
  ], 3300),
  ...gantt('Break and semester 2 schedule', ['B1', 'B2', 'B3–4', 'W1–3', 'W4', 'W5', 'W6', 'W7–11', 'W12–13', 'W14–15'], [
    ['Before the trial: balancing, a stronger computer player, supervisor’s decisions (raids, reward)', 0, 0, 'plan'],
    ['Trial study with 5 players, checkpoint G4', 0, 0, 'gate'],
    ['Fix the settings (cannot be undone)', 1, 1, 'gate'],
    ['Spare time', 2, 2, 'plan'],
    ['Screen improvements', 3, 3, 'plan'],
    ['Balancing (second round)', 4, 4, 'plan'],
    ['Second trial, questionnaire check', 5, 5, 'plan'],
    ['Fix the final build (cannot be undone)', 6, 6, 'gate'],
    ['Main study, about 24 players (G5–G7)', 7, 7, 'gate'],
    ['Analysis', 8, 8, 'plan'],
    ['Writing and releasing the work', 9, 9, 'plan'],
  ], 3300),
  P('If time runs short, work is cut in a fixed order: first the automatically generated attack types (an extra goal), then the transfer test, then the second trial, and last the number of players, from 24 to 18. The repeatable game, the balancing and the final build are never cut.'),

  H2('5.3 Monitoring and Evaluation'),
  P('Table 14 sums up what goes into the project, what it does with it, and what comes out.'),
  ...TABLE('Input, process, output and benefit', [2256, 2256, 2257, 2257], [
    ['Input', 'Process', 'Output', 'Benefit'],
    ['Player commands (build, sell, upgrade, start) from mouse and keyboard; the map seed; the game version.',
     'The game core plays each wave; between waves the director measures the base, removes unfair choices, scores and corrects, plans the next wave, and learns from the result.',
     'A wave aimed at the current base, its enemies and paths shown before it starts; a replay and one line of data per wave; the session’s building spread.',
     'Players keep making real decisions instead of repeating one layout; the thesis gets a repeatable and fair comparison of adaptive and normal waves.'],
  ]),
  P('Progress is tracked package by package. Each package has written goals, is checked against them, and ends with an entry in the development log. Every experiment, including the ones that fail, gets its own result file stating the expected outcome before the results, the date, the code version and the exact command to repeat it. Changes to the plan are written down as they happen and will form the limitations chapter of the thesis.'),
  H2('5.4 Risks'),
  P('Table 15 lists the main risks and how each is handled.'),
  ...TABLE('Main risks and how to handle them', [3000, 1300, 4726], [
    ['Risk', 'Likelihood', 'How to handle it'],
    ['Gameplay changes delay the director work', 'Low', 'The director is built; the gameplay is changed only by balancing'],
    ['The learner is no better than the hand-written director (computer tests)', 'High', 'Found in semester 1 as planned; the hand-written director is a complete version on its own; longer games and a stronger computer player first, then the learner’s settings; report the result'],
    ['The computer players are too weak to compare the directors', 'High', 'Write a stronger one; do not make the waves easier for it'],
    ['The yes/no reward is better (G3)', 'High', 'Decide with the supervisor before the settings are fixed; both rewards are built'],
    ['Too little data per group (G4)', 'Medium', 'Borrow from similar situations; fall back to 3 groups'],
    ['Waves of equal strength still feel unequal to players', 'Medium', 'Fairness checkpoint G6; only tune the shared price list'],
    ['Raids lower the player’s income in the adaptive version only (rule I11)', 'Certain (chosen)', 'Supervisor’s agreement before the trial study, or the same raids in both versions; siege enemies are not sent by the study director'],
    ['A rule change breaks the repeatable core', 'Low', 'Saved replays are checked by every test run, in Unity and on their own; a fingerprint at every tick'],
  ]),
];

// The student's own appendix, written into the submitted proposal by hand (October 2026) and kept
// here word for word. Not to be edited by the build.
const QH = (t) => new Paragraph({ spacing: { before: 240, after: 120 }, keepNext: true, children: [new TextRun({ text: t, bold: true })] });
const QP = (t) => new Paragraph({ spacing: { after: 120, line: 276 }, children: [new TextRun(t)] });
const declarations = [
  H1('Appendix: AI Declarations & Personal Learnings'),
  QH('Q1. What have you learned from the whole project? Analyze it part by part, from when you first came up with the idea until now.'),
  QP('I already enjoy strategy and management games. The games I play have two main parts: the part where you build and the part where you fight. Building is fun, depending on the game, but when enemies show up to attack there’s rarely anything new. In every game, you can find the pattern and defend against it easily in fewer than 5 runs. That’s the point I found interesting enough to research.'),
  B('The first skill I developed from this project is observing and analyzing the gameplay of games I’ve never played, using only YouTube. I’ve actually used this skill since first year, but because I had a designer helping me, I never tried doing all of it myself. Doing it myself let me see and think through why each feature of a game was made the way it was, and how we could use it. One example is the threat budget in my director. I got the idea from watching RimWorld’s debug console and seeing that the enemies we see actually have a preset budget. So however the enemy faction changes, the difficulty stays the same on paper. But in real play, the setup of our base makes that supposedly equal difficulty easier or harder, because of the type of enemy and raid format.'),
  B('The second skill is using AI. On this project, I was like the ears and eyes, and the AI was the arms and legs. My job was to give instructions and observe whether the work was actually playable and fun, while the AI’s job was to follow and listen. My main work was making decisions during design. For example, testing revealed that the player could stack towers in front of the core. With a problem like this, the AI would try to fix it at the core: should we stop towers being placed near the core, or limit the number of towers? That doesn’t fix the root cause. For this part, I still had to find the solution myself by researching other games, until I found a mechanic in StarCraft that makes players defend several points by spreading resources across the map.'),
  QH('Q2. Which parts of your work used AI and which didn’t? How did you use it, why didn’t you use it in the other parts, and what did you do instead? Also, which parts definitely couldn’t have been done without AI?'),
  QP('The parts that used AI are all of the code and architecture. AI can design systems and write code better than I can. My job was to listen to explanations of the overall structure and the order in which each system works.'),
  QP('The part that didn’t use AI is game design. I did try having AI research games in the same genre and build a prototype. The result was a game with all the components, but the features didn’t seem to have much reason to exist, and the balancing was very unfair. So I handled the design myself.'),
  QP('The part that couldn’t be done without AI is reading papers and git repos. It’s a huge amount of information, and I definitely couldn’t sit and read it all, so I had AI summarize it.'),
  QP('Also, having AI to argue with and use as scratch paper for ideas made my design thinking much better.'),
  QH('Q3. What do you think AI helped you learn, and how? How is that different from learning without AI? And what did you not learn at all because AI did it all?'),
  QP('AI can digest information so I understand it faster than reading everything myself, and it can answer follow-up questions about whatever else I want to know. For example, the repo by Khun katopz is very long, and I would definitely forget some details if I read it all on my own. So I had AI read it and summarize it for me, then had it pick the parts I could use in my project. What I didn’t learn at all is writing code, because I never wrote any myself. I only read it.'),
  QH('Q4. Where do you think the balance lies that lets you learn the most while having AI finish the hard or boring work?'),
  QP('I think AI can definitely do coding better than I can, but in the end, humans are the ones who use the product. That means the one who has to supervise is a human, and here that’s me. As I said, I come up with the main ideas and I’m the one who actually plays, because AI doesn’t know “what fun is like”. But working this way means I don’t learn the low-level workings of the project at all, so if there’s a problem, or something at risk of causing a problem later, I won’t know either. So I think the best way to work with AI is that before starting, I must lay out the architecture first, having AI help create and check it and asking it questions. This step lets me learn and understand what is about to happen. After that, my role is to test and refactor what AI made. I think this way gets work done quickly and proves the concept more easily than before AI. As for coding, I accept not writing it myself and not learning from writing it, as long as I can still check what was done and whether it matches what I asked for.'),
  QH('Q5. What knowledge and skills do you think improved greatly during this project, and which didn’t improve as they should have, comparing before and after AI? For any knowledge or skills that declined (if any), how do you think you will develop them again?'),
  QP('The skill I gained most is asking and giving instructions. Using AI makes me instruct and ask far more often than before where I worked alone, when asking meant using a search engine, so I learned it along the way. On the other hand, I didn’t use my coding knowledge at all, and it may even have declined because I’ve forgotten it.'),
  QH('Q6. How do you think our curriculum should improve regarding the use of AI, so that students keep no less of the important knowledge and skills than before, and can adapt to a future where AI is widely used?'),
  QP('I think everyone studying in this field should be able to use AI in a way where they know what to connect it to and know its limits, but all of this should come after taking the foundation courses. Having tried using the programs and doing the work yourself first makes you better at using AI. Another example: I have a lot of projects to do right now, and without AI I probably wouldn’t have the chance to do this much work. It helps me build connections, but I can really feel that the effort I put into each piece of work is lower than when I didn’t use AI, so the quality isn’t my best, though it’s at an acceptable level. In the future, I think humans will just be the ones who come up with ideas, and AI will be able to make them real, so the important skill may not be knowing how to do things but creative thinking instead. I believe AI can use tools better than humans, but it can’t create tools by itself.'),
];

const glossary = [
  H1('Appendix A. Glossary of Technical Terms'),
  P('The words below are used in this proposal. They are listed in alphabetical order, with a short explanation in simple words.'),
  ...TABLE('Glossary of technical terms', [2500, 6526], [
    ['Term', 'Meaning in simple words'],
    ['A-star (A*)', 'A common method for finding the shortest path for one character at a time.'],
    ['Adaptive', 'Changes its behaviour depending on what the player does.'],
    ['AI director', 'The part of a game that decides what the player faces next, for example which enemies to send and when.'],
    ['Attack type (strategy)', 'One kind of wave the director can send, such as sappers at the thinnest wall or flyers over the maze.'],
    ['Bandit (multi-armed bandit)', 'A learning problem named after slot machines: repeatedly choose one of several options, see how well it went, and learn which option is best.'],
    ['Baseline (normal waves)', 'The version of the game without the director, where waves only get stronger in a fixed way. It is what the director is compared against.'],
    ['Bernoulli draw', 'A weighted coin flip: with a reward of 0.7 it gives “success” 70% of the time.'],
    ['Beta distribution', 'A way to describe how likely each success rate is, using two counts: α (about the successes) and β (about the failures). More results make it more certain.'],
    ['Bin (group)', 'A range that situations are sorted into, for example “very short maze” to “very long maze”. The learner keeps separate results for each group.'],
    ['Brier score', 'A number that shows how far predicted chances are from what really happened; lower is better.'],
    ['Calibration', 'Whether predicted chances are realistic: if the learner says 70%, it should be right about 70% of the time.'],
    ['Checkpoint (gate)', 'A test with pass and fail numbers fixed in advance (G1–G7), and a planned action if it fails.'],
    ['Collector', 'A building on an ore deposit that gives the player ore after each wave.'],
    ['Contextual bandit', 'A bandit that first looks at the situation (here, the player’s base) before choosing, so it can learn which option is best in which situation.'],
    ['Core', 'The building the player must protect; the game is lost when it has no health left.'],
    ['Counterbalancing', 'Changing the order of the two versions between players, so that “played second” does not favour one version.'],
    ['Deterministic (repeatable)', 'Always giving exactly the same result for the same input.'],
    ['Dynamic difficulty adjustment (DDA)', 'Making a game harder or easier while it is played, based on how well the player is doing.'],
    ['Effect size (dz)', 'How big a difference is. dz is the version for comparing two results from the same person.'],
    ['Entropy (Shannon entropy)', 'A number that measures how spread out something is. Here: 0 means all building was in one area, 1 means it was spread evenly over the map.'],
    ['Expected calibration error (ECE)', 'The average gap between predicted chances and real results, used to check calibration.'],
    ['Flow field', 'A map in which every tile stores the direction to step next to reach the target, so many enemies can find their way cheaply.'],
    ['Flyer', 'An enemy that flies in a straight line over walls and rocks; only some towers can hit it.'],
    ['Hash (fingerprint)', 'A short number calculated from a large amount of data. If anything in the data changes, the number changes, so two game states can be compared quickly.'],
    ['Heuristic (hand-written score)', 'A rule written by the designer that gives each option a score, without learning.'],
    ['Kernel estimate (Nadaraya–Watson)', 'An average of past results where results from more similar situations count more.'],
    ['Ladder (comparison of directors)', 'A test with computer players that checks that the versions come out in the expected order: random choice, normal waves, hand-written director, full director.'],
    ['Lead attack type', 'The attack type that gets half of a wave’s budget; the other types that scored share the rest. The learner learns about the lead only.'],
    ['LinUCB', 'A well-known bandit method that assumes the reward changes evenly (in a straight line) with the situation.'],
    ['LLM (large language model)', 'An AI that generates text, such as ChatGPT. Not used in this project.'],
    ['Mono', 'One of Unity’s ways of running C# code; the study build uses it because the repeatable core was tested on it.'],
    ['Non-inferiority test', 'A test that checks that something is no worse than another by more than a set amount.'],
    ['Ore', 'The game’s only resource, used to buy everything.'],
    ['p-value (p < .05)', 'The chance of seeing a result at least this strong if there were really no difference. Below 0.05 is usually taken as a real difference.'],
    ['PCG32', 'A fast random number generator that gives the same sequence every time it starts from the same seed.'],
    ['Pilot (trial study)', 'A small study (here 5 players) run before the main study to find problems early.'],
    ['Power (in the game)', 'A tower only shoots when it is close enough to the core, a collector or a pylon, which each power a limited number of towers.'],
    ['Pylon', 'A building that does not shoot but gives power to nearby towers.'],
    ['Raider', 'An enemy that attacks the player’s ore collectors instead of the core.'],
    ['Regret bound', 'A proof of how much worse a learning method can do compared with always choosing the best option.'],
    ['Replay', 'A saved file with the seed and every player command, which plays the same game again exactly.'],
    ['Reward', 'The score the learner gets after a choice; here it is mostly about whether the player changed the base.'],
    ['Sapper', 'An enemy that digs through the player’s walls much more cheaply than other enemies.'],
    ['Seed', 'A starting number for the random number generator; the same seed always gives the same map and the same random events.'],
    ['Siege enemy', 'A slow, tough enemy that stops out of range of most towers and shoots them, switching them off until the next wave.'],
    ['SPFA', 'A method for finding the cheapest path to every tile by spreading outward from the target, like a flood, and improving costs until nothing changes.'],
    ['Telemetry', 'Data the game saves about each wave, for analysis later.'],
    ['Threat budget (enemy price list)', 'The total “price” of the enemies in a wave, the same for every attack type at the same wave number, so all waves are equally strong.'],
    ['Thompson sampling', 'A way of choosing: draw a random guess of how good each option is from what has been learned, and pick the best guess. Options it is unsure about get tried sometimes, and good ones are picked most of the time.'],
    ['Threshold', 'A point where a result changes suddenly, for example the maze length at which sending sappers starts to pay off.'],
    ['Tick', 'One fixed step of the game; here 0.02 seconds of game time.'],
    ['Unity', 'The game engine used to show the game and read the mouse and keyboard.'],
    ['Wilcoxon signed-rank test', 'A statistics test that compares two results from the same people (here, two sessions per player) without assuming the data follows a bell curve.'],
    ['Within-subject design', 'A study design in which every player tries both versions, so each player is compared with themselves.'],
  ]),
];

const refs = [
  H1('6. References'),
  ...[
    'Agrawal, S., & Goyal, N. (2013). Thompson sampling for contextual bandits with linear payoffs. In *Proceedings of the 30th International Conference on Machine Learning* (pp. 127\u2013135). PMLR.',
    'Al Enezi, W., & Verbrugge, C. (2023). Evaluating player experience in stealth games: Dynamic guard patrol behavior study. *Proceedings of the AAAI Conference on Artificial Intelligence and Interactive Digital Entertainment, 19*(1), 175\u2013184. https://doi.org/10.1609/aiide.v19i1.27513',
    'Bellman, R. (1958). On a routing problem. *Quarterly of Applied Mathematics, 16*(1), 87\u201390.',
    'Booth, M. (2009, October 14\u201316). *The AI systems of Left 4 Dead* [Conference presentation]. Fifth Artificial Intelligence and Interactive Digital Entertainment Conference (AIIDE-09), Stanford, CA, United States. https://cdn.fastly.steamstatic.com/apps/valve/2009/ai_systems_of_l4d_mike_booth.pdf',
    'Brier, G. W. (1950). Verification of forecasts expressed in terms of probability. *Monthly Weather Review, 78*(1), 1\u20133.',
    'Chapelle, O., & Li, L. (2011). An empirical evaluation of Thompson sampling. In *Advances in Neural Information Processing Systems 24* (pp. 2249\u20132257). Curran Associates.',
    'Ellson, J., Gansner, E., Koutsofios, L., North, S. C., & Woodhull, G. (2002). Graphviz\u2014Open source graph drawing tools. In P. Mutzel, M. J\u00fcnger, & S. Leipert (Eds.), *Graph drawing: GD 2001* (pp. 483\u2013484). Springer. https://doi.org/10.1007/3-540-45848-4_57',
    'Emerson, E. (2019). Crowd pathfinding and steering using flow field tiles. In S. Rabin (Ed.), *Game AI Pro 360: Guide to movement and pathfinding* (pp. 67\u201376). CRC Press.',
    'Garivier, A., & Moulines, E. (2011). On upper-confidence bound policies for switching bandit problems. In J. Kivinen, C. Szepesv\u00e1ri, E. Ukkonen, & T. Zeugmann (Eds.), *Algorithmic learning theory* (pp. 174\u2013188). Springer. https://doi.org/10.1007/978-3-642-24412-4_16',
    'Git. (n.d.). *Git* [Computer software]. Retrieved October 28, 2026, from https://git-scm.com/',
    'Guo, C., Pleiss, G., Sun, Y., & Weinberger, K. Q. (2017). On calibration of modern neural networks. In *Proceedings of the 34th International Conference on Machine Learning* (pp. 1321\u20131330). PMLR.',
    'Hunicke, R. (2005). The case for dynamic difficulty adjustment in games. In *Proceedings of the 2005 ACM SIGCHI International Conference on Advances in Computer Entertainment Technology* (pp. 429\u2013433). https://doi.org/10.1145/1178477.1178573',
    'katopz. (n.d.). *katgpt-rs* [Computer software]. GitHub. Retrieved October 28, 2026, from https://github.com/katopz/katgpt-rs',
    'Lakens, D. (2013). Calculating and reporting effect sizes to facilitate cumulative science: A practical primer for t-tests and ANOVAs. *Frontiers in Psychology, 4*, Article 863. https://doi.org/10.3389/fpsyg.2013.00863',
    'Li, L., Chu, W., Langford, J., & Schapire, R. E. (2010, April). A contextual-bandit approach to personalized news article recommendation. In *Proceedings of the 19th International Conference on World Wide Web* (pp. 661\u2013670).',
    'Marsaglia, G., & Tsang, W. W. (2000). A simple method for generating gamma variables. *ACM Transactions on Mathematical Software, 26*(3), 363\u2013372. https://doi.org/10.1145/358407.358414',
    'Microsoft. (n.d.). *.NET documentation*. Retrieved October 28, 2026, from https://learn.microsoft.com/en-us/dotnet/',
    'Moore, E. F. (1959). The shortest path through a maze. In *Proceedings of the International Symposium on the Theory of Switching, Part II* (pp. 285\u2013292). Harvard University Press.',
    'Nadaraya, E. A. (1964). On estimating regression. *Theory of Probability & Its Applications, 9*(1), 141\u2013142. https://doi.org/10.1137/1109020',
    'Noll, L., Vo, K., Eastlake, D., 3rd, & Hansen, T. (2026). *The FNV non-cryptographic hash algorithm* (RFC 9923). RFC Editor. https://doi.org/10.17487/RFC9923',
    'NUnit Project. (n.d.). *NUnit* [Computer software]. Retrieved October 28, 2026, from https://nunit.org/',
    'O\u2019Neill, M. E. (2014). *PCG: A family of simple fast space-efficient statistically good algorithms for random number generation* (Technical Report HMC-CS-2014-0905). Harvey Mudd College.',
    'Python Software Foundation. (n.d.). *Python* [Computer software]. Retrieved October 28, 2026, from https://www.python.org/',
    'Russo, D. J., Van Roy, B., Kazerouni, A., Osband, I., & Wen, Z. (2018). A tutorial on Thompson sampling. *Foundations and Trends in Machine Learning, 11*(1), 1\u201396. https://doi.org/10.1561/2200000070',
    'Shannon, C. E. (1948). A mathematical theory of communication. *Bell System Technical Journal, 27*(3), 379\u2013423. https://doi.org/10.1002/j.1538-7305.1948.tb01338.x',
    'Spronck, P., Ponsen, M., Sprinkhuizen-Kuyper, I., & Postma, E. (2006). Adaptive game AI with dynamic scripting. *Machine Learning, 63*(3), 217\u2013248. https://doi.org/10.1007/s10994-006-6205-6',
    'Sutoyo, R., Winata, D., Oliviani, K., & Supriyadi, D. M. (2015). Dynamic difficulty adjustment in tower defence. *Procedia Computer Science, 59*, 435\u2013444. https://doi.org/10.1016/j.procs.2015.07.563',
    'Sutton, R. S., & Barto, A. G. (2018). *Reinforcement learning: An introduction* (2nd ed.). MIT Press.',
    'Thompson, W. R. (1933). On the likelihood that one unknown probability exceeds another in view of the evidence of two samples. *Biometrika, 25*(3\u20134), 285\u2013294. https://doi.org/10.1093/biomet/25.3-4.285',
    'Unity Technologies. (2026). *Unity 6 user manual*. Retrieved October 28, 2026, from https://docs.unity3d.com/Manual/',
    'Walker, E., & Nowacki, A. S. (2011). Understanding equivalence and noninferiority testing. *Journal of General Internal Medicine, 26*(2), 192\u2013196. https://doi.org/10.1007/s11606-010-1513-8',
    'Watson, G. S. (1964). Smooth regression analysis. *Sankhy\u0101: The Indian Journal of Statistics, Series A, 26*(4), 359\u2013372.',
    'Wilcoxon, F. (1945). Individual comparisons by ranking methods. *Biometrics Bulletin, 1*(6), 80\u201383. https://doi.org/10.2307/3001968',
    'Yannakakis, G. N., & Togelius, J. (2018). *Artificial intelligence and games*. Springer. https://doi.org/10.1007/978-3-319-63519-4',
  ].map((t) => new Paragraph({ spacing: { after: 120, line: 264 }, indent: { left: 720, hanging: 720 }, children: runs(t, { size: 20 }) })),
];

// Lists of figures and tables (static, built after the content so the numbers are known).
function lists() {
  const out = [new Paragraph({ pageBreakBefore: true, spacing: { after: 160 }, children: [new TextRun({ text: 'List of Figures', bold: true, size: 32, color: '1E3A5F' })] })];
  figures.forEach((c, i) => out.push(new Paragraph({ spacing: { after: 60 }, indent: { left: 1134, hanging: 1134 }, children: [new TextRun({ text: `Figure ${i + 1}\t`, bold: true, size: 20 }), new TextRun({ text: c.replace(/[*`]/g, '').split(/(?<=[.:]) /)[0].replace(/[.:]$/, ''), size: 20 })], tabStops: [{ type: TabStopType.LEFT, position: 1134 }] })));
  out.push(new Paragraph({ spacing: { before: 320, after: 160 }, children: [new TextRun({ text: 'List of Tables', bold: true, size: 32, color: '1E3A5F' })] }));
  tables.forEach((c, i) => out.push(new Paragraph({ spacing: { after: 60 }, indent: { left: 1134, hanging: 1134 }, children: [new TextRun({ text: `Table ${i + 1}\t`, bold: true, size: 20 }), new TextRun({ text: c.replace(/[*`]/g, ''), size: 20 })], tabStops: [{ type: TabStopType.LEFT, position: 1134 }] })));
  return out;
}

// Body first, so figure and table numbers are assigned in reading order.
const body = [...intro, ...lit, ...deliver, ...method, ...plan, ...refs, ...declarations, ...glossary];

const doc = new Document({
  creator: 'Ten', title: 'An Adaptive Wave Director for a Maze Tower Defense - Project Proposal',
  features: { updateFields: true },
  styles: {
    default: { document: { run: { font: FONT, size: 21 } } },
    paragraphStyles: [
      { id: 'Heading1', name: 'Heading 1', basedOn: 'Normal', next: 'Normal', quickFormat: true,
        run: { size: 32, bold: true, font: FONT, color: '1E3A5F' }, paragraph: { spacing: { before: 120, after: 240 }, outlineLevel: 0 } },
      { id: 'Heading2', name: 'Heading 2', basedOn: 'Normal', next: 'Normal', quickFormat: true,
        run: { size: 26, bold: true, font: FONT, color: '1E3A5F' }, paragraph: { spacing: { before: 280, after: 120 }, outlineLevel: 1, keepNext: true } },
      { id: 'Heading3', name: 'Heading 3', basedOn: 'Normal', next: 'Normal', quickFormat: true,
        run: { size: 22, bold: true, font: FONT, color: '334155' }, paragraph: { spacing: { before: 200, after: 80 }, outlineLevel: 2, keepNext: true } },
    ],
  },
  numbering: {
    config: [
      { reference: 'bullets', levels: [
        { level: 0, format: LevelFormat.BULLET, text: '\u2022', alignment: AlignmentType.LEFT, style: { paragraph: { indent: { left: 567, hanging: 283 } } } },
        { level: 1, format: LevelFormat.BULLET, text: '\u2013', alignment: AlignmentType.LEFT, style: { paragraph: { indent: { left: 1134, hanging: 283 } } } } ] },
      { reference: 'num1', levels: [
        { level: 0, format: LevelFormat.DECIMAL, text: '%1.', alignment: AlignmentType.LEFT, style: { paragraph: { indent: { left: 567, hanging: 340 } } } } ] },
    ],
  },
  sections: [
    { properties: { page: { size: { width: 11906, height: 16838 }, margin: { top: 1440, right: 1440, bottom: 1440, left: 1440 } } },
      children: cover },
    { properties: { page: { size: { width: 11906, height: 16838 }, margin: { top: 1440, right: 1440, bottom: 1440, left: 1440 } } },
      footers: { default: new Footer({ children: [new Paragraph({ alignment: AlignmentType.CENTER, children: [new TextRun({ children: [PageNumber.CURRENT], size: 18, color: '64748B' })] })] }) },
      children: [...toc, ...lists(), ...abstract, ...body] },
  ],
});

Packer.toBuffer(doc).then((buf) => {
  fs.writeFileSync(path.join(ROOT, process.env.OUT || 'Proposal-2026-12.docx'), buf);
  console.log('wrote', path.join(ROOT, process.env.OUT || 'Proposal-2026-12.docx'), figures.length, 'figures', tables.length, 'tables');
});
