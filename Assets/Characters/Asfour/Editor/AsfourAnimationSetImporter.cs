using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace EinabMan.Characters.Asfour.Editor
{
    public static class AsfourAnimationSetImporter
    {
        private const string ROOT = "Assets/Characters/Asfour/";
        private const int CELL_SIZE = 128;

        private sealed class ActionSpec
        {
            public string Name { get; }
            public string ClipName { get; }
            public int FrameCount { get; }
            public int Fps { get; }
            public bool Loop { get; }

            public ActionSpec(string name, string clipName, int frameCount, int fps, bool loop)
            {
                Name = name;
                ClipName = clipName;
                FrameCount = frameCount;
                Fps = fps;
                Loop = loop;
            }
        }

        [MenuItem("Tools/Einab Man/Import Asfour Animation Set")]
        public static void Import()
        {
            var specs = new[]
            {
                new ActionSpec("Idle", "idle", 6, 10, true),
                new ActionSpec("Run", "run", 8, 12, true),
                new ActionSpec("Jump", "jump", 6, 10, false),
                new ActionSpec("Attack", "attack", 6, 14, false),
                new ActionSpec("Hurt", "hurt", 5, 10, false)
            };
            var report = new List<string>();
            string controllerPath = ROOT + "Animations/Asfour_Controller.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller == null)
                controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            var machine = controller.layers[0].stateMachine;

            foreach (var spec in specs)
            {
                var sprites = ImportSprites(spec, report);
                var clip = ImportClip(spec, sprites);
                var state = machine.states.Select(child => child.state)
                    .FirstOrDefault(candidate => candidate.name == spec.Name);
                if (state == null)
                    state = machine.AddState(spec.Name, new Vector3(240, 60 + report.Count * 35, 0));
                state.motion = clip;
                state.writeDefaultValues = false;
                if (spec.Name == "Idle")
                    machine.defaultState = state;

                // Sample the actual Unity clip to catch missing bindings, wrong order or broken sprite references.
                var probe = new GameObject("Asfour animation import check", typeof(SpriteRenderer));
                try
                {
                    var renderer = probe.GetComponent<SpriteRenderer>();
                    for (int i = 0; i < sprites.Length; i++)
                    {
                        clip.SampleAnimation(probe, (i + 0.5f) / spec.Fps);
                        if (renderer.sprite != sprites[i])
                            throw new InvalidOperationException(spec.Name + " sampled the wrong sprite at frame " + i);
                    }
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(probe);
                }
                report.Add(spec.Name + ": " + sprites.Length + " frames, " + spec.Fps
                    + " FPS, loop=" + spec.Loop + "; Unity clip sampling passed.");
            }

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            string reportPath = Path.GetFullPath("tmp/asfour-set-v2/unity-import.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
            File.WriteAllLines(reportPath, report);
            Debug.Log("Asfour animation set: imported and sampled all 31 poses. " + reportPath);
        }

        private static Sprite[] ImportSprites(ActionSpec spec, List<string> report)
        {
            string texturePath = ROOT + "Sprites/Asfour_" + spec.Name + ".png";
            AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;
            if (importer == null)
                throw new InvalidOperationException("Missing texture importer: " + texturePath);
            string originalGuid = AssetDatabase.AssetPathToGUID(texturePath);
            var originalIds = LoadSprites(texturePath).ToDictionary(sprite => sprite.name, LocalId);

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 64;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteExtrude = 1;
            importer.SetTextureSettings(settings);

            var factories = new SpriteDataProviderFactories();
            factories.Init();
            var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            if (provider == null)
                throw new InvalidOperationException("Missing sprite data provider: " + texturePath);
            provider.InitSpriteEditorDataProvider();
            var existing = provider.GetSpriteRects().OrderBy(rect => rect.rect.x).ToArray();
            var rects = new SpriteRect[spec.FrameCount];
            for (int i = 0; i < rects.Length; i++)
            {
                var rect = i < existing.Length ? existing[i] : new SpriteRect
                {
                    name = "Asfour_" + spec.Name + "_" + i,
                    spriteID = GUID.Generate()
                };
                rect.rect = new Rect(i * CELL_SIZE, 0, CELL_SIZE, CELL_SIZE);
                rect.alignment = SpriteAlignment.Custom;
                rect.pivot = new Vector2(0.5f, 0);
                rect.border = Vector4.zero;
                rects[i] = rect;
            }
            provider.SetSpriteRects(rects);
            var nameProvider = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            nameProvider?.SetNameFileIdPairs(rects.Select(rect => new SpriteNameFileIdPair(rect.name, rect.spriteID)));
            provider.Apply();
            importer.SaveAndReimport();

            var sprites = LoadSprites(texturePath);
            if (sprites.Length != spec.FrameCount || AssetDatabase.AssetPathToGUID(texturePath) != originalGuid)
                throw new InvalidOperationException("Sprite count or texture GUID changed unexpectedly: " + texturePath);
            foreach (var sprite in sprites)
            {
                if (originalIds.TryGetValue(sprite.name, out long previousId) && LocalId(sprite) != previousId)
                    throw new InvalidOperationException("Existing sprite ID changed: " + sprite.name);
                if (sprite.rect.width != CELL_SIZE || sprite.rect.height != CELL_SIZE || sprite.pixelsPerUnit != 64)
                    throw new InvalidOperationException("Unexpected sprite dimensions: " + sprite.name);
            }
            report.Add(spec.Name + ": texture GUID and existing sprite IDs preserved; 128x128 cells, PPU 64, bottom-center pivots.");
            return sprites;
        }

        private static Sprite[] LoadSprites(string texturePath)
        {
            return AssetDatabase.LoadAllAssetsAtPath(texturePath).OfType<Sprite>().OrderBy(sprite => sprite.rect.x).ToArray();
        }

        private static long LocalId(Sprite sprite)
        {
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(sprite, out string unusedGuid, out long id))
                throw new InvalidOperationException("Cannot identify sprite " + sprite.name);
            return id;
        }

        private static AnimationClip ImportClip(ActionSpec spec, Sprite[] sprites)
        {
            string clipPath = ROOT + "Animations/" + spec.ClipName + ".anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null)
            {
                clip = new AnimationClip { name = spec.ClipName };
                AssetDatabase.CreateAsset(clip, clipPath);
            }
            clip.ClearCurves();
            clip.frameRate = spec.Fps;
            var keys = new ObjectReferenceKeyframe[sprites.Length + 1];
            for (int i = 0; i < keys.Length; i++)
                keys[i] = new ObjectReferenceKeyframe { time = (float)i / spec.Fps, value = sprites[Mathf.Min(i, sprites.Length - 1)] };
            var binding = EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite");
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = spec.Loop;
            settings.startTime = 0;
            settings.stopTime = (float)sprites.Length / spec.Fps;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            return clip;
        }
    }
}
