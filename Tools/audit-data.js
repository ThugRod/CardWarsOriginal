// Checks every cross-reference in the game's JSON tables. Run: node Tools/audit-data.js
// Exits 1 if anything that would crash or break a match is found.
const fs = require('fs'), path = require('path');
const root = path.join(__dirname, '..'), bp = path.join(root, 'Assets/StreamingAssets/Blueprints');
const load = n => JSON.parse(fs.readFileSync(path.join(bp, `db_${n}.json`), 'utf8').replace(/^\uFEFF/, ''));
const ids = (n, k = 'ID') => new Set(load(n).map(r => r[k]).filter(Boolean));
const errs = [], err = (...a) => errs.push(a.join(' '));
const warns = [], warn = (...a) => warns.push(a.join(' '));

const files = [];
(function walk(d) { for (const e of fs.readdirSync(d, { withFileTypes: true })) { const p = path.join(d, e.name); e.isDirectory() ? walk(p) : files.push(p.replace(/\\/g, '/')); } })(path.join(root, 'Assets'));
const names = new Set(files.filter(f => !f.endsWith('.meta')).map(f => path.basename(f).replace(/\.[^.]+$/, '').toLowerCase()));
const scripts = new Set(files.filter(f => f.endsWith('.cs')).map(f => path.basename(f, '.cs')));
const asset = n => names.has(n.toLowerCase());

const chars = ids('Characters'), leaders = ids('Leaders'), quests = load('Quest'), questIds = ids('Quest', 'QuestID');
const cards = new Set([...ids('Creatures'), ...ids('Buildings'), ...ids('Spells')]);
const decks = ids('Decks', 'DeckID'), drops = ids('DropProfile', 'DropProfileID'), conds = ids('QuestConditions');
const known = id => cards.has(id) || leaders.has(id);

const dup = (n, k = 'ID') => { const s = new Set(); for (const r of load(n)) { if (r[k] && s.has(r[k])) err(n, 'duplicate', r[k]); s.add(r[k]); } };
['Characters', 'Leaders', 'Creatures', 'Buildings', 'Spells', 'QuestConditions'].forEach(n => dup(n));
dup('Quest', 'QuestID'); dup('Tutorials', 'Tutorial_ID');

const anims = ['Idle', 'Fidget', 'CardIdle', 'PlayCard', 'LastCard', 'PlayRare', 'PlayRareLastCard', 'IntroP1', 'IntroP2', 'Happy', 'Sad', 'Defeated', 'DweebDrink'];
for (const c of load('Characters')) {
  for (const a of anims) if (c[a] && !asset(c[a])) err('Character', c.ID, a, 'missing clip', c[a]);
  if (c.Prefab && !asset(c.Prefab)) err('Character', c.ID, 'missing prefab', c.Prefab);
  if (c.GoVO && !asset(c.GoVO)) warn('Character', c.ID, 'missing GoVO', c.GoVO);
}
const schemes = ids('LvUpScheme', 'LvUpSchemeID');
for (const l of load('Leaders')) {
  if (!l.ID) continue;
  if (!chars.has(l.CharacterID)) err('Leader', l.ID, 'missing character', l.CharacterID);
  if (!asset(l.IconAtlas)) err('Leader', l.ID, 'missing atlas', l.IconAtlas);
  if (l.ScriptName && !scripts.has(l.ScriptName)) err('Leader', l.ID, 'missing script', l.ScriptName);
  if (!schemes.has(l.LvUpSchemeID)) err('Leader', l.ID, 'missing level scheme', l.LvUpSchemeID);
}
const UNREACHABLE = new Set(['8001']); // leftover test quest; nothing links to it
for (const q of quests) {
  const w = `Quest ${q.QuestID} (${q.QuestType})`;
  if (!q.QuestID) continue;
  if (!chars.has(q.Opponent)) err(w, 'missing opponent', q.Opponent);
  if (!leaders.has(q.LeaderID)) err(w, 'missing leader', q.LeaderID);
  if (!decks.has(q.Deck) && q.Deck !== '_PLAYER_CLONE_DECK' && !UNREACHABLE.has(q.QuestID)) err(w, 'missing deck', q.Deck);
  if (q.DropProfileID && !drops.has(q.DropProfileID)) err(w, 'missing drop profile', q.DropProfileID);
  if (q.LeaderAwarded && !leaders.has(q.LeaderAwarded)) err(w, 'missing awarded leader', q.LeaderAwarded);
  for (const k of ['Condition1', 'Condition2', 'Condition3']) if (q[k] && !conds.has(q[k])) err(w, 'missing condition', q[k]);
  for (const k of ['LevelPrefab', 'TablePrefab', 'ChairPrefab']) if (q[k] && !asset(q[k])) err(w, 'missing', k, q[k]);
  for (let i = 1; i < 9; i++) if (q['CardDrop' + i] && !known(q['CardDrop' + i])) err(w, 'missing card drop', q['CardDrop' + i]);
  for (const k of ['UnlockQuestIDs1', 'UnlockQuestIDs2', 'UnlockQuestIDs3']) for (const u of (q[k] || '').split(',')) if (u.trim() && !questIds.has(u.trim())) err(w, 'unlocks missing quest', u);
  for (const u of (q.RestrictedLeaders || '').split(',')) if (u.trim() && !leaders.has(u.trim())) err(w, 'restricts missing leader', u);
}
for (const x of load('QuestExtra')) {
  if (x.QuestID && !questIds.has(x.QuestID)) err('QuestExtra missing quest', x.QuestID);
  if (x.PlayerDeck && !decks.has(x.PlayerDeck)) err('QuestExtra', x.QuestID, 'missing deck', x.PlayerDeck);
  if (x.PlayerLeader && !leaders.has(x.PlayerLeader)) err('QuestExtra', x.QuestID, 'missing leader', x.PlayerLeader);
}
for (const n of ['Creatures', 'Buildings', 'Spells']) for (const c of load(n)) {
  if (c.ScriptName && !scripts.has(c.ScriptName)) err(n, c.ID, 'missing script', c.ScriptName);
  if (c.IconAtlas && !asset(c.IconAtlas)) err(n, c.ID, 'missing atlas', c.IconAtlas);
  if (c.ObjectName && !asset(c.ObjectName)) err(n, c.ID, 'missing model', c.ObjectName);
}
let deck = ''; const seen = new Set();
for (const d of load('Decks')) {
  if (d.DeckID) deck = d.DeckID;
  if (d.Cards && !known(d.Cards) && !seen.has(deck + d.Cards)) { seen.add(deck + d.Cards); err('Deck', deck, 'missing card', d.Cards); }
}
for (const f of load('Fusion')) {
  if (f.Card_ID && !cards.has(f.Card_ID)) err('Recipe missing card', f.Card_ID);
  for (let i = 1; i < 6; i++) if (f[`C${i}_Name`] && !cards.has(f[`C${i}_Name`])) err('Recipe', f.Card_ID, 'missing ingredient', f[`C${i}_Name`]);
}
for (const g of load('GachaWeights')) if (g.CardID && !known(g.CardID)) {
  const canDrop = Object.entries(g).some(([k, v]) => k !== 'CardID' && Number(v) > 0);
  (canDrop ? err : warn)('Chest missing card', g.CardID);
}
for (const r of load('ElFisto')) if (!questIds.has(r.QuestID)) err('ElFisto missing quest', r.QuestID);
for (const r of load('DungeonQuestList')) if (r.questID && !questIds.has(r.questID)) err('Dungeon missing quest', r.questID);
for (const s of load('SideQuests')) {
  for (const u of (s.ValidQuestIDs || '').split(',')) if (u.trim() && !questIds.has(u.trim())) err('SideQuest', s.QuestID, 'missing quest', u);
  if (s.InitialCardID && !known(s.InitialCardID)) err('SideQuest', s.QuestID, 'missing card', s.InitialCardID);
}
if (warns.length) console.log('Harmless gaps:\n  ' + warns.join('\n  '));
console.log(errs.length ? errs.join('\n') : 'All references resolve.');
console.log(errs.length, 'problem(s)');
process.exit(errs.length ? 1 : 0);
