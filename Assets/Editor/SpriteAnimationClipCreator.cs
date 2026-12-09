#if UNITY_EDITOR
// Put this file in Assets/Editor. It creates only .anim assets, never scene objects.
// Select the sliced child sprites under ONE PNG in the Project window.
// Frames are ordered left-to-right, with additional rows read top-to-bottom.
// Later, put the Animator and SpriteRenderer on the same NPC GameObject.
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SignalQuest.EditorTools
{
    public static class SpriteAnimationClipCreator
    {
        [MenuItem("Tools/Signal Quest/Create Idle Clip")]
        private static void CreateIdle()
        {
            CreateClip("NPC_Idle", 2, 4f);
        }

        [MenuItem("Tools/Signal Quest/Create Walk Clip")]
        private static void CreateWalk()
        {
            CreateClip("NPC_Walk", 4, 8f);
        }

        private static void CreateClip(string clipName, int expectedFrames, float fps)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Stop Play mode", "Create these assets outside Play mode.", "OK");
                return;
            }

            Sprite[] frames = Selection.objects.OfType<Sprite>()
                .OrderByDescending(sprite => sprite.rect.y)
                .ThenBy(sprite => sprite.rect.x)
                .ToArray();

            if (frames.Length != expectedFrames)
            {
                EditorUtility.DisplayDialog("Select animation frames",
                    "Expand the PNG in the Project window and select exactly " + expectedFrames +
                    " individual sprite frames. Select the child sprites, not the PNG itself.", "OK");
                return;
            }

            if (frames.Select(sprite => sprite.texture).Distinct().Count() != 1)
            {
                EditorUtility.DisplayDialog("Select one animation", "Select frames from just one PNG.", "OK");
                return;
            }

            const string outputFolder = "Assets/Animations";
            if (!AssetDatabase.IsValidFolder(outputFolder))
                AssetDatabase.CreateFolder("Assets", "Animations");

            var clip = new AnimationClip { name = clipName, frameRate = fps };
            var keys = new ObjectReferenceKeyframe[frames.Length];
            for (int i = 0; i < frames.Length; i++)
                keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };

            EditorCurveBinding binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            // Sprite-reference clips include one sample interval after the last
            // key. A duplicate end key adds an unwanted extra final-frame hold.
            settings.startTime = 0f;
            settings.stopTime = frames.Length / fps;
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            string path = AssetDatabase.GenerateUniqueAssetPath(outputFolder + "/" + clipName + ".anim");
            AssetDatabase.CreateAsset(clip, path);
            AssetDatabase.SaveAssets();
            Selection.activeObject = clip;
            EditorGUIUtility.PingObject(clip);
            Debug.Log("Created " + path + " (" + frames.Length + " frames, " + fps + " fps, looping).", clip);
        }

        [MenuItem("Tools/Signal Quest/Fix Selected Sprite Loops")]
        private static void FixSelectedLoops()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Stop Play mode", "Repair animation clips outside Play mode.", "OK");
                return;
            }

            AnimationClip[] clips = Selection.GetFiltered<AnimationClip>(SelectionMode.DeepAssets)
                .Where(clip => AssetDatabase.GetAssetPath(clip).EndsWith(".anim"))
                .Distinct().ToArray();
            if (clips.Length == 0)
            {
                EditorUtility.DisplayDialog("Select NPC clips",
                    "Select your NPC .anim files in Assets/Animations, then run this command.", "OK");
                return;
            }

            int repaired = 0;
            int alreadyCorrect = 0;
            foreach (AnimationClip clip in clips)
            {
                EditorCurveBinding[] bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
                // Only repair the simple 2/4-sprite clips produced by this helper.
                if (bindings.Length != 1 || AnimationUtility.GetCurveBindings(clip).Length != 0) continue;
                EditorCurveBinding binding = bindings[0];
                if (binding.type != typeof(SpriteRenderer) || binding.propertyName != "m_Sprite") continue;
                ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(clip, binding);
                if (keys == null || clip.frameRate <= 0f) continue;

                int frameCount = keys.Length;
                bool duplicateEnd = (frameCount == 3 || frameCount == 5)
                    && keys[frameCount - 1].value == keys[frameCount - 2].value;
                if (duplicateEnd) frameCount--;
                if (frameCount != 2 && frameCount != 4) continue;

                float fps = clip.frameRate;
                bool regular = true;
                for (int i = 0; i < keys.Length; i++)
                {
                    if (!(keys[i].value is Sprite) || Mathf.Abs(keys[i].time - i / fps) > 0.0001f)
                    {
                        regular = false;
                        break;
                    }
                }
                if (!regular) continue;
                ObjectReferenceKeyframe[] cleanKeys = keys.Take(frameCount).ToArray();
                Sprite[] frames = cleanKeys.Select(key => (Sprite)key.value).ToArray();
                if (frames.Distinct().Count() != frameCount
                    || frames.Select(sprite => sprite.texture).Distinct().Count() != 1) continue;

                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                float end = frameCount / fps;
                if (!duplicateEnd && Mathf.Abs(settings.startTime) < 0.0001f
                    && Mathf.Abs(settings.stopTime - end) < 0.0001f && settings.loopTime)
                {
                    alreadyCorrect++;
                    continue;
                }
                Undo.RecordObject(clip, "Fix NPC sprite loop timing");
                AnimationUtility.SetObjectReferenceCurve(clip, binding, cleanKeys);
                settings.startTime = 0f;
                settings.stopTime = end;
                settings.loopTime = true;
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                EditorUtility.SetDirty(clip);
                repaired++;
            }
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("Sprite loop timing",
                "Fixed: " + repaired + "\nAlready correct: " + alreadyCorrect
                + "\nOther clips skipped: " + (clips.Length - repaired - alreadyCorrect)
                + "\nAnimator speed settings and controller references were kept.", "OK");
        }
    }
}
#endif
