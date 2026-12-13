using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace CakeDog.EditorTools
{
    /// <summary>
    /// Builds one AnimationClip per sprite strip and one AnimatorController per sprite set under
    /// Assets/Art/Animations. Controllers contain states only (one per animation, named exactly like
    /// the animation) and no transitions: code calls animator.Play("idle") and so on.
    /// Fps and looping come from <see cref="ArtCatalog"/>; unknown names default to 8 fps, looping.
    /// Frame size is per strip (its PNG height): one controller can mix 128 px and 192 px clips, and
    /// since every frame has a bottom-centre pivot at PPU 128 the character stays put and the same size.
    /// </summary>
    public static class AnimatorGenerator
    {
        class SetGroup
        {
            public string id;
            public string folder;
            public readonly Dictionary<string, string> strips = new Dictionary<string, string>();
        }

        public static void Run()
        {
            EditorUtil.EnsureFolder(ArtCatalog.AnimationsRoot);

            var groups = new Dictionary<string, SetGroup>();
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtCatalog.SpritesRoot }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".png")) continue;

                string file = Path.GetFileNameWithoutExtension(path);
                int underscore = file.IndexOf('_');
                if (underscore <= 0 || underscore == file.Length - 1) continue;

                string id = file.Substring(0, underscore);
                string anim = file.Substring(underscore + 1);
                if (!groups.TryGetValue(id, out SetGroup group))
                {
                    group = new SetGroup { id = id, folder = Path.GetFileName(Path.GetDirectoryName(path)) };
                    groups[id] = group;
                }
                group.strips[anim] = path;
            }

            foreach (SetGroup group in groups.Values.OrderBy(g => g.id))
                BuildController(group);

            AssetDatabase.SaveAssets();
            Debug.Log("AnimatorGenerator: " + groups.Count + " animator controller(s) up to date.");
        }

        static void BuildController(SetGroup group)
        {
            string folderPath = ArtCatalog.AnimationsRoot + "/" + group.folder;
            EditorUtil.EnsureFolder(folderPath);

            string controllerPath = folderPath + "/" + group.id + ".controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);

            AnimatorStateMachine machine = controller.layers[0].stateMachine;

            // Animations listed in ArtCatalog come first in their listed order, then any extras.
            var ordered = new List<string>();
            SpriteSetSpec spec = ArtCatalog.FindSet(group.id);
            if (spec != null)
            {
                foreach (AnimSpec anim in spec.anims)
                    if (group.strips.ContainsKey(anim.name)) ordered.Add(anim.name);
            }
            foreach (string anim in group.strips.Keys.OrderBy(k => k))
                if (!ordered.Contains(anim)) ordered.Add(anim);

            var kept = new HashSet<string>();
            AnimatorState firstState = null;
            AnimatorState idleState = null;

            foreach (string animName in ordered)
            {
                string stripPath = group.strips[animName];
                Sprite[] sprites = LoadSprites(stripPath);
                if (sprites.Length == 0)
                {
                    Debug.LogWarning("AnimatorGenerator: no sprites found in " + stripPath + " (run the sprite import step first).");
                    continue;
                }

                // The slices must be this strip's own frame size; stale slices (from a strip that changed
                // size since the import step ran) would put the wrong part of the image in each frame. The clip
                // is still built so the state stays.
                if (EditorUtil.TryReadPngSize(stripPath, out _, out int frameSize) &&
                    sprites.Any(s => Mathf.RoundToInt(s.rect.width) != frameSize || Mathf.RoundToInt(s.rect.height) != frameSize))
                {
                    Debug.LogWarning("AnimatorGenerator: the slices of " + stripPath + " are not its " + frameSize + " px frames; " +
                                     "run the sprite import step, then Animators again.");
                }

                AnimSpec animSpec = ArtCatalog.FindAnim(group.id, animName);
                float fps = animSpec != null ? animSpec.fps : ArtCatalog.DefaultFps;
                bool loop = animSpec == null || animSpec.loop;

                string clipPath = folderPath + "/" + group.id + "_" + animName + ".anim";
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
                if (clip == null)
                {
                    clip = new AnimationClip();
                    AssetDatabase.CreateAsset(clip, clipPath);
                }
                FillClip(clip, sprites, fps, loop);

                AnimatorState state = null;
                foreach (ChildAnimatorState child in machine.states)
                {
                    if (child.state.name == animName) state = child.state;
                }
                if (state == null) state = machine.AddState(animName);
                state.motion = clip;

                kept.Add(animName);
                if (firstState == null) firstState = state;
                if (animName == "idle") idleState = state;
            }

            // Remove states whose strip no longer exists.
            foreach (ChildAnimatorState child in machine.states.ToArray())
            {
                if (!kept.Contains(child.state.name)) machine.RemoveState(child.state);
            }

            AnimatorState defaultState = idleState != null ? idleState : firstState;
            if (defaultState != null) machine.defaultState = defaultState;

            EditorUtility.SetDirty(controller);
        }

        static Sprite[] LoadSprites(string stripPath)
        {
            return AssetDatabase.LoadAllAssetsAtPath(stripPath)
                .OfType<Sprite>()
                .OrderBy(s => FrameIndex(s.name))
                .ToArray();
        }

        static int FrameIndex(string spriteName)
        {
            int underscore = spriteName.LastIndexOf('_');
            return underscore >= 0 && int.TryParse(spriteName.Substring(underscore + 1), out int index) ? index : 0;
        }

        static void FillClip(AnimationClip clip, Sprite[] sprites, float fps, bool loop)
        {
            clip.frameRate = fps;

            // One key per frame, plus a closing key so the last frame is shown for a full frame.
            var keys = new ObjectReferenceKeyframe[sprites.Length + 1];
            for (int i = 0; i < sprites.Length; i++)
                keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = sprites[i] };
            keys[sprites.Length] = new ObjectReferenceKeyframe { time = sprites.Length / fps, value = sprites[sprites.Length - 1] };

            EditorCurveBinding binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            EditorUtility.SetDirty(clip);
        }
    }
}
