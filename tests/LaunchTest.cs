using System;
using System.IO;
using System.Linq;
using System.Text;

namespace QuickQuake
{
    public static class LaunchTest
    {
        private static void Assert(bool condition, string message)
        {
            if (!condition) throw new Exception("Launch test failed: " + message);
        }

        private static void AssertOrder(string command, params string[] parts)
        {
            var next = 0;
            foreach (var part in parts)
            {
                next = command.IndexOf(part, next, StringComparison.Ordinal);
                Assert(next >= 0, "missing or misplaced " + part);
                next += part.Length;
            }
        }

        public static void Run(string scratchDir)
        {
            CheckLegacyCommands();
            Assert(LaunchService.FileName(" test:*? ") == "test___.lnk", "invalid file characters");
            Assert(LaunchService.FileName("CON.lnk") == "_CON.lnk", "device name");
            Assert(LaunchService.FileName(" ") == "QL Quick Launch.lnk", "blank name");
            Assert(LaunchService.FileName("我的预设.lnk") == "我的预设.lnk", "Unicode link name");
            Assert(Mode.All.Length == 12 && MatchOptions.DefaultBots.Distinct().Count() == 33, "catalog");

            var options = new MatchOptions { Map = "campgrounds" };
            Assert(options.DefaultName == "QL FFA campgrounds", "default name");
            AssertOrder(options.FullCommand(@"C:\Steam Client\steam.exe"),
                "\"C:\\Steam Client\\steam.exe\" -applaunch 282440", "+set sv_maxclients 4", "+set g_loadout 1",
                "+map campgrounds ffa", "+g_loadout 1", "+bot_challenge 1 +bot_thinktime 100",
                "+addbot anarki 3 F +addbot angel 3 F +addbot biker 3 F", "+wait 120 +team F +wait 180 +team F");

            options.Mode = Mode.All.Single(m => m.Duel);
            options.Bots = 15;
            options.Skill = 5;
            options.Variant = "insta";
            options.Order = new[] { "xaero", "crash" };
            Assert(options.DefaultName == "QL INSTA DUEL campgrounds", "insta name");
            AssertOrder(options.Arguments, "+set g_spawnArmor 0", "+set g_instagib 1", "+map campgrounds duel",
                "+g_instagib 1", "+bot_instaGibAimSkill 1.0", "+addbot xaero 5 F +wait");

            options.Mode = Mode.All.Single(m => m.Id == "ft");
            options.Variant = "lg";
            options.Challenge = false;
            options.Think = 0;
            options.Extra = " +fraglimit 15 ";
            AssertOrder(options.Arguments, "+set sv_maxclients 16", "+set g_spawnItemWeapons 0",
                "+set g_spawnItemArmor 0", "+set g_spawnItemRune 0", "+set g_freeze 1 +set g_gametype 9",
                "+map campgrounds ft", "+g_vampiricDamage 1", "+bot_challenge 0 +bot_thinktime 0",
                "+fraglimit 15 +addbot xaero 5 R +addbot crash 5 B", "+team B +wait 180 +team B");
            options.Bots = 2;
            Assert(options.Arguments.EndsWith("+team R"), "even team balance");
            options.Mode = Mode.All.Single(m => m.Race);
            options.Bots = 0;
            Assert(!options.Arguments.Contains("+addbot"), "solo race");

            var steam = LaunchService.GuessSteam();
            if (!File.Exists(steam))
            {
                Console.WriteLine("Shortcut integration skipped (Steam not installed).");
                return;
            }

            // The .lnk is only saved and read back. No process is started.
            var dir = Directory.CreateDirectory(Path.Combine(scratchDir, "launch-" + Guid.NewGuid().ToString("N")));
            var destination = Path.Combine(dir.FullName, "启动测试.lnk");
            try
            {
                LaunchService.CreateShortcut(destination, steam, "", options);
                var first = File.ReadAllBytes(destination);
                Assert(first.Length > 0, "empty shortcut");
                options.Map = "bad +quit";
                try
                {
                    LaunchService.CreateShortcut(destination, steam, "", options);
                    Assert(false, "bad map accepted");
                }
                catch (InvalidOperationException) { }
                Assert(first.SequenceEqual(File.ReadAllBytes(destination)), "bad edit overwrote link");

                options.Map = "longestyard";
                options.Bots = 15;
                options.Skill = 1;
                options.Extra = "+set name \"中文 & player\" +echo " + new String('a', 600);
                Assert(options.Arguments.Length > 1023, "expected long link");
                LaunchService.CreateShortcut(destination, steam, "", options);
                Assert(!first.SequenceEqual(File.ReadAllBytes(destination)), "valid edit did not replace link");
                Assert(Directory.GetFiles(dir.FullName).Length == 1, "leftover temporary file");
            }
            finally
            {
                File.Delete(destination);
                dir.Delete();
            }
        }

        // Reference = UTF-8 SHA-256 of HTA 1.4.18's outputs in this order.
        // Per record: lnkArgs(), TAB, defaultName(), LF. No external script runs in tests.
        private static void CheckLegacyCommands()
        {
            var expected = "ec0358dfeaad719c652098b8d483e3e87825981e1bea19d9f1169a463ad02661";
            var maps = new[] { "campgrounds", "longestyard", "thunderstruck", "verticalvengeance", "qzpractice2" };
            var think = new[] { 0, 100, 1000, 17 };
            var output = new StringBuilder();
            foreach (Mode mode in Mode.All)
            foreach (var variant in new[] { "def", "lg", "insta" })
            for (int bots = 0; bots <= 15; bots++)
            for (int skill = 1; skill <= 5; skill++)
            foreach (bool challenge in new[] { false, true })
            {
                var options = new MatchOptions {
                    Mode = mode, Variant = variant, Bots = bots, Skill = skill,
                    Challenge = challenge, Think = think[bots % 4], Map = maps[skill - 1],
                    Order = challenge ? new[] { "xaero", "crash", "anarki" } : null,
                    Extra = (bots % 2 == 1) ? "+set name \"中文 & name\" +timelimit 10" : ""
                };
                output.Append(options.Arguments).Append('\t').Append(options.DefaultName).Append('\n');
            }
            using (var hash = System.Security.Cryptography.SHA256.Create())
            {
                var result = hash.ComputeHash(Encoding.UTF8.GetBytes(output.ToString()));
                Assert(BitConverter.ToString(result).Replace("-", "").ToLowerInvariant() == expected, "HTA parity");
            }
            Console.WriteLine("5,760 HTA command and name pairs matched.");
        }
    }
}
