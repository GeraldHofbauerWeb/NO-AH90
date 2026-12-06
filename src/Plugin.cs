using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using NOAH90.Game;
using UnityEngine.SceneManagement;

namespace NOAH90
{
    // Adds the AH-90 Imp: a separate attack helicopter built from the UH-90
    // Ibis at game start, with Seb's countermeasure, laser and weapon changes.
    // The Ibis itself stays as it is. Every player in a multiplayer session
    // needs the same version of this mod, a dedicated server too. There is
    // deliberately no process filter, so the plugin also loads in
    // NuclearOptionServer (Windows and Linux); with a filter on
    // "NuclearOption.exe" the EA-12 once did not load there. Nothing here
    // needs UI.
    [BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
    public class Plugin : BaseUnityPlugin
    {
        internal static BepInEx.Logging.ManualLogSource Log;
        internal static ConfigEntry<bool> DebugDump;

        private static readonly HashSet<string> reported = new HashSet<string>();

        private void Awake()
        {
            Log = Logger;
            DebugDump = Config.Bind("Debug", "DebugDump", false,
                "At game start, write the sensors, countermeasures, capacitor, laser designator, part masses and weapon options " +
                "of the UH-90, the Chicane and the finished AH-90 to the BepInEx log.");

            var harmony = new Harmony(MyPluginInfo.PLUGIN_GUID);
            VersionTagPatch.Apply(harmony);
            Registry.Apply(harmony);
            SceneManager.sceneLoaded += (scene, mode) => Registry.AddToAllHangars();
            // Everything this mod hooks into, so a log shows at a glance that
            // no game code beyond these is touched.
            Log.LogInfo("Hooks: " + string.Join(", ",
                harmony.GetPatchedMethods().Select(m => m.DeclaringType?.Name + "." + m.Name).OrderBy(n => n)));
        }

        // Logs each distinct failure once. Every hook catches its own exceptions
        // so that a problem in this mod never breaks the game's code path.
        internal static void Fail(string where, Exception e)
        {
            string key = where + ": " + e.GetType().Name + ": " + e.Message;
            if (reported.Add(key)) Log.LogError(key + "\n" + e.StackTrace);
        }
    }
}
