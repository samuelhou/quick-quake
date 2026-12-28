using System;
using System.Collections.Generic;

namespace QuickQuake
{
    public sealed class Mode : System.ComponentModel.INotifyPropertyChanged
    {
        public string Id { get; private set; }
        public string Ab { get; private set; }
        public string En { get; private set; }
        public string Zh { get; private set; }
        public string Title
        {
            get
            {
                if (!Lang.English) return Zh;
                if (Id == "ffa") return "Free for All";
                if (Id == "ad") return "Attack & Defend";
                return System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(En.ToLowerInvariant()).Replace("Ctf", "CTF");
            }
        }
        public event System.ComponentModel.PropertyChangedEventHandler PropertyChanged;
        internal void RefreshTitle()
        {
            var notify = PropertyChanged;
            if (notify != null) notify(this, new System.ComponentModel.PropertyChangedEventArgs("Title"));
        }
        public bool Team { get; private set; }
        public bool Duel { get { return Id == "duel"; } }
        public bool Race { get { return Id == "race"; } }

        private Mode(string id, string abbreviation, string title, string label, bool team)
        {
            Id = id;
            Ab = abbreviation;
            En = title;
            Zh = label;
            Team = team;
        }

        public static readonly Mode[] All = {
            new Mode("ffa",     "FFA",  "DEATHMATCH",       "死斗",     false),
            new Mode("duel",    "DUEL", "DUEL",             "决斗",     false),
            new Mode("tdm",     "TDM",  "TEAM DEATHMATCH",  "团队死斗", true),
            new Mode("ca",      "CA",   "CLAN ARENA",       "竞技场",   true),
            new Mode("ctf",     "CTF",  "CAPTURE THE FLAG", "夺旗",     true),
            new Mode("oneflag", "1F",   "ONE FLAG CTF",     "单旗夺旗", true),
            new Mode("ft",      "FT",   "FREEZE TAG",       "冰冻",     true),
            new Mode("dom",     "DOM",  "DOMINATION",       "支配",     true),
            new Mode("har",     "HAR",  "HARVESTER",        "收割",     true),
            new Mode("ad",      "A&D",  "ATTACK & DEFEND",  "攻防",     true),
            new Mode("rr",      "RR",   "RED ROVER",        "接力淘汰", true),
            new Mode("race",    "RACE", "RACE",             "竞速",     false)
        };

        public string Hint
        {
            get
            {
                if (Race) return Lang.Text("RaceHint");
                if (Duel) return Lang.Text("DuelHint");
                if (Id == "ft") return "g_freeze 1 / gametype 9";
                return Team ? Lang.Text("TeamHint") : Lang.Text("FreeHint");
            }
        }

        public override string ToString() { return Title + "  " + Ab; }
    }

    public sealed class MatchOptions
    {
        public static readonly string[] DefaultBots = {
            "anarki", "angel", "biker", "bitterman", "bones", "crash", "daemia", "demona",
            "doom", "gorre", "grunt", "hossman", "hunter", "james", "keel", "klesk",
            "lucy", "major", "mynx", "orbb", "patriot", "phobos", "ranger", "razor",
            "sarge", "slash", "sorlag", "stripe", "tankjr", "uriel", "visor", "wrack", "xaero"
        };
        public static readonly string[] Skills = {
            "", "I Can Win", "Bring It On", "Hurt Me Plenty", "Hardcore", "Nightmare"
        };
        private static readonly string[] Aim = { "", "0.2", "0.4", "0.6", "0.8", "1.0" };

        public Mode Mode = Mode.All[0];
        public string Map = "";
        public int Bots = 3;
        public int Skill = 3;
        public string Variant = "def";
        public bool Challenge = true;
        public int Think = 100;
        public string Extra = "";
        public string[] Order;

        public string DefaultName
        {
            get
            {
                var prefix = Variant == "insta" ? "INSTA " : Variant == "lg" ? "LG " : "";
                return "QL " + prefix + Mode.Ab + " " + (String.IsNullOrEmpty(Map) ? "map" : Map);
            }
        }

        public string FullCommand(string steamExe)
        {
            var path = String.IsNullOrWhiteSpace(steamExe) ? "steam.exe" : steamExe.Trim().Trim('"');
            return "\"" + path + "\" " + Arguments;
        }

        // '+' commands are evaluated in order. The factory applied by +map can reset
        // cvars, but a subset must ALSO be set earlier to control the initial spawn.
        private static readonly string[] Standard = {
            "dmflags 0", "timelimit 0", "fraglimit 30", "g_loadout 1", "g_instagib 0",
            "g_spawnItemWeapons 1", "g_infiniteAmmo 0", "g_vampiricDamage 0"
        };
        private static readonly string[] Lightning = {
            "g_startingWeapons 33", "g_spawnItemWeapons 0", "g_infiniteAmmo 1",
            "g_vampiricDamage 1", "g_loadout 0", "dmflags 0", "timelimit 0", "fraglimit 30"
        };
        private static readonly string[] Instagib = {
            "g_dropCmds 0", "g_spawnArmor 0", "dmflags 28", "g_instagib 1", "g_startingWeapons 65",
            "timelimit 15", "g_allowKill 0", "fraglimit 50", "g_overtime 0", "g_loadout 0",
            "g_spawnItemWeapons 1", "g_infiniteAmmo 0", "g_vampiricDamage 0"
        };
        private static readonly HashSet<string> BeforeMap = new HashSet<string> {
            "g_instagib", "g_spawnItemWeapons", "g_spawnArmor", "g_startingWeapons", "g_loadout"
        };
        private static readonly string[] Pickups = { "Armor", "Health", "Ammo", "Powerup", "Holdable", "Rune" };

        public string AimSkill { get { return Aim[Math.Max(1, Math.Min(5, Skill))]; } }

        public string Arguments
        {
            get
            {
                var count = Mode.Duel ? 1 : Math.Max(0, Math.Min(Bots, 15));
                var commands = new List<string> {
                    "-applaunch 282440",
                    "+set bot_enable 1", "+set bot_dynamicSkill 0", "+set bot_minplayers 0",
                    "+set com_introPlayed 1", "+set sv_maxclients " + Math.Max(4, count + 1),
                    "+set g_doWarmup 1", "+set sv_warmupReadyPercentage 1", "+set g_warmup 10"
                };

                var rules = Variant == "insta" ? Instagib : Variant == "lg" ? Lightning : Standard;
                foreach (var rule in rules)
                    if (BeforeMap.Contains(rule.Substring(0, rule.IndexOf(' '))))
                        commands.Add("+set " + rule);
                if (Variant == "lg")
                    foreach (var item in Pickups) commands.Add("+set g_spawnItem" + item + " 0");
                if (Mode.Id == "ft")
                {
                    commands.Add("+set g_freeze 1");
                    commands.Add("+set g_gametype 9");
                }
                commands.Add("+map " + Map + " " + Mode.Id);
                foreach (var rule in rules) commands.Add("+" + rule);

                // Bot properties are sampled at spawn. Keep manual overrides last.
                commands.Add("+bot_challenge " + (Challenge ? "1" : "0"));
                commands.Add("+bot_thinktime " + Math.Max(0, Math.Min(1000, Think)));
                if (Variant == "insta") commands.Add("+bot_instaGibAimSkill " + AimSkill);
                if (!String.IsNullOrWhiteSpace(Extra)) commands.Add(Extra.Trim());

                var names = Order == null || Order.Length == 0 ? DefaultBots : Order;
                var level = Math.Max(1, Math.Min(5, Skill));
                for (var i = 0; i < count; i++)
                {
                    var side = !Mode.Team ? "F" : i % 2 == 0 ? "R" : "B";
                    commands.Add("+addbot " + names[i % names.Length] + " " + level + " " + side);
                }

                // Odd bot counts leave blue short. Retry once for cold-start connections.
                var player = !Mode.Team ? "F" : count % 2 == 0 ? "R" : "B";
                commands.Add("+wait 120 +team " + player + " +wait 180 +team " + player);
                return String.Join(" ", commands);
            }
        }
    }
}
