#!/usr/bin/env node
// 从 quick-quake.hta 里抽出 MODES / BOT_NAMES / buildArgs，对 12 种模式 × insta 开关做参数拼装回归。
// 用法：node tools/test-args.js      （不需要浏览器，不碰游戏）
const fs = require('fs');
const path = require('path');

const hta = path.join(__dirname, '..', 'quick-quake.hta');
const src = fs.readFileSync(hta, 'utf8');

function grabArr(name) {
  const re = new RegExp('var ' + name + '\\s*=[\\s\\S]*?\\n\\];', 'm');
  const m = src.match(re);
  if (!m) throw new Error('抽不到 ' + name + '，quick-quake.hta 结构改过？');
  return m[0];
}
const fn = (src.match(/function buildArgs[\s\S]*?\n\}/) || [''])[0];
if (!fn) throw new Error('抽不到 buildArgs');

const ctx = {};
new Function('exports',
  [grabArr('MODES'), grabArr('BOT_NAMES'), fn,
   'exports.MODES = MODES; exports.BOT_NAMES = BOT_NAMES; exports.buildArgs = buildArgs;'].join('\n')
)(ctx);
const { MODES, BOT_NAMES, buildArgs } = ctx;

let fail = 0;
const eq = (cond, msg) => { if (!cond) { console.log('  FAIL ' + msg); fail++; } };

console.log(`模式 ${MODES.length}: ${MODES.map(m => m.id).join(' ')}`);
console.log(`bot 名单 ${BOT_NAMES.length}: ${BOT_NAMES[0]} … ${BOT_NAMES[BOT_NAMES.length - 1]}`);

for (const mode of MODES) {
  for (const insta of [false, true]) {
    const tag = mode.id + (insta ? '/insta' : '');
    const s = buildArgs({ mode, map: 'aerowalk', bots: 7, skill: 3, insta, extra: '+set timelimit 10' });
    const count = mode.duel ? 1 : 7;   // 竞速不再强制 ≥1：0 个 = 准备阶段单人计时
    const slots = Math.min(16, Math.max(4, count + 1));
    const iMap = s.indexOf('+map');

    eq(+s.match(/\+set sv_maxclients (\d+)/)[1] === slots, `${tag} sv_maxclients 应为 ${slots}`);
    eq((s.match(/\+addbot/g) || []).length === count, `${tag} addbot 应为 ${count} 条`);
    eq(/\+map aerowalk \w+/.exec(s)[0].split(' ')[2] === mode.id, `${tag} +map 尾部模式 id`);
    // 追加参数排在玩法块之后、仍然在 +map 之后：工厂块会覆盖更早的 +set，人工覆盖必须最后写
    eq(s.indexOf('+set timelimit 10') > iMap, `${tag} 追加参数在 +map 之后`);
    if (count > 0) eq(s.lastIndexOf('+addbot') > iMap, `${tag} addbot 在 +map 之后`);
    eq(/\+team [RBF]$/.test(s.trim()), `${tag} 结尾收在 +team`);

    // 玩法块必须在 +map 与第一条 addbot 之间（1.3.7：写在 +map 前会被工厂块盖掉）
    const iBot = s.indexOf('+addbot');
    const block = s.slice(iMap, iBot < 0 ? s.length : iBot);
    const need = insta ? ['g_instagib', 'g_loadout 0', 'g_startingWeapons 65', 'dmflags 28']
                       : ['dmflags 0', 'timelimit 0', 'fraglimit 30', 'g_loadout 1'];
    for (const k of need) {
      eq(block.indexOf('+set ' + k) >= 0, `${tag} ${k} 应落在 +map 之后`);
    }
    if (mode.id === 'ft') {
      eq(s.indexOf('+set g_gametype 9') < iMap, `${tag} g_gametype 必须在 +map 之前（否则引擎重开一局）`);
    }

    // 玩法块前后各写一遍（载入期 + 压住工厂），同名 cvar 至多两次且两次的值必须一样；
    // 用户 extra 与内置重名是设计内行为：后写的赢，所以 timelimit 不参与这条检查
    const pairs = [...s.matchAll(/\+set (\w+)(?: (\S+))?/g)].map(m => [m[1], m[2] || '']);
    const byKey = {};
    for (const [k, v] of pairs) (byKey[k] = byKey[k] || []).push(v);
    const tooMany = Object.keys(byKey).filter(k => k !== 'timelimit' && byKey[k].length > 2);
    eq(tooMany.length === 0, `${tag} 同名 cvar 出现超过两次: ${tooMany.join(',')}`);
    const uneven = Object.keys(byKey).filter(k => k !== 'timelimit' &&
      byKey[k].length === 2 && byKey[k][0] !== byKey[k][1]);
    eq(uneven.length === 0, `${tag} 前后两遍取值不一致: ${uneven.join(',')}`);
    const key = insta ? 'g_instagib' : 'g_loadout';
    eq((byKey[key] || []).length === 2, `${tag} ${key} 应前后各一次，实际 ${(byKey[key] || []).length}`);

    if (insta) {
      eq(/\+set g_instagib 1/.test(s) && /\+set g_startingWeapons 65/.test(s), `${tag} insta 参数齐全`);
      eq(/\+set g_loadout 0/.test(s) && !/\+set g_loadout 1/.test(s), `${tag} insta 关掉 loadout`);
    } else {
      eq(/\+set dmflags 0/.test(s) && /\+set timelimit 0/.test(s) &&
         /\+set fraglimit 30/.test(s) && /\+set g_loadout 1/.test(s), `${tag} 非 insta 四条自愈`);
      eq(!/\+set g_instagib/.test(s), `${tag} 非 insta 不带 g_instagib`);
    }
    if (mode.id === 'ft') eq(/\+set g_freeze 1/.test(s) && /\+set g_gametype 9/.test(s), `${tag} freeze 专用参数`);
    if (mode.team && count > 1) {
      const teams = [...s.matchAll(/\+addbot \S+ \d+ ([RBF])/g)].map(m => m[1]);
      eq(teams.every(t => t === 'R' || t === 'B'), `${tag} 队伍标记 ${teams.join('')}`);
      eq(teams[0] !== teams[1], `${tag} 两队交替`);
    }

    // 玩家自动落地尾巴：+wait N +team X 两次，X 为 F（非组队）或人少的一队（组队）
    // race 与其它模式同用 F 尾巴（竞速图的 spawn 点是 START 门，不需要分队）
    {
      const tail = [...s.matchAll(/\+wait (\d+) \+team (\w)/g)];
      eq(tail.length === 2, `${tag} team 尾巴应为 2 段，实际 ${tail.length}`);
      const want = mode.team ? 'B' : 'F';   // 7 个 bot：R×4 / B×3，玩家补 B
      eq(tail.every(t => t[2] === want), `${tag} 玩家应进 ${want}，实际 ${tail.map(t => t[2]).join('')}`);
      eq(s.trim().endsWith('+team ' + want), `${tag} 尾巴收在 +team`);
    if (mode.id === 'race') {
      const r0 = buildArgs({ mode, map: 'arkinholm', bots: 0, skill: 3, insta: false });
      eq(!/\+addbot/.test(r0), 'race 0 bot 不带 addbot');
      eq(/\+set sv_maxclients 4/.test(r0), 'race 0 bot 槽位夹到 4');
      eq(/\+map arkinholm race/.test(r0), 'race 0 bot 仍带 +map');
    }
      eq(s.indexOf('+wait') > s.lastIndexOf('+addbot'), `${tag} team 尾巴在所有 addbot 之后`);
    }
  }
}

const ffa = MODES.find(m => m.id === 'ffa');
eq(/sv_maxclients 16/.test(buildArgs({ mode: ffa, map: 'x', bots: 20, skill: 1, insta: false })), 'bot 过多夹到 16 槽');
eq(/sv_maxclients 4/.test(buildArgs({ mode: ffa, map: 'x', bots: 0, skill: 1, insta: false })), 'bot 过少夹到 4 槽');
eq((buildArgs({ mode: ffa, map: 'x', bots: 10, skill: 5, insta: true }).match(/\+addbot/g) || []).length === 10, '10 bot 全量展开');
eq(/\+addbot keel 5 F/.test(buildArgs({ mode: ffa, map: 'x', bots: 1, skill: 5, insta: false })), '难度原样进参数');

console.log(fail ? `\n${fail} 项失败` : '\nALL PASS（12 模式 × insta 开关 + 边界）');
process.exit(fail ? 1 : 0);
