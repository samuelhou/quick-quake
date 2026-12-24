#!/usr/bin/env node
// 从 quick-quake.hta 里抽出 MODES / BOT_NAMES / buildArgs，对 12 种模式 × 3 种变体做参数拼装回归。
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
const fnAim = (src.match(/function aimSkill[\s\S]*?\n\}/) || [''])[0];
if (!fnAim) throw new Error('抽不到 aimSkill');

const ctx = {};
new Function('exports',
  [grabArr('MODES'), grabArr('BOT_NAMES'), grabArr('AIM_INSTA'), fnAim, fn,
   'exports.MODES = MODES; exports.BOT_NAMES = BOT_NAMES; exports.buildArgs = buildArgs;'].join('\n')
)(ctx);
const { MODES, BOT_NAMES, buildArgs } = ctx;

let fail = 0;
const eq = (cond, msg) => { if (!cond) { console.log('  FAIL ' + msg); fail++; } };

// 每个变体在 +map 之后必须出现的 cvar（值写全，防止只改名字没改值）
const NEED = {
  def: ['dmflags 0', 'timelimit 0', 'fraglimit 30', 'g_loadout 1', 'g_instagib 0',
        'g_spawnItemWeapons 1', 'g_infiniteAmmo 0', 'g_vampiricDamage 0'],
  lg: ['g_startingWeapons 33', 'g_spawnItemWeapons 0',
       'g_infiniteAmmo 1', 'g_vampiricDamage 1', 'g_loadout 0',
       'dmflags 0', 'timelimit 0', 'fraglimit 30'],
  insta: ['g_dropCmds 0', 'g_spawnArmor 0', 'dmflags 28', 'g_instagib 1', 'g_startingWeapons 65',
          'timelimit 15', 'g_allowKill 0', 'fraglimit 50', 'g_overtime 0', 'g_loadout 0',
          'g_spawnItemWeapons 1', 'g_infiniteAmmo 0', 'g_vampiricDamage 0'],
};
// default 故意不碰 g_startingWeapons：它是 CA / TDM 工厂布景的一部分；LG 不该带 instagib 专用项
const FORBID = {
  def: ['g_startingWeapons'],
  lg: ['g_dropCmds', 'g_spawnArmor', 'g_allowKill', 'g_overtime', 'g_instagib'],
  insta: [],
};
// 用来验「前后各一遍」的标志 cvar
const MARK = { def: 'g_instagib', lg: 'g_spawnItemWeapons', insta: 'g_instagib' };
// 地图物品总闸：七个开关，LG 全清，且只写在 +map 之前（写两遍会撞 1023）
const ITEM_CVARS = ['g_spawnItemArmor', 'g_spawnItemHealth', 'g_spawnItemAmmo',
                    'g_spawnItemPowerup', 'g_spawnItemHoldable', 'g_spawnItemRune'];
// +map 之前只允许出现「载图即刻生效」的那几条，其余一律留到 +map 之后（控 .lnk 长度）
const PRE_OK = new Set(['g_instagib', 'g_spawnItemWeapons', 'g_spawnArmor', 'g_startingWeapons', 'g_loadout',
  'g_spawnItemArmor', 'g_spawnItemHealth', 'g_spawnItemAmmo', 'g_spawnItemPowerup', 'g_spawnItemHoldable', 'g_spawnItemRune']);
const VARIANTS = ['def', 'lg', 'insta'];

console.log(`模式 ${MODES.length}: ${MODES.map(m => m.id).join(' ')}`);
console.log(`bot 名单 ${BOT_NAMES.length}: ${BOT_NAMES[0]} … ${BOT_NAMES[BOT_NAMES.length - 1]}`);

// 1.4.18：名单照 pak00.pk3 的 scripts/bots.txt 补齐
{
  eq(BOT_NAMES.length === 33, `名单应为 33 个，实际 ${BOT_NAMES.length}`);
  eq(new Set(BOT_NAMES).size === BOT_NAMES.length, '名单有重名');
  eq(BOT_NAMES.every(n => /^[a-z0-9]+$/.test(n)), '名字只该是小写字母数字');
  eq(BOT_NAMES.includes('demona') && BOT_NAMES.includes('daemia'), '缺 Demona / Daemia');
  eq(BOT_NAMES.includes('hossman') && BOT_NAMES.includes('patriot') && BOT_NAMES.includes('stripe') && BOT_NAMES.includes('james'), '缺 Hossman / Patriot / Stripe / James');
  eq(!BOT_NAMES.includes('cadaver'), 'cadaver 在 QL 的 bots.txt 里没有，不该留在名单');
  eq(!BOT_NAMES.includes('trainer'), 'Trainer 是练习假人，不该进名单');
}

let maxLnk = 0, maxWhere = '';
for (const mode of MODES) {
  for (const variant of VARIANTS) {
    const tag = mode.id + '/' + variant;
    const s = buildArgs({ mode, map: 'aerowalk', bots: 7, skill: 3, variant, extra: '+set timelimit 10' });
    const count = mode.duel ? 1 : 7;   // 竞速不强制 ≥1：0 个 = 准备阶段单人计时
    const slots = Math.min(16, Math.max(4, count + 1));
    const iMap = s.indexOf('+map');
    // 1.4.18 起三个变体的玩法块都走裸写（`+g_instagib 1`），把 +set 折成 + 之后
    // 两种写法在结构检查里等价；只用于检查，原始串仍留着核对写法本身
    const n = s.replace(/\+set /g, '+');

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
    const nblock = n.slice(n.indexOf('+map'), n.indexOf('+addbot') < 0 ? n.length : n.indexOf('+addbot'));
    for (const k of NEED[variant]) {
      eq(nblock.indexOf('+' + k) >= 0, `${tag} ${k} 应落在 +map 之后`);
    }
    for (const k of FORBID[variant]) {
      eq(nblock.indexOf('+' + k) < 0, `${tag} 不该出现 ${k}`);
    }
    if (mode.id === 'ft') {
      eq(s.indexOf('+set g_gametype 9') < iMap, `${tag} g_gametype 必须在 +map 之前（否则引擎重开一局）`);
    }

    // 玩法块前后各写一遍（载入期 + 压住工厂），同名 cvar 至多两次且两次的值必须一样；
    // 用户 extra 与内置重名是设计内行为：后写的赢，所以 timelimit 不参与这条检查
    const CMDS = new Set(['map', 'addbot', 'team', 'wait', 'bot_challenge', 'bot_thinktime', 'bot_instaGibAimSkill']);
    const pairs = [...n.matchAll(/\+(\w+)(?: (\S+))?/g)].map(m => [m[1], m[2] || ''])
      .filter(([k]) => !CMDS.has(k));
    const byKey = {};
    for (const [k, v] of pairs) (byKey[k] = byKey[k] || []).push(v);
    const tooMany = Object.keys(byKey).filter(k => k !== 'timelimit' && byKey[k].length > 2);
    eq(tooMany.length === 0, `${tag} 同名 cvar 出现超过两次: ${tooMany.join(',')}`);
    const uneven = Object.keys(byKey).filter(k => k !== 'timelimit' &&
      byKey[k].length === 2 && byKey[k][0] !== byKey[k][1]);
    eq(uneven.length === 0, `${tag} 前后两遍取值不一致: ${uneven.join(',')}`);
    const pre = s.slice(0, iMap);
    const preKeys = [...pre.matchAll(/\+set (\w+)/g)].map(m => m[1]).filter(k => !k.startsWith('bot_') && k !== 'com_introPlayed' && k !== 'sv_maxclients' && k !== 'g_doWarmup' && k !== 'sv_warmupReadyPercentage' && k !== 'g_warmup' && k !== 'g_freeze' && k !== 'g_gametype');
    const preBad = preKeys.filter(k => !PRE_OK.has(k));
    eq(preBad.length === 0, `${tag} +map 前混进了非载图项: ${preBad.join(',')}`);
    eq(preKeys.includes('g_instagib') || variant !== 'insta', `${tag} +map 前应带 g_instagib`);
    // 物品总闸：LG 必须在 +map 之前关掉全部六个，别的变体一条都不许出现
    const missItem = ITEM_CVARS.filter(k => !pre.includes('+set ' + k + ' 0'));
    if (variant === 'lg') eq(missItem.length === 0, `${tag} 物品总闸缺: ${missItem.join(',')}`);
    else eq(preKeys.every(k => ITEM_CVARS.indexOf(k) < 0), `${tag} 不该关物品总闸`);
    const key = MARK[variant];
    eq((byKey[key] || []).length === 2, `${tag} ${key} 应前后各一次，实际 ${(byKey[key] || []).length}`);

    // 1.4.16：bot 属性两条走裸 cvar 命令（省 8 字符），必须落在 +map 与第一条 addbot 之间
    // ——bot 出生那一刻就按这两条走，晚一帧就是另一场游戏
    const iChal = s.indexOf('+bot_challenge ');
    const iThink = s.indexOf('+bot_thinktime ');
    eq(iChal > iMap && iChal < iBot, `${tag} bot_challenge 应在 +map 与 addbot 之间`);
    eq(iThink > iMap && iThink < iBot, `${tag} bot_thinktime 应在 +map 与 addbot 之间`);
    eq(/\+bot_challenge 1 /.test(s), `${tag} 默认应为 bot_challenge 1`);
    eq(/\+bot_thinktime 100 /.test(s), `${tag} 默认应为 bot_thinktime 100`);
    eq(!/\+set bot_challenge|\+set bot_thinktime/.test(s), `${tag} 不该再用 +set 写 bot 属性`);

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
    }
  }

  // 1.4.17：instagib 的 bot 准度映射，且只在 insta 变体出现
  for (let sk = 1; sk <= 5; sk++) {
    const want = ['0.2', '0.4', '0.6', '0.8', '1.0'][sk - 1];
    const s = buildArgs({ mode, map: 'aerowalk', bots: 3, skill: sk, variant: 'insta', extra: '' });
    eq(new RegExp('\\+bot_instaGibAimSkill ' + want.replace('.', '\\.') + '( |$)').test(s),
       `${mode.id}/insta skill ${sk} 应映射 aim ${want}`);
    eq(!/\+set bot_instaGibAimSkill/.test(s), `${mode.id}/insta aim 走裸写`);
  }
  {
    const s = buildArgs({ mode, map: 'aerowalk', bots: 3, skill: 3, variant: 'lg', extra: '' });
    eq(!/instaGibAimSkill/.test(s), `${mode.id}/lg 不写 aim skill`);
    const s2 = buildArgs({ mode, map: 'aerowalk', bots: 3, skill: 3, variant: 'def', extra: '' });
    eq(!/instaGibAimSkill/.test(s2), `${mode.id}/def 不写 aim skill`);
  }

  // .lnk 的 Arguments 字段上限 1023：拿最坏情况（满员 15 bot）也量一遍
  for (const variant of VARIANTS) {
    const worst = '-applaunch 282440 ' + buildArgs({ mode, map: 'aerowalk', bots: 15, skill: 5, variant, extra: '' });
    if (worst.length > maxLnk) { maxLnk = worst.length; maxWhere = mode.id + '/' + variant; }
  }
}

for (const variant of VARIANTS) {
  const r0 = buildArgs({ mode: MODES.find(m => m.id === 'race'), map: 'arkinholm', bots: 0, skill: 3, variant });
  eq(!/\+addbot/.test(r0), `race/${variant} 0 bot 不带 addbot`);
  eq(/\+set sv_maxclients 4/.test(r0), `race/${variant} 0 bot 槽位夹到 4`);
  eq(/\+map arkinholm race/.test(r0), `race/${variant} 0 bot 仍带 +map`);
}

// 1.4.17：insta 的玩法块在 +map 之后必须裸写，PRE_KEEP 那几条在 +map 之前必须还是 +set
{
  const s = buildArgs({ mode: MODES.find(m => m.id === 'ffa'),
                        map: 'aerowalk', bots: 2, skill: 3, variant: 'insta', extra: '' });
  const pre = s.split(' +map ')[0], post = s.split(' +map ')[1];
  eq(/\+set g_instagib 1/.test(pre), 'insta +map 之前 g_instagib 必须用 +set（cvar 还没注册）');
  eq(/\+g_instagib 1/.test(post) && !/\+set g_instagib 1/.test(post), 'insta +map 之后 g_instagib 裸写');
  eq(/\+dmflags 28/.test(post) && !/\+set dmflags 28/.test(post), 'insta +map 之后 dmflags 裸写');
  eq(/\+bot_instaGibAimSkill 0\.6 /.test(post), 'aim skill 排在 +map 之后');
  eq(post.indexOf('+bot_instaGibAimSkill') < post.indexOf('+addbot'), 'aim skill 必须早于 +addbot');

  const lg = buildArgs({ mode: MODES.find(m => m.id === 'ffa'), map: 'aerowalk', bots: 2, skill: 3, variant: 'lg', extra: '' });
  const lgPost = lg.split(' +map ')[1];
  eq(/\+g_vampiricDamage 1/.test(lgPost) && !/\+set g_vampiricDamage/.test(lgPost), 'lg +map 之后也裸写');
  eq(/\+g_infiniteAmmo 1/.test(lgPost) && !/\+set g_infiniteAmmo/.test(lgPost), 'lg 无限弹药也裸写');
  const dflt = buildArgs({ mode: MODES.find(m => m.id === 'ffa'), map: 'aerowalk', bots: 2, skill: 3, variant: 'def', extra: '' });
  const defPost = dflt.split(' +map ')[1];
  eq(/\+dmflags 0/.test(defPost) && !/\+set dmflags/.test(defPost), 'def +map 之后也裸写');
  eq(/\+g_loadout 1/.test(defPost) && !/\+set g_loadout/.test(defPost), 'def 的 g_loadout 也裸写');
  eq(/\+set g_loadout 1/.test(dflt.split(' +map ')[0]), 'def +map 之前仍是 +set');
  // 1.4.18：这两个名字在 QL 的 game 库里根本不存在（三份游戏库搜不到字符串，实机裸写回
  // Unknown command），三个变体一条都不许再出现——别顺手加回去
  for (const variant of VARIANTS) {
    const v = buildArgs({ mode: MODES.find(m => m.id === 'ffa'), map: 'aerowalk', bots: 2, skill: 3, variant, extra: '' });
    eq(!/g_enableMachinegun/.test(v), `${variant} 不该再带 g_enableMachinegun`);
    eq(!/g_allWeapons/.test(v), `${variant} 不该再带 g_allWeapons`);
  }
}

const ffa = MODES.find(m => m.id === 'ffa');
eq(/sv_maxclients 16/.test(buildArgs({ mode: ffa, map: 'x', bots: 20, skill: 1, variant: 'def' })), 'bot 过多夹到 16 槽');
eq(/sv_maxclients 4/.test(buildArgs({ mode: ffa, map: 'x', bots: 0, skill: 1, variant: 'def' })), 'bot 过少夹到 4 槽');
eq((buildArgs({ mode: ffa, map: 'x', bots: 10, skill: 5, variant: 'insta' }).match(/\+addbot/g) || []).length === 10, '10 bot 全量展开');
eq(new RegExp('\\+addbot ' + BOT_NAMES[0] + ' 5 F').test(buildArgs({ mode: ffa, map: 'x', bots: 1, skill: 5, variant: 'def' })), '难度原样进参数');

// 变体不认识时退回 default，不能拼出空玩法块
{
  const s = buildArgs({ mode: ffa, map: 'x', bots: 1, skill: 3, variant: 'zzz' });
  eq(/\+set g_loadout 1/.test(s) && /\+set g_instagib 0/.test(s), '未知变体退回 default');
}

// 1.4.0：名字来源换成 o.order，缺省回落官方名单（老调用点、旧参数包都得照旧工作）
{
  const rev = BOT_NAMES.slice().reverse();
  const s1 = buildArgs({ mode: ffa, map: 'x', bots: 3, skill: 3, variant: 'def', order: rev });
  eq([...s1.matchAll(/\+addbot (\w+) /g)].map(m => m[1]).join(',') === rev.slice(0, 3).join(','),
     'o.order 决定谁先来');
  const s2 = buildArgs({ mode: ffa, map: 'x', bots: 3, skill: 3, variant: 'def', order: [] });
  eq([...s2.matchAll(/\+addbot (\w+) /g)].map(m => m[1]).join(',') === BOT_NAMES.slice(0, 3).join(','),
     'o.order 为空回落官方名单');
  const s3 = buildArgs({ mode: ffa, map: 'x', bots: BOT_NAMES.length + 7, skill: 3, variant: 'def', order: rev });
  eq((s3.match(/\+addbot/g) || []).length === BOT_NAMES.length + 7, 'order 短于 bot 数时循环取，不报错');
  const names = [...s3.matchAll(/\+addbot (\w+) /g)].map(m => m[1]);
  eq(names.slice(0, BOT_NAMES.length).join(',') === rev.join(','), 'order 循环一轮应走完整份顺序');
  eq(names.slice(BOT_NAMES.length).join(',') === rev.slice(0, 7).join(','), '循环第二轮从头接着来');
}

// 1.4.16：挑战模式关掉、思考时间拉到两头，参数要跟着走
{
  const s0 = buildArgs({ mode: ffa, map: 'x', bots: 2, skill: 3, variant: 'def', chal: 0, think: 0, extra: '' });
  eq(/\+bot_challenge 0 /.test(s0), '挑战模式关：bot_challenge 0');
  eq(/\+bot_thinktime 0 /.test(s0), '思考时间 0：bot_thinktime 0');
  const s1 = buildArgs({ mode: ffa, map: 'x', bots: 2, skill: 3, variant: 'def', chal: 1, think: 1000, extra: '' });
  eq(/\+bot_thinktime 1000 /.test(s1), '思考时间上限：bot_thinktime 1000');
  const s2 = buildArgs({ mode: ffa, map: 'x', bots: 2, skill: 3, variant: 'def' });
  eq(/\+bot_challenge 1 /.test(s2) && /\+bot_thinktime 100 /.test(s2), '缺省参数回落 1 / 100');
  // 空字符串走 isNaN 分支，别拼出 +bot_thinktime NaN
  const s3 = buildArgs({ mode: ffa, map: 'x', bots: 2, skill: 3, variant: 'def', think: 'NaN' });
  eq(!/NaN/.test(s3), '思考时间非法值不能漏进命令行');
}

console.log(`最长 Arguments（15 bot）: ${maxLnk} 字符 @ ${maxWhere}（.lnk 上限 1023）`);
eq(maxLnk <= 1023, `Arguments 超 1023：${maxLnk} @ ${maxWhere}`);

console.log(fail ? `\n${fail} 项失败` : '\nALL PASS（12 模式 × 3 变体 + bot 属性 + 边界）');
process.exit(fail ? 1 : 0);
