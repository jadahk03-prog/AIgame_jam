using LightEscape.Core;
using LightEscape.Detection;
using LightEscape.Player;
using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LightEscape.Editor
{
    internal static partial class LevelBuilder
    {
        const string ScenePath = "Assets/_Game/Scenes/Main.unity";
        static readonly Vector3 LightPosition = new(0,9,30);
        static readonly Vector3 CameraOffset = new(0,9,-32);
        static readonly Quaternion CameraAngle = Quaternion.Euler(10.5f,0,0);

        [InitializeOnLoadMethod]
        static void WatchLegacyRoom()
        {
            EditorApplication.delayCall += UpgradeLegacyRoom;
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredEditMode)
                    EditorApplication.delayCall += UpgradeLegacyRoom;
                if (state == PlayModeStateChange.ExitingEditMode) UpgradeLegacyRoom();
            };
        }

        // 외부에서 씬 파일을 갱신해도 에디터에는 이전 테스트룸이 남을 수 있다.
        static void UpgradeLegacyRoom()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling) return;
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (!scene.isLoaded || scene.path != ScenePath) return;
            var roots = scene.GetRootGameObjects();
            GameObject Root(string name) => System.Array.Find(roots, obj => obj.name == name);
            var spot = Root("Searchlight")?.GetComponent<Light>();
            var follow = Root("Side Camera")?.GetComponent<CinemachineFollow>();
            var camera = Root("Main Camera")?.GetComponent<Camera>();
            var moon = Root("Moon")?.GetComponent<Light>();
            var player = Root("Player");
            if (!spot || !follow || !camera || !moon || !player || Root("Backlight") ||
                !Root("CrateB") || !Root("CheckpointB") ||
                spot.transform.position != new Vector3(0,12,14) ||
                follow.FollowOffset != new Vector3(0,2,-12)) return;

            const string action = "Upgrade Test Room Backlight";
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.RecordObjects(new Object[] {spot, spot.transform, moon.transform, follow,
                follow.transform, camera, camera.transform, moon}, action);
            ConfigureLights(moon, spot);
            spot.transform.position = LightPosition;
            PrefabUtility.RecordPrefabInstancePropertyModifications(spot.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(spot);
            Undo.RegisterCreatedObjectUndo(RenderSettings.sun.gameObject, action);
            foreach (var name in new[] {"A", "B"})
            {
                if (Root("Shelter" + name) || !Root("Checkpoint" + name)) continue;
                var shelter = CreateShelter("Shelter" + name, Root("Checkpoint" + name).transform.position.x);
                Undo.RegisterCreatedObjectUndo(shelter, action);
            }
            RenderSettings.fogColor = camera.backgroundColor = MaterialFactory.Tint("50616B");
            RenderSettings.fogDensity = .012f;
            SetView(camera, follow, player.transform);
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[Light Escape] Updated legacy Main scene: light (0,9,30), camera offset (0,9,-32).");
        }

        [MenuItem("Tools/Light Escape/Build Test Room")]
        static void Build() => BuildScene(false);

        [MenuItem("Tools/Light Escape/Build Full Level")]
        static void BuildFullLevel() => BuildScene(true);

        static void BuildScene(bool full)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) &&
                !EditorUtility.DisplayDialog("Light Escape", "Main.unity를 다시 생성합니다.", "생성", "취소")) return;
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");
            if (!actions) throw new System.InvalidOperationException("Input actions missing");
            MaterialFactory.Build();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var night = MaterialFactory.Tint("50616B");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = night;
            RenderSettings.fogDensity = .012f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = MaterialFactory.Tint("5E6B78");

            CreateVolume();
            if (full)
            {
                BuildPrison(actions, night);
                BuildForest();
                BuildSea();
                BuildCity();
                ForestGroundFit.Place();
                RooftopPlacer.Place();
                // 팀원의 타이틀·시작 영상 화면(장면을 새로 만들어도 다시 놓는다)
                var start = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/시작화면/시작화면.prefab");
                if (start) PrefabUtility.InstantiatePrefab(start, scene);
            }
            else BuildTestRoom(actions, night);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new System.IO.IOException(ScenePath);
        }

        static void BuildTestRoom(InputActionAsset actions, Color night)
        {
            CreateBackdrops();
            Box("SnowFloor", new(-8,-.5f,0), new(56,1,30), VisualId.SnowFloor);
            // 앞면 z=.37은 CharacterController 반경(.32) 바깥이다.
            var cover = new Vector3(1.6f,1,1.66f);
            Box("CrateA", new(-2.6f,.5f,1.2f), cover, VisualId.Crate);
            Box("CrateB", new(0,.5f,1.2f), cover, VisualId.Crate);
            Box("CrateC", new(2.6f,.5f,1.2f), cover, VisualId.Crate);
            foreach (int sign in new[] {-1,1})
            {
                var edge = new GameObject("Boundary").AddComponent<BoxCollider>();
                edge.transform.position = new Vector3(sign < 0 ? -36.5f : 20.5f, 2, 0);
                edge.size = new Vector3(1, 6, 8);
            }

            var start = new Vector3(-31,.03f,0);
            CreateShelter("ShelterA", -9);
            CreateShelter("ShelterB", 8);
            CreateCheckpoint("CheckpointA", start);
            CreateCheckpoint("CheckpointB", new(8,.03f,0));
            var player = CreatePlayer(actions, start);
            BuildStealthTest();
            var moon = new GameObject("Moon").AddComponent<Light>();
            var spot = new GameObject("Searchlight").AddComponent<Light>();
            ConfigureLights(moon, spot);
            spot.gameObject.AddComponent<SearchLight>();
            SavePrefab(spot.gameObject, LightPosition);
            CreateCamera(player, night);
        }

        static void ConfigureLights(Light moon, Light spot)
        {
            moon.type = LightType.Directional;
            moon.color = MaterialFactory.Tint("9FB4C8");
            moon.intensity = .08f;
            moon.transform.rotation = Quaternion.Euler(15, 192, 0);
            var backlight = new GameObject("Backlight").AddComponent<Light>();
            backlight.type = LightType.Directional;
            backlight.transform.rotation = Quaternion.Euler(16,180,0);
            backlight.color = MaterialFactory.Tint("9FB4C8");
            backlight.intensity = .55f;
            backlight.shadows = LightShadows.Soft;
            RenderSettings.sun = backlight;
            spot.type = LightType.Spot;
            spot.transform.rotation = Quaternion.Euler(17,180,0);
            spot.color = MaterialFactory.Tint("FFE7A6");
            spot.intensity = 2200;
            spot.range = 60;
            spot.spotAngle = 40;
            spot.innerSpotAngle = 32;
            spot.shadowBias = .03f;
            spot.shadowNormalBias = .1f;
            spot.shadows = LightShadows.Soft;
        }

        internal static Transform Shape(Transform parent, PrimitiveType type, string material, Vector3 position, Vector3 scale)
        {
            var part = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.name = material;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = MaterialFactory.Get(material);
            return part.transform;
        }

        static Transform SavePrefab(GameObject root, Vector3 position)
        {
            var instance = PrefabUtility.SaveAsPrefabAssetAndConnect(root,
                "Assets/_Game/Prefabs/" + root.name + ".prefab", InteractionMode.AutomatedAction);
            if (!instance) throw new System.IO.IOException(root.name);
            root.transform.position = position;
            return root.transform;
        }

        static void Box(string name, Vector3 position, Vector3 size, VisualId id)
        {
            var root = new GameObject(name);
            root.AddComponent<BoxCollider>().size = size;
            AttachVisual(root, id);
            SavePrefab(root, position);
        }

        static GameObject CreateShelter(string name, float x)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "/CrateB.prefab");
            var shelter = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            shelter.name = name;
            shelter.transform.position = new Vector3(x,1.1f,1.2f);
            shelter.transform.localScale = new Vector3(1,2.2f,1);
            PrefabUtility.RecordPrefabInstancePropertyModifications(shelter);
            PrefabUtility.RecordPrefabInstancePropertyModifications(shelter.transform);
            return shelter;
        }

        static void CreateCheckpoint(string name, Vector3 position)
        {
            var root = new GameObject(name);
            var trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(1,4,2);
            trigger.center = Vector3.up * 2;
            var body = root.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            root.AddComponent<Checkpoint>();
            SavePrefab(root, position);
        }

        static Transform CreatePlayer(InputActionAsset actions, Vector3 start)
        {
            var root = new GameObject("Player");
            root.transform.forward = Vector3.right;
            var motor = root.AddComponent<CharacterController>();
            motor.radius = .32f;
            motor.height = 1.8f;
            motor.center = Vector3.up * .9f;
            motor.skinWidth = .03f;
            motor.stepOffset = .2f;
            var input = root.AddComponent<PlayerInput>();
            input.notificationBehavior = PlayerNotifications.InvokeCSharpEvents;
            input.defaultActionMap = "Player";
            input.actions = actions;
            root.AddComponent<PlayerController>();
            AttachVisual(root, VisualId.Player);
            root.AddComponent<PlayerVisual>();
            root.AddComponent<PlayerSamplePoints>();
            root.AddComponent<ExposureMeter>();
            root.AddComponent<CheckpointManager>();
            root.AddComponent<NoiseEmitter>();
            root.AddComponent<FootprintTrail>().Configure(MaterialFactory.Get("Wall"));
            root.AddComponent<LightEscape.Gimmicks.BreathMeter>();
            return SavePrefab(root, start);
        }

        const string PrefabFolder = "Assets/_Game/Prefabs";
        const string CatalogPath = "Assets/_Game/Data/VisualCatalog.asset";
        static VisualCatalog Catalog
        {
            get
            {
                var catalog = AssetDatabase.LoadAssetAtPath<VisualCatalog>(CatalogPath);
                if (catalog) return catalog;
                AssetDatabase.ImportAsset(CatalogPath, ImportAssetOptions.ForceUpdate |
                    ImportAssetOptions.ForceSynchronousImport);
                return AssetDatabase.LoadAssetAtPath<VisualCatalog>(CatalogPath);
            }
        }

        [InitializeOnLoadMethod]
        static void CheckAfterReload()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode ||
                    SessionState.GetBool("LightEscape.CheckedVisualsV1", false)) return;
                SessionState.SetBool("LightEscape.CheckedVisualsV1", true);
                CheckVisuals();
            };
        }

        [MenuItem("Tools/Light Escape/Check Visuals")]
        static void CheckVisuals()
        {
            var catalog = Catalog;
            if (!catalog || catalog.Find(VisualId.Player) == null)
            {
                Debug.LogError($"[Light Escape] Cannot read Player entry in {CatalogPath}");
                return;
            }
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!asset) { Debug.LogError($"[Light Escape] Cannot load {path}"); return; }
                foreach (var child in asset.GetComponentsInChildren<Transform>(true))
                    if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) > 0)
                    {
                        Debug.LogError($"[Light Escape] Missing script in {path} / {child.name}", child);
                        return;
                    }
            }
            var model = catalog.Find(VisualId.Player).visualPrefab;
            Debug.Log($"[Light Escape] Catalog OK. Player = {(model ? model.name : "default")}", catalog);
        }

        [MenuItem("Tools/Light Escape/Open Visual Catalog")]
        static void OpenVisualCatalog()
        {
            var catalog = Catalog;
            if (!catalog)
            {
                Debug.LogError($"VisualCatalog could not be loaded from {CatalogPath}");
                return;
            }
            EditorUtility.FocusProjectWindow();
            Selection.activeObject = catalog;
            EditorGUIUtility.PingObject(catalog);
        }

        static void AttachVisual(GameObject root, VisualId id)
        {
            var slot = root.AddComponent<VisualSlot>();
            slot.Configure(id);
            slot.Refresh(Catalog, DefaultVisual);
        }

        static void DefaultVisual(VisualSlot slot, Transform visual)
        {
            if (BuildRooftopVisual(slot,visual)) return;
            if (BuildCityVisual(slot,visual)) return;
            if (BuildSeaVisual(slot,visual)) return;
            if (BuildForestVisual(slot,visual)) return;
            if (BuildPrisonVisual(slot,visual)) return;
            if (BuildStealthVisual(slot.Id,visual)) return;
            if (slot.Id == VisualId.Player)
            {
                PrisonerBuilder.Build(visual);
                return;
            }
            if (slot.Id == VisualId.Backdrop)
            {
                foreach (int depth in new[] { 5, 15, 40 })
                {
                    var band = new GameObject("Depth_" + depth).transform;
                    band.SetParent(visual, false);
                    band.localPosition = Vector3.forward * depth;
                    for (int i = -2; i <= 2; i++)
                    {
                        float h = 2 + depth * .18f + (i + 2) % 3;
                        Shape(band, PrimitiveType.Cube, depth == 40 ? "Night" : "Wall",
                            new(i * 6 + depth % 4, h / 2, 0), new(4, h, 2))
                            .GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                    }
                }
                return;
            }
            var box = slot.GetComponent<BoxCollider>();
            string material = slot.Id switch
            {
                VisualId.Crate => "Trunk",
                VisualId.SnowFloor => "Snow",
                _ => "Wall"
            };
            var size = box ? box.size : Vector3.one;
            // 넓어진 구도 바깥까지 눈을 연장하되 플레이 영역은 그대로 유지한다.
            if (slot.Id == VisualId.SnowFloor)
            {
                if (slot.name == "Cell Floor") material = "SnowShade";
                size = new Vector3(slot.name == "SnowFloor" ? 100 : size.x, size.y, 64);
            }
            Shape(visual, PrimitiveType.Cube, material, box ? box.center : Vector3.zero, size);
        }

        static void CreateBackdrops()
        {
            int index = 0;
            foreach (string stage in new[] { "Prison", "Forest", "Sea", "City" })
            {
                var root = new GameObject("Backdrop_" + stage);
                AttachVisual(root, VisualId.Backdrop);
                SavePrefab(root, Vector3.right * (40 * index++));
            }
        }

        [MenuItem("Tools/Light Escape/Refresh Visuals")]
        static void RefreshVisuals()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            MaterialFactory.Build();
            var catalog = Catalog;
            if (!catalog) throw new System.IO.FileNotFoundException("VisualCatalog.asset");
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssetIfDirty(catalog);
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!asset || !asset.GetComponent<VisualSlot>()) continue;
                using var scope = new PrefabUtility.EditPrefabContentsScope(path);
                scope.prefabContentsRoot.GetComponent<VisualSlot>().Refresh(catalog, DefaultVisual);
            }

            // 연결된 인스턴스는 원본 프리팹 갱신을 자동으로 상속한다.
            foreach (var slot in Object.FindObjectsByType<VisualSlot>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!slot || PrefabUtility.IsPartOfPrefabInstance(slot)) continue;
                Undo.RegisterFullObjectHierarchyUndo(slot.gameObject, "Refresh Visuals");
                slot.Refresh(catalog, DefaultVisual);
                EditorSceneManager.MarkSceneDirty(slot.gameObject.scene);
            }
        }

        static T Effect<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet<T>(out var component)) return component;
            component = profile.Add<T>();
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }

        static void CreateVolume()
        {
            const string path = "Assets/_Game/Data/WinterNight.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (!profile)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            Effect<Tonemapping>(profile).mode.Override(TonemappingMode.ACES);
            var bloom = Effect<Bloom>(profile);
            bloom.threshold.Override(.9f);
            bloom.intensity.Override(.6f);
            Effect<Vignette>(profile).intensity.Override(.35f);
            Effect<FilmGrain>(profile).intensity.Override(.15f);
            foreach (var effect in profile.components) EditorUtility.SetDirty(effect);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            var volume = new GameObject("Winter Night").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        static void SetView(Camera camera, CinemachineFollow follow, Transform player)
        {
            follow.FollowOffset = CameraOffset;
            camera.transform.rotation = follow.transform.rotation = CameraAngle;
            camera.transform.position = follow.transform.position = player.position + CameraOffset;
        }

        static LightEscape.Gimmicks.WindGust CreateCamera(Transform player, Color night)
        {
            var camera = new GameObject("Main Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = night;
            camera.orthographic = false;
            camera.fieldOfView = 30;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            camera.gameObject.AddComponent<AudioListener>();
            camera.gameObject.AddComponent<CinemachineBrain>();
            var rig = new GameObject("Side Camera").AddComponent<CinemachineCamera>();
            rig.Follow = player;
            rig.Lens.FieldOfView = camera.fieldOfView;
            var follow = rig.gameObject.AddComponent<CinemachineFollow>();
            follow.TrackerSettings.BindingMode = BindingMode.WorldSpace;
            follow.TrackerSettings.PositionDamping = Vector3.zero;
            SetView(camera, follow, player);

            var snow = new GameObject("Snowfall").AddComponent<ParticleSystem>();
            var wind = snow.gameObject.AddComponent<LightEscape.Gimmicks.WindGust>();
            snow.transform.SetParent(camera.transform, false);
            snow.transform.localPosition = new Vector3(0,4.5f,10);
            snow.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = snow.main;
            main.loop = main.prewarm = true;
            main.startSpeed = 0;
            main.startLifetime = 11;
            main.startSize = new ParticleSystem.MinMaxCurve(.018f,.045f);
            var emission = snow.emission;
            emission.rateOverTime = 28;
            var shape = snow.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(18,.2f,4);
            var velocity = snow.velocityOverLifetime;
            velocity.enabled = true;
            velocity.y = -.85f;
            velocity.x = -.14f;
            var renderer = snow.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = MaterialFactory.Get("Flake");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return wind;
        }
    }
}
