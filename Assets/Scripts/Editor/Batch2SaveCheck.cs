using System;
using System.Globalization;
using System.IO;
using System.Text;
using IdleEras.Core;
using UnityEditor;
using UnityEngine;

namespace IdleEras.Editor
{
    /// <summary>
    /// Writes a save, reloads the scripting domain (the in-editor equivalent of closing and reopening),
    /// and checks that the marker is still there. The JSON file itself is what survives a real process restart.
    /// </summary>
    [InitializeOnLoad]
    public static class Batch2SaveCheck
    {
        const string ExpectedName = "batch2-expected.txt";
        const string VerifyName = "batch2-verify.txt";
        const string MathName = "batch2-math.txt";
        const string ResultName = "batch2-save-result.txt";

        static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;
        static string ExpectedPath => Path.Combine(ProjectRoot, "Logs", ExpectedName);
        static string VerifyPath => Path.Combine(ProjectRoot, "Logs", VerifyName);
        static string MathPath => Path.Combine(ProjectRoot, "Logs", MathName);
        static string ResultPath => Path.Combine(ProjectRoot, "Logs", ResultName);

        static Batch2SaveCheck()
        {
            EditorApplication.update += VerifyIfRequested;
        }

        [MenuItem("Idle Eras/Batch 2 Save Round Trip")]
        public static void Run()
        {
            Directory.CreateDirectory(Path.Combine(ProjectRoot, "Logs"));
            File.WriteAllText(MathPath, RunMathChecks());

            PlayerData data = PlayerData.CreateNew();
            data.testMarker = "batch2-" + DateTime.UtcNow.Ticks.ToString(CultureInfo.InvariantCulture);
            data.SetSkillXp(SkillIds.Woodcutting, 125);
            data.SetItemQuantity(data.inventory, "test_log", 3);
            SaveSystem.Save(data);

            File.WriteAllText(ExpectedPath, data.testMarker);
            File.WriteAllText(VerifyPath, SaveSystem.SavePath);
            EditorUtility.RequestScriptReload();
        }

        static void VerifyIfRequested()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
                return;

            if (!File.Exists(VerifyPath))
                return;

            EditorApplication.update -= VerifyIfRequested;

            string savePath = File.ReadAllText(VerifyPath).Trim();
            File.Delete(VerifyPath);

            string expected = File.Exists(ExpectedPath) ? File.ReadAllText(ExpectedPath).Trim() : "";
            PlayerData loaded = SaveSystem.Load();
            bool markerOk = loaded != null && loaded.testMarker == expected;
            bool xpOk = loaded != null && loaded.GetSkill(SkillIds.Woodcutting) != null
                && Math.Abs(loaded.GetSkill(SkillIds.Woodcutting).xp - 125d) < 0.001d;
            bool itemOk = loaded != null && loaded.GetItemQuantity(loaded.inventory, "test_log") == 3;
            bool gearOk = loaded != null && loaded.GetGearset(SkillIds.Woodcutting) != null
                && loaded.GetGearset(SkillIds.Prayer) != null
                && loaded.gearsets.Count == SkillIds.All.Length;
            string math = File.Exists(MathPath) ? File.ReadAllText(MathPath) : "math=missing";
            bool mathOk = math.Contains("mathPass=True");
            bool pass = markerOk && xpOk && itemOk && gearOk && mathOk;

            var builder = new StringBuilder();
            builder.AppendLine(pass ? "PASS" : "FAIL");
            builder.AppendLine("markerOk=" + markerOk);
            builder.AppendLine("xpOk=" + xpOk);
            builder.AppendLine("itemOk=" + itemOk);
            builder.AppendLine("gearOk=" + gearOk);
            builder.AppendLine("mathOk=" + mathOk);
            builder.AppendLine("expected=" + expected);
            builder.AppendLine("loaded=" + (loaded == null ? "null" : loaded.testMarker));
            builder.AppendLine("savePath=" + savePath);
            builder.AppendLine(math.TrimEnd());
            File.WriteAllText(ResultPath, builder.ToString());
            Debug.Log("Idle Eras batch 2 save round trip: " + (pass ? "PASS" : "FAIL"));
        }

        static string RunMathChecks()
        {
            var builder = new StringBuilder();
            DateTime now = new DateTime(2026, 12, 7, 18, 0, 0, DateTimeKind.Utc);

            AppendWindow(builder, "1h", now.AddHours(-1), now, 3600d);
            AppendWindow(builder, "24h", now.AddHours(-24), now, OfflineProgress.FullRateSeconds);
            AppendWindow(builder, "25h", now.AddHours(-25), now, OfflineProgress.FullRateSeconds + 3600d * OfflineProgress.DefaultReducedRate);
            AppendWindow(builder, "48h", now.AddHours(-48), now, OfflineProgress.FullRateSeconds + OfflineProgress.FullRateSeconds * OfflineProgress.DefaultReducedRate);

            OfflineWindow backwards = OfflineProgress.Calculate(now, now.AddHours(-2), OfflineProgress.DefaultReducedRate);
            builder.AppendLine("backwards=" + (backwards.effectiveSeconds == 0d));

            bool level1 = SkillCurve.XpToReachLevel(1) == 0d && SkillCurve.SkillLevelFromXp(0) == 1;
            double level2 = Math.Floor((8d / 4d) + 8d + 20d);
            bool level2Ok = SkillCurve.XpToReachLevel(2) == level2 && SkillCurve.SkillLevelFromXp(level2) == 2;
            bool below2 = SkillCurve.SkillLevelFromXp(level2 - 1d) == 1;
            builder.AppendLine("curve=" + (level1 && level2Ok && below2));

            PlayerData data = PlayerData.CreateNew();
            data.offlineTimestampUtc = now.AddHours(-25).ToString("o");
            OfflineWindow applied = OfflineProgress.ApplyTo(data, now, OfflineProgress.DefaultReducedRate);
            double expectedPending = OfflineProgress.FullRateSeconds + 3600d * OfflineProgress.DefaultReducedRate;
            bool appliedOk = Math.Abs(applied.effectiveSeconds - expectedPending) < 0.001d
                && Math.Abs(data.pendingOfflineSeconds - expectedPending) < 0.001d;
            OfflineWindow second = OfflineProgress.ApplyTo(data, now, OfflineProgress.DefaultReducedRate);
            bool noDouble = Math.Abs(second.effectiveSeconds) < 0.001d
                && Math.Abs(data.pendingOfflineSeconds - expectedPending) < 0.001d;
            builder.AppendLine("apply=" + (appliedOk && noDouble));
            builder.AppendLine("mathPass=" + (builder.ToString().Contains("=False") == false));
            return builder.ToString();
        }

        static void AppendWindow(StringBuilder builder, string label, DateTime last, DateTime now, double expected)
        {
            OfflineWindow window = OfflineProgress.Calculate(last, now, OfflineProgress.DefaultReducedRate);
            bool ok = Math.Abs(window.effectiveSeconds - expected) < 0.001d;
            builder.AppendLine(label + "=" + ok);
        }
    }
}
