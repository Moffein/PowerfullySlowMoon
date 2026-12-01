using BepInEx;
using BepInEx.Configuration;
using EntityStates;
using EntityStates.BrotherMonster;
using HG;
using RoR2;
using RoR2.CharacterSpeech;
using RoR2.Networking;
using RoR2.Projectile;
using System;
using System.Collections.Generic;
using System.Security;
using System.Security.Permissions;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Networking;

[module: UnverifiableCode]
[assembly: SecurityPermission(SecurityAction.RequestMinimum, SkipVerification = true)]

namespace PowerfullySlow
{
    [BepInPlugin("xyz.yekoc.PowerfullySlow", "Powerfully Slow Moon", "1.5.0")]
    [BepInIncompatibility("com.xoxfaby.UnlockAll")]
    [BepInDependency("com.KingEnderBrine.InLobbyConfig", BepInDependency.DependencyFlags.SoftDependency)]
    public class PowerfullySlowPlugin : BaseUnityPlugin
    {
        public static ConfigEntry<int> repeatChance { get; set; }
        public static ConfigEntry<bool> frogger;
        internal bool hookSet = false;
        internal static bool froggy = false;
        internal static GameObject frogPrefab = UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<GameObject>("RoR2/Base/moon/FrogInteractable.prefab").WaitForCompletion();

        private void Awake()
        {
            repeatChance = Config.Bind("Configuration", "Repeat Chance", 100, "Percent Chance of runs past first completion repeating old moon. Type:Int,Default:0,Max:100");
            frogger = Config.Bind("Configuration", "Frog, My Dudes", true, "Whether a glass frog is spawned in the boss area after fights on repeat runs of old moon. Does nothing on new moon or on the first, non-repeat, old moon run. Type:Bool,Default:True");

            repeatChance.Value = System.Math.Min(System.Math.Max(repeatChance.Value, 0), 100);
            if (BepInEx.Bootstrap.Chainloader.PluginInfos.ContainsKey("com.KingEnderBrine.InLobbyConfig"))
            {
                HandleLobbyConfigCompat();
            }

            Run.onRunStartGlobal += Run_onRunStartGlobal;

            On.RoR2.Achievements.BaseEndingAchievement.OnInstall += BaseEndingAchievement_OnInstall;
            On.RoR2.Achievements.BaseEndingAchievement.OnUninstall += BaseEndingAchievement_OnUninstall;
        }

        public bool IsMoon1()
        {
            SceneDef sd = SceneCatalog.GetSceneDefForCurrentScene();
            return sd && sd.baseSceneName == "moon";
        }

        private void Run_onRunStartGlobal(Run run)
        {
            SceneCatalog.GetSceneDefFromSceneName("moon").sceneType = SceneType.Stage;
            if (!hookSet && NetworkServer.active && Util.CheckRoll(repeatChance.Value))
            {
                On.EntityStates.LunarTeleporter.Active.OnEnter += EmpowerMoon;
                froggy = frogger.Value;
                void Cleanup(Run run2)
                {
                    On.EntityStates.LunarTeleporter.Active.OnEnter -= EmpowerMoon;
                    Run.onRunDestroyGlobal -= Cleanup;
                    //froggy = false;
                }
                Run.onRunDestroyGlobal += Cleanup;
            }
        }

        private void BaseEndingAchievement_OnInstall(On.RoR2.Achievements.BaseEndingAchievement.orig_OnInstall orig, RoR2.Achievements.BaseEndingAchievement self)
        {
            orig(self);
            if (self.GetType() == typeof(RoR2.Achievements.CompleteMainEndingAchievement))
            {
                On.EntityStates.LunarTeleporter.Active.OnEnter += EmpowerMoon;
                hookSet = true;
            }
        }

        private void BaseEndingAchievement_OnUninstall(On.RoR2.Achievements.BaseEndingAchievement.orig_OnUninstall orig, RoR2.Achievements.BaseEndingAchievement self)
        {
            orig(self);
            if (self.GetType() == typeof(RoR2.Achievements.CompleteMainEndingAchievement))
            {
                On.EntityStates.LunarTeleporter.Active.OnEnter -= EmpowerMoon;
                hookSet = false;
            }
        }

        internal void EmpowerMoon(On.EntityStates.LunarTeleporter.Active.orig_OnEnter orig, EntityStates.LunarTeleporter.Active self)
        {
            orig(self);
            if (NetworkServer.active)
                self.teleporterInteraction.sceneExitController.destinationScene = SceneCatalog.GetSceneDefFromSceneName("moon");
        }
        internal void HandleLobbyConfigCompat()
        {
            var configEntry = new InLobbyConfig.ModConfigEntry();
            configEntry.DisplayName = "Powerfully Slow";
            configEntry.SectionFields.Add("Old Moon", new List<InLobbyConfig.Fields.IConfigField> { InLobbyConfig.Fields.ConfigFieldUtilities.CreateFromBepInExConfigEntry(repeatChance), InLobbyConfig.Fields.ConfigFieldUtilities.CreateFromBepInExConfigEntry(frogger) });
            InLobbyConfig.ModConfigCatalog.Add(configEntry);
        }
    }
}