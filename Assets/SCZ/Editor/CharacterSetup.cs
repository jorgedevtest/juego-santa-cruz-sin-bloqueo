using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace SCZ.Editor
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class CharacterSetup
    {
        const string ModelsFolder = "Assets/SCZ/Models";
        const string OutFolder = "Assets/SCZ/Resources/Characters";
        const string MatFolder = OutFolder + "/Materials";
        const string TexFolder = OutFolder + "/Textures";

        static readonly string[] HumanoidModels =
        {
            "PonchoRojo", "Cob", "Antidisturbio", "TommyVercetti", "CobLanzar",
            "Caserita", "HombreOccidente",
            "LoboBipedo", "Naruto"
        };

        static readonly string[] GenericModels =
        {
            "CivilHombre", "CivilOccidente",
            "Percy", "Hinata", "Sakura"
        };

        static readonly string[] PrefabModels =
        {
            "PonchoRojo", "Cob", "Antidisturbio", "TommyVercetti",
            "Caserita", "CivilHombre", "CivilOccidente", "HombreOccidente",
            "LoboBipedo", "Naruto", "Percy", "Hinata", "Sakura"
        };

        static string ShortClipName(string name)
        {
            int idx = name.LastIndexOf('|');
            return idx >= 0 ? name.Substring(idx + 1) : name;
        }

        static readonly HashSet<string> LoopClips = new(StringComparer.OrdinalIgnoreCase)
        {
            "Idle", "Walk", "Walking", "Sprint", "Running", "JogLeft", "JogForwardRight", "Jump"
        };

        static void ConfigureImporter(string name, ModelImporterAnimationType animType)
        {
            string fbxPath = $"{ModelsFolder}/{name}.fbx";
            var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null)
            {
                Debug.LogError($"[CharacterSetup] No se encontró {fbxPath}");
                return;
            }

            importer.animationType = animType;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.SaveAndReimport();

            var defaultClips = importer.defaultClipAnimations;
            if (defaultClips != null && defaultClips.Length > 0)
            {
                var list = new List<ModelImporterClipAnimation>(defaultClips.Length);
                foreach (var c in defaultClips)
                {
                    string shortName = ShortClipName(c.name);
                    bool isLoop = LoopClips.Contains(shortName);
                    c.loopTime = isLoop;
                    c.loopPose = isLoop;
                    c.lockRootRotation = true;
                    c.keepOriginalOrientation = true;
                    c.lockRootHeightY = true;
                    c.keepOriginalPositionY = true;
                    c.lockRootPositionXZ = true;
                    c.keepOriginalPositionXZ = true;
                    list.Add(c);
                }
                importer.clipAnimations = list.ToArray();
                importer.SaveAndReimport();
            }

            var avatar = AssetDatabase.LoadAllAssetsAtPath(fbxPath).OfType<Avatar>().FirstOrDefault();
            var clips = AssetDatabase.LoadAllAssetsAtPath(fbxPath).OfType<AnimationClip>()
                .Where(x => !x.name.StartsWith("__preview__")).Select(x => x.name).ToArray();
            Debug.Log($"[CharacterSetup] {name} ({animType}): Avatar={(avatar != null && avatar.isValid ? "OK" : "INVALID")} | Clips=[{string.Join(", ", clips)}]");
        }

        static Dictionary<string, AnimationClip> CollectClips(params string[] modelNames)
        {
            var clipMap = new Dictionary<string, AnimationClip>(StringComparer.OrdinalIgnoreCase);
            foreach (var name in modelNames)
            {
                string fbxPath = $"{ModelsFolder}/{name}.fbx";
                foreach (var c in AssetDatabase.LoadAllAssetsAtPath(fbxPath).OfType<AnimationClip>())
                {
                    if (c.name.StartsWith("__preview__")) continue;
                    string shortName = ShortClipName(c.name);
                    if (!clipMap.ContainsKey(shortName))
                        clipMap[shortName] = c;
                }
            }
            return clipMap;
        }

        static RuntimeAnimatorController BuildController(string ctrlPath, Dictionary<string, AnimationClip> clipMap)
        {
            if (File.Exists(ctrlPath)) AssetDatabase.DeleteAsset(ctrlPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Cheer", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Stun", AnimatorControllerParameterType.Bool);
            controller.AddParameter("AttackKind", AnimatorControllerParameterType.Int);
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Climb", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Vault", AnimatorControllerParameterType.Trigger);

            var rootSm = controller.layers[0].stateMachine;

            AnimationClip GetClip(params string[] candidates)
            {
                foreach (var key in candidates)
                    if (clipMap.TryGetValue(key, out var clip)) return clip;
                return clipMap.Values.FirstOrDefault();
            }

            var idleClip = GetClip("Idle");
            var walkClip = GetClip("Walk", "Walking");
            var sprintClip = GetClip("Sprint", "Running");
            var overhandClip = GetClip("OverhandThrow", "lanzar_piedra");
            var throwStoneClip = GetClip("lanzar_piedra", "OverhandThrow");
            var meleeClip = GetClip("MeleeUppercut", "SwordLightARecovery", "SwordHeavyCRecovery", "Attack", "Kick");
            var kickClip = GetClip("Kick", "MeleeKnee", "MeleeUppercut", "Attack");
            var hitClip = GetClip("HitKnockbackRootMotion", "JumpStart", "Jump");
            var cheerClip = GetClip("Jump", "Idle");
            var climbClip = GetClip("ClimbUp1mRootMotion", "ClimbUp2mRootMotion", "Jump");
            var vaultClip = GetClip("SafetyVaultRootMotion", "Jump");

            var sIdle = rootSm.AddState("Idle", new Vector3(260, 40, 0));
            sIdle.motion = idleClip;
            rootSm.defaultState = sIdle;

            var sWalk = rootSm.AddState("Walk", new Vector3(260, 120, 0));
            sWalk.motion = walkClip;

            var sSprint = rootSm.AddState("Sprint", new Vector3(260, 200, 0));
            sSprint.motion = sprintClip;

            var sCheer = rootSm.AddState("Cheer", new Vector3(520, 40, 0));
            sCheer.motion = cheerClip;

            var sOverhand = rootSm.AddState("OverhandThrow", new Vector3(40, 290, 0));
            sOverhand.motion = overhandClip;
            sOverhand.speed = 1.45f;

            var sThrowStone = rootSm.AddState("ThrowStone", new Vector3(240, 290, 0));
            sThrowStone.motion = throwStoneClip;
            sThrowStone.speed = 1.85f;

            var sMelee = rootSm.AddState("Melee", new Vector3(440, 290, 0));
            sMelee.motion = meleeClip;
            sMelee.speed = 1.45f;

            var sKick = rootSm.AddState("Kick", new Vector3(640, 290, 0));
            sKick.motion = kickClip;
            sKick.speed = 1.35f;

            var sHit = rootSm.AddState("Hit", new Vector3(520, 130, 0));
            sHit.motion = hitClip;
            sHit.speed = 1.5f;

            var sClimb = rootSm.AddState("ClimbUp", new Vector3(40, 380, 0));
            sClimb.motion = climbClip;
            sClimb.speed = 1.15f;

            var sVault = rootSm.AddState("SafetyVault", new Vector3(260, 380, 0));
            sVault.motion = vaultClip;
            sVault.speed = 1.25f;

            void Trans(AnimatorState from, AnimatorState to, float dur, AnimatorConditionMode mode, string param, float val)
            {
                var t = from.AddTransition(to);
                t.hasExitTime = false;
                t.duration = dur;
                t.AddCondition(mode, val, param);
            }
            Trans(sIdle, sWalk, 0.12f, AnimatorConditionMode.Greater, "Speed", 0.08f);
            Trans(sWalk, sIdle, 0.14f, AnimatorConditionMode.Less, "Speed", 0.06f);
            Trans(sWalk, sSprint, 0.12f, AnimatorConditionMode.Greater, "Speed", 0.72f);
            Trans(sSprint, sWalk, 0.14f, AnimatorConditionMode.Less, "Speed", 0.65f);
            Trans(sSprint, sIdle, 0.15f, AnimatorConditionMode.Less, "Speed", 0.06f);

            Trans(sIdle, sCheer, 0.15f, AnimatorConditionMode.If, "Cheer", 0);
            Trans(sWalk, sCheer, 0.15f, AnimatorConditionMode.If, "Cheer", 0);
            Trans(sSprint, sCheer, 0.15f, AnimatorConditionMode.If, "Cheer", 0);
            Trans(sCheer, sIdle, 0.18f, AnimatorConditionMode.IfNot, "Cheer", 0);

            void AttackTrans(AnimatorState target, int kind)
            {
                var t = rootSm.AddAnyStateTransition(target);
                t.hasExitTime = false;
                t.duration = 0.08f;
                t.canTransitionToSelf = true;
                t.AddCondition(AnimatorConditionMode.If, 0, "Attack");
                t.AddCondition(AnimatorConditionMode.Equals, kind, "AttackKind");

                var back = target.AddTransition(sIdle);
                back.hasExitTime = true;
                back.exitTime = 0.9f;
                back.duration = 0.12f;
            }
            AttackTrans(sOverhand, 0);
            AttackTrans(sThrowStone, 1);
            AttackTrans(sMelee, 2);
            AttackTrans(sKick, 3);

            void TriggerAction(AnimatorState target, string trigger)
            {
                var t = rootSm.AddAnyStateTransition(target);
                t.hasExitTime = false;
                t.duration = 0.07f;
                t.canTransitionToSelf = false;
                t.AddCondition(AnimatorConditionMode.If, 0, trigger);

                var back = target.AddTransition(sIdle);
                back.hasExitTime = true;
                back.exitTime = 0.92f;
                back.duration = 0.12f;
            }
            TriggerAction(sHit, "Hit");
            TriggerAction(sClimb, "Climb");
            TriggerAction(sVault, "Vault");

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ctrlPath);
        }

        [MenuItem("SCZ/Configurar personajes 3D")]
        public static void ConfigureAll()
        {
            Directory.CreateDirectory(OutFolder);
            Directory.CreateDirectory(MatFolder);
            Directory.CreateDirectory(TexFolder);

            foreach (var name in HumanoidModels)
                ConfigureImporter(name, ModelImporterAnimationType.Human);
            foreach (var name in GenericModels)
                ConfigureImporter(name, ModelImporterAnimationType.Generic);

            // Controllers: 1 shared Humanoid controller + 1 Generic controller per Generic rig
            var humanClips = CollectClips(HumanoidModels);
            var humanController = BuildController($"{OutFolder}/FighterAnimator.controller", humanClips);

            var controllers = new Dictionary<string, RuntimeAnimatorController>();
            foreach (var name in GenericModels)
            {
                var clips = CollectClips(name);
                controllers[name] = BuildController($"{OutFolder}/{name}Animator.controller", clips);
            }

            Shader urpLit = Shader.Find("Universal Render Pipeline/Simple Lit")
                ?? Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Standard");

            var baseColors = new Dictionary<string, Color>
            {
                { "PonchoRojo", new Color(0.84f, 0.16f, 0.22f) },
                { "Cob", new Color(0.88f, 0.34f, 0.20f) },
                { "Antidisturbio", new Color(0.26f, 0.36f, 0.68f) },
                { "TommyVercetti", new Color(0.14f, 0.72f, 0.62f) },
                { "Caserita", Color.white },
                { "CivilHombre", Color.white },
                { "CivilOccidente", Color.white },
                { "HombreOccidente", Color.white },
                { "LoboBipedo", Color.white },
                { "Naruto", Color.white },
                { "Percy", Color.white },
                { "Hinata", Color.white },
                { "Sakura", Color.white }
            };

            var genericLift = new Dictionary<string, float>
            {
                { "CivilHombre", 0.95f },
                { "CivilOccidente", 0.95f },
                { "Hinata", 1.00f },
                { "Sakura", 1.00f },
                { "Percy", 1.00f }
            };

            var genericScale = new Dictionary<string, float>
            {
                { "Percy", 0.01f },
                { "Sakura", 1.08f }
            };

            foreach (var name in PrefabModels)
            {
                string fbxPath = $"{ModelsFolder}/{name}.fbx";
                var fbxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                if (fbxPrefab == null)
                {
                    Debug.LogError($"[CharacterSetup] No se pudo cargar prefab de {fbxPath}");
                    continue;
                }

                string matPath = $"{MatFolder}/{name}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null)
                {
                    mat = new Material(urpLit) { name = name };
                    AssetDatabase.CreateAsset(mat, matPath);
                }
                else
                {
                    mat.shader = urpLit;
                }

                string texPath = $"{TexFolder}/{name}.png";
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
                mat.color = baseColors[name];
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColors[name]);
                if (tex != null)
                {
                    if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                    if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
                }
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", tex != null ? 0.12f : 0.16f);
                if (mat.HasProperty("_SpecColor")) mat.SetColor("_SpecColor", new Color(0.16f, 0.16f, 0.16f, 1f));
                mat.enableInstancing = true;
                EditorUtility.SetDirty(mat);

                var ctrl = controllers.TryGetValue(name, out var genCtrl) ? genCtrl : humanController;

                var instance = (GameObject)PrefabUtility.InstantiatePrefab(fbxPrefab);
                PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
                instance.name = name;

                // Generic models whose Idle is centered around Y=0 get lifted inside a clean root
                bool needsGroundLift = genericLift.TryGetValue(name, out float liftY);
                GameObject rootObj = instance;
                if (needsGroundLift)
                {
                    rootObj = new GameObject(name);
                    instance.name = "Model";
                    instance.transform.SetParent(rootObj.transform, false);
                    instance.transform.localPosition = new Vector3(0f, liftY, 0f);
                    if (genericScale.TryGetValue(name, out float sc))
                        instance.transform.localScale = Vector3.one * sc;
                }

                var anim = instance.GetComponent<Animator>();
                if (anim == null) anim = instance.AddComponent<Animator>();
                anim.runtimeAnimatorController = ctrl;
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

                foreach (var smr in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    smr.sharedMaterial = mat;
                    smr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                    smr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                }

                string prefabPath = $"{OutFolder}/{name}.prefab";
                PrefabUtility.SaveAsPrefabAsset(rootObj, prefabPath);
                UnityEngine.Object.DestroyImmediate(rootObj);
                Debug.Log($"[CharacterSetup] Prefab guardado: {prefabPath} (tex={(tex != null ? "SI" : "NO")})");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[CharacterSetup] Configuración completada.");
        }
    }
}
