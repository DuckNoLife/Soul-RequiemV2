using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using SoulRequiem.Core;
using SoulRequiem.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SoulRequiem.Tests
{
    /// <summary>
    /// SMOKE TEST: load every map scene in Play mode, let it run a few seconds, and require the map to build (MapEncounterDirector with
    /// its flags, a player in the scene) with NO error or exception in the Console - the Unity Test Framework fails a Play mode test on
    /// any Debug.LogError / unhandled exception by itself. Opening scenes are skipped (StoryScenes.DevSkipIntros) to keep it fast.
    /// The Editor save file and the PlayerPrefs keys a map may write (autosave on a new chapter, last scene, tutorial memory) are backed
    /// up before and restored after, so running the tests never changes the developer's own progress.
    /// Scenes must be in Build Settings (MapDataTests.Every_map_has_a_built_scene checks that).
    /// </summary>
    public class MapSmokeTests
    {
        private static readonly string[] Maps =
        {
            "Map1_GreystonePlains", "Map1b_HermitsHollow",
            "Map2_UndercityOfVael", "Map2b_KrovenDeep",
            "Map3_ValeOfGraves", "Map3b_KingsBarrow",
            "Map4_CatacombsOfNaming", "Map4d_DrillYard", "Map4m_TheMargin", "Map4n_TheUnwritten",
        };

        private const float BuildTimeout = 20f, RunSeconds = 3f;
        private static readonly string[] PrefKeys = { "last_scene", "onboard_seen" };

        private static string EditorSavePath => Path.Combine(Application.persistentDataPath, "soulrequiem_save.json");
        private byte[] savedFile;
        private readonly Dictionary<string, string> savedPrefs = new Dictionary<string, string>();

        [OneTimeSetUp]
        public void BackUpPlayerData()
        {
            savedFile = File.Exists(EditorSavePath) ? File.ReadAllBytes(EditorSavePath) : null;
            savedPrefs.Clear();
            foreach (var k in PrefKeys) if (PlayerPrefs.HasKey(k)) savedPrefs[k] = PlayerPrefs.GetString(k);
        }

        [OneTimeTearDown]
        public void RestorePlayerData()
        {
            if (savedFile != null) File.WriteAllBytes(EditorSavePath, savedFile);
            else if (File.Exists(EditorSavePath)) File.Delete(EditorSavePath);
            foreach (var k in PrefKeys)
                if (savedPrefs.TryGetValue(k, out var v)) PlayerPrefs.SetString(k, v); else PlayerPrefs.DeleteKey(k);
            PlayerPrefs.Save();
        }

        [TearDown]
        public void ResetGlobals()
        {
            StoryScenes.DevSkipIntros = false;
            Time.timeScale = 1f;
            GameInput.Blocked = false;
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Map_loads_and_runs_without_errors([ValueSource(nameof(Maps))] string scene)
        {
            Assert.IsTrue(Application.CanStreamedLevelBeLoaded(scene), scene + " is not in Build Settings");
            StoryScenes.DevSkipIntros = true;
            SceneManager.LoadScene(scene, LoadSceneMode.Single);
            yield return null;

            float giveUp = Time.realtimeSinceStartup + BuildTimeout;
            while ((MapEncounterDirector.Instance == null || MapEncounterDirector.Instance.Flags == null) && Time.realtimeSinceStartup < giveUp)
                yield return null;
            Assert.IsNotNull(MapEncounterDirector.Instance, scene + ": the map was not built (no MapEncounterDirector)");
            Assert.IsNotNull(MapEncounterDirector.Instance.Flags, scene + ": no world flags");

            float until = Time.realtimeSinceStartup + RunSeconds;          // real time: an opening tutorial may pause timeScale
            while (Time.realtimeSinceStartup < until) yield return null;

            Assert.AreEqual(scene, SceneManager.GetActiveScene().name, "the map changed scene on its own");
            Assert.IsNotNull(Object.FindFirstObjectByType<PlayerController>(), scene + ": no player");
        }
    }
}
