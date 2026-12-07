using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem.UI;

/// <summary>Builds the shared player, combat, progression, wave, and HUD setup used by generated maps.</summary>
internal static class GameplayRigBuilder
{
    internal static GameObject BuildGameplayRig(Vector3 spawnPos, Quaternion spawnRot, Transform[] enemySpawns, float cameraFarClip = 650f, Color? cameraBackground = null)
    {
        GameObject player = new GameObject("Player", typeof(CharacterController), typeof(KeyboardMouseInput), typeof(PlayerMovement));
        player.transform.SetPositionAndRotation(spawnPos, spawnRot);
        CharacterController controller = player.GetComponent<CharacterController>();
        controller.height = 1.8f; controller.radius = .4f; controller.center = new Vector3(0f, .9f, 0f);

        GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cameraObject.tag = "MainCamera"; cameraObject.transform.SetParent(player.transform, false);
        cameraObject.transform.localPosition = new Vector3(0f, 1.6f, 0f);
        Camera camera = cameraObject.GetComponent<Camera>(); camera.farClipPlane = cameraFarClip;
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = cameraBackground ?? new Color(.29f, .31f, .38f);
        CameraController cameraController = cameraObject.AddComponent<CameraController>(); cameraController.PlayerBody = player.transform;
        player.GetComponent<PlayerMovement>().MovementCamera = cameraObject.transform;
        cameraObject.AddComponent<PixelRenderController>(); cameraObject.AddComponent<SpeedFovEffect>();
        Transform energyHandMuzzle = CreateTestArena.CreateHandsRigForGameplay(cameraObject.transform);
        Transform leftHookAnchor = cameraObject.transform.Find("HandsRig/LeftHandSlot/LeftHand/LeftWristHookAnchor");

        GrappleSystem grapple = player.AddComponent<GrappleSystem>(); grapple.PlayerCamera = camera;
        grapple.Muzzle = leftHookAnchor;
        player.AddComponent<GasTank>();
        AirDash airDash = player.AddComponent<AirDash>();
        SerializedObject dashSerialized = new SerializedObject(airDash);
        dashSerialized.FindProperty("dashKey").intValue = (int)UnityEngine.InputSystem.Key.Space;
        dashSerialized.FindProperty("backDashKey").intValue = (int)UnityEngine.InputSystem.Key.S;
        dashSerialized.FindProperty("enableBackBurst").boolValue = true;
        dashSerialized.FindProperty("backDoubleTapWindow").floatValue = .3f;
        dashSerialized.FindProperty("backUseAimPitch").boolValue = false;
        dashSerialized.FindProperty("backDashSpeed").floatValue = 32f;
        dashSerialized.FindProperty("backDashImpulse").floatValue = 12f;
        dashSerialized.FindProperty("maxBackDashSpeed").floatValue = 45f;
        dashSerialized.FindProperty("backDashKeepSideways").floatValue = .3f;
        dashSerialized.FindProperty("backDashDuration").floatValue = .2f;
        dashSerialized.FindProperty("backDashGravityScale").floatValue = .3f;
        dashSerialized.FindProperty("backDashGasCost").floatValue = 20f;
        dashSerialized.ApplyModifiedPropertiesWithoutUndo();
        player.AddComponent<GasThruster>();
        GrappleRopeVisual rope = player.AddComponent<GrappleRopeVisual>();
        SerializedObject ropeSerialized = new SerializedObject(rope);
        ropeSerialized.FindProperty("grapple").objectReferenceValue = grapple;
        ropeSerialized.FindProperty("muzzle").objectReferenceValue = leftHookAnchor;
        ropeSerialized.ApplyModifiedPropertiesWithoutUndo();
        EnergyBeamAbility beam = player.AddComponent<EnergyBeamAbility>(); beam.Data = CreateTestArena.GetOrCreateEnergyBeamDataForGameplay();
        AbilitySystem abilities = player.AddComponent<AbilitySystem>(); abilities.PlayerCamera = camera;
        EnergyBeamVisual beamVisual = player.AddComponent<EnergyBeamVisual>();
        beamVisual.AbilitySystemRef = abilities; beamVisual.MuzzleTransform = energyHandMuzzle;
        beamVisual.BeamMaterial = CreateTestArena.GetOrCreateEnergyBeamMaterialForGameplay();
        Health health = player.AddComponent<Health>(); health.MaxHealth = 100f;
        ExperienceSystem experience = player.AddComponent<ExperienceSystem>();
        LevelSystem level = player.AddComponent<LevelSystem>();
        UpgradeSystem upgrades = player.AddComponent<UpgradeSystem>();
        upgrades.SetUpgradePool(CreateTestArena.CreateOrUpdateTestUpgradesForGameplay());

        ExpOrb orb = CreateTestArena.CreateOrUpdateExpOrbPrefabForGameplay();
        GameObject enemyPrefab = CreateTestArena.CreateOrUpdateEnemyPrefabForGameplay(orb);
        CreateTestArena.CreateCombatTestCasesForGameplay(enemyPrefab);
        WaveConfig waveConfig = CreateTestArena.CreateOrUpdateTestWaveConfigForGameplay(enemyPrefab.GetComponent<EnemyController>());
        GameObject waveObject = new GameObject("WaveManager");
        WaveManager waves = waveObject.AddComponent<WaveManager>();
        waves.Configure(waveConfig, player.transform, health);
        waves.SetSpawnDistanceBand(35f, 70f);
        waves.SetSpawnPoints(enemySpawns);

        DebugCombatTools debug = player.AddComponent<DebugCombatTools>(); debug.PlayerCamera = camera; debug.EnemyPrefab = enemyPrefab;
        GameObject spawnMarker = new GameObject("PlayerSpawnPoint"); spawnMarker.transform.SetPositionAndRotation(spawnPos, spawnRot);
        debug.SpawnPoint = spawnMarker.transform;

        new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(InputSystemUIInputModule));
        GameObject hudObject = new GameObject("HUD");
        HudController hud = hudObject.AddComponent<HudController>();
        hud.Configure(health, experience, level, waves, grapple, upgrades, camera);
        hud.AbilitySystemRef = abilities;
        return player;
    }
}
