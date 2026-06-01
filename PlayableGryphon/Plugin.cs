using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System.Linq;
using UnityEngine.AI;


namespace PlayableGryphon;

/* dotnet new bepinex5plugin -n MyFirstPlugin -T net35 -U 2017.4.36
* https://github.com/krafs/Publicizer : dotnet add package Krafs.Publicizer
* Add to csproj:
	<ItemGroup>
		<Publicize Include="Assembly-CSharp" />
	</ItemGroup>
* Copy build to SkyRogue\BepInEx\plugins\MyFirstPlugin
*/
[BepInPlugin(PLUGIN_GUID, PLUGIN_NAME, PLUGIN_VERSION)]
public class Plugin : BaseUnityPlugin
{
    public const string PLUGIN_GUID = "PlayableGryphon";
    public const string PLUGIN_NAME = "Playable Gryphon";
    public const string PLUGIN_VERSION = "1.0.0";

    internal static new ManualLogSource Logger;

    private void Awake()
    {
        // Plugin startup logic.
        Logger = base.Logger;
        Logger.LogInfo($"Plugin {PLUGIN_GUID} is loaded!");

        // Run the Harmony patching to do the modification of the methods.
        var harmony = new Harmony(PLUGIN_GUID);
        harmony.PatchAll();
    }

    [HarmonyPatch(typeof(GameSettings), nameof(GameSettings.GetAvailableAeros))]
    public static class GameSettings_GetAvailableAeros_Patch
    {
        private static void Prefix(GameSettings __instance)
        {
            string gryphonName = "Aeroplane_gryphon";
            if (!__instance.PlayerPermanentData.unlockedAeroNames.Contains(gryphonName))
            {
                __instance.PlayerPermanentData.unlockedAeroNames.Add(gryphonName);
                __instance.PlayerPermanentData.Save();
            }

            if (!GameSettings.Instance.startingAeros.Any(go => go.name == gryphonName))
            {
                // Remove the critical hit zone
                var gryphon = GameResources.Load($"Aeroplane/{gryphonName}") as GameObject;
                if (gryphon != null)
                {
                    var critical = gryphon.transform.Find("Critical");
                    if (critical != null)
                    {
                        DestroyImmediate(critical.gameObject);
                        //Logger.LogDebug("[PlayableGryphon]: Removed critical hit zone for player Gryphon.");
                    }
                    else
                        Logger.LogWarning("[PlayableGryphon]: Critical hit zone not found for player Gryphon.");

                }
                // Add the aircraft.
                GameSettings.Instance.startingAeros.Add(gryphon);
            }
        }
    }

    /// <summary>
    /// Offset the weapon locations so we don't hit ourselves.
    /// </summary>
    [HarmonyPatch(typeof(WeaponSpawner), nameof(WeaponSpawner.SpawnWeapons))]
    public class WeaponSpawner_SpawnWeapons_Patch
    {
        static void Prefix(WeaponSpawner __instance)
        {
            if (!__instance.name.StartsWith("Aeroplane_gryphon"))
                return;
            //else
                //Logger.LogMessage($"[PlayableGryphon] Updating weapon positions for {__instance.name}");

            foreach (var group in __instance.weaponGroups)
            {
                if (group.root == null)
                    continue;

                switch (group.root.name)
                {
                    case "primary":
                        group.root.localPosition = new Vector3(0f, -2.24f, 24.7f);
                        break;
                    case "secondary":
                    case "weapongroup_3":
                    case "weapongroup_4":
                        group.root.localPosition = new Vector3(0f, -3.9f, 21.77f);
                        break;
                    case "special": // tail
                        group.root.localPosition = new Vector3(0f, 1.66f, -33.61f);
                        break;
                }
            }
        }
    }
}
