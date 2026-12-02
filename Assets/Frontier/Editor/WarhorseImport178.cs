using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Frontier.Editor
{
    public static class WarhorseImport178
    {
        const string Root = "Assets/LocalArt/Horses178";
        const string Model = Root + "/Source/Warhorse_Lite/Warhorse_Lite.fbx";

        [MenuItem("Frontier/Prepare Installed Warhorse")]
        public static void Prepare()
        {
            if (!File.Exists(Model)) return;
            AssetDatabase.Refresh();
            var importer = (ModelImporter)AssetImporter.GetAtPath(Model);
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.motionNodeName = "root";
            importer.importCameras = false;
            importer.importLights = false;
            importer.importAnimation = true;
            importer.optimizeGameObjects = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            var takes = importer.defaultClipAnimations;
            foreach (var take in takes)
            {
                take.loopTime = take.name.Contains("loop");
                take.lockRootRotation = true;
                take.lockRootHeightY = true;
                take.lockRootPositionXZ = true;
                take.keepOriginalOrientation = true;
                take.keepOriginalPositionY = true;
                take.keepOriginalPositionXZ = true;
            }
            importer.clipAnimations = takes;
            importer.SaveAndReimport();
            var clips = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<AnimationClip>()
                .Where(clip => !clip.name.StartsWith("__preview__", StringComparison.Ordinal)).ToArray();
            AnimationClip Clip(string name) => clips.Single(clip => clip.name.EndsWith(name, StringComparison.Ordinal));

            Texture2D Texture(string name, bool normal)
            {
                string path = Root + "/Textures/" + name + ".png";
                var textureImporter = (TextureImporter)AssetImporter.GetAtPath(path);
                textureImporter.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                textureImporter.sRGBTexture = !normal;
                textureImporter.maxTextureSize = 1024;
                textureImporter.textureCompression = TextureImporterCompression.CompressedHQ;
                textureImporter.SaveAndReimport();
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            string materialPath = Root + "/Warhorse178.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.SetTexture("_BaseMap", Texture("Warhorse_BaseColor", false));
            material.SetTexture("_BumpMap", Texture("Warhorse_Normal", true));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", .25f);
            material.SetFloat("_Metallic", 0);
            material.SetFloat("_Cull", 0);
            material.EnableKeyword("_NORMALMAP");
            EditorUtility.SetDirty(material);

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            try
            {
                PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                var animator = instance.GetComponent<Animator>();
                if (animator == null) animator = instance.AddComponent<Animator>();
                animator.applyRootMotion = false;
                foreach (var skin in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    skin.sharedMaterial = material;
                    skin.updateWhenOffscreen = true;
                }
                string prefabPath = Root + "/Warhorse178.prefab";
                var prefab = PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
                string directory = Root + "/Resources/UnitVisuals";
                Directory.CreateDirectory(directory);
                AssetDatabase.Refresh();
                string assetPath = directory + "/Warhorse178.asset";
                var asset = AssetDatabase.LoadAssetAtPath<SkinnedUnitAsset>(assetPath);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<SkinnedUnitAsset>();
                    AssetDatabase.CreateAsset(asset, assetPath);
                }
                asset.prefab = prefab;
                asset.scale = .84f;
                asset.localEuler = Vector3.zero;
                asset.blendSeconds = .12f;
                asset.motions = new[]
                {
                    new SkinnedUnitAsset.Motion { state = UnitPoseState.Idle, clip = Clip("idle_loop") },
                    new SkinnedUnitAsset.Motion { state = UnitPoseState.Move, clip = Clip("canter_loop") },
                    new SkinnedUnitAsset.Motion { state = UnitPoseState.Gather, clip = Clip("walk_loop") }
                };
                if (!asset.IsUsable(out string reason)) throw new InvalidOperationException(reason);
                EditorUtility.SetDirty(asset);
                AssetDatabase.SaveAssets();
                var socket = instance.GetComponentsInChildren<Transform>().Single(bone => bone.name == "saddle_socket");
                var mouth = instance.GetComponentsInChildren<Transform>().Single(bone => bone.name == "mouth_socket");
                Debug.Log("FRONTIER_HORSE178_IMPORTED clips=" + string.Join(",", clips.Select(clip => clip.name)) +
                    " saddle=" + socket.position + " mouth=" + mouth.position + " scale=" + asset.scale);
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }
    }
}
