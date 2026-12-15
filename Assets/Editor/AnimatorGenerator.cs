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
    /// Stand-in states (ArtCatalog.StandIns) borrow frames from another strip until the real art is drawn.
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
                // Only strips directly in Sprites/<Character>/ (King Cheddar's frame folders sit deeper).
                if (Path.GetDirectoryName(Path.GetDirectoryName(path)).Replace('\\', '/') != ArtCatalog.SpritesRoot) continue;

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

            // Stand-ins (ArtCatalog.StandIns): while the real art's ArtSource folder is missing, the
            // placeholder strip it replaces gets no state and the stand-in is built from borrowed frames.
            var standIns = new List<StandInSpec>();
            foreach (StandInSpec standIn in ArtCatalog.StandIns)
            {
                if (standIn.setId != group.id) continue;
                bool active = !HasSourceFolder(group.id, standIn.replaces);
                if (active) standIns.Add(standIn);
                else DeleteClip(folderPath, group.id, standIn.state); // the real art took over
            }
            foreach (StandInSpec standIn in standIns)
            {
                if (ordered.Remove(standIn.replaces)) DeleteClip(folderPath, group.id, standIn.replaces);
            }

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

                AnimatorState state = AddClipState(machine, folderPath, group.id, animName, sprites, fps, loop);
                kept.Add(animName);
                if (firstState == null) firstState = state;
                if (animName == "idle") idleState = state;
            }

            foreach (StandInSpec standIn in standIns)
            {
                if (!group.strips.TryGetValue(standIn.from, out string fromPath))
                {
                    Debug.LogWarning("AnimatorGenerator: stand-in " + group.id + " " + standIn.state + " borrows '" + standIn.from +
                                     "', which has no strip; skipped.");
                    continue;
                }
                Sprite[] all = LoadSprites(fromPath);
                int first = Mathf.Clamp(standIn.firstFrame, 0, Mathf.Max(0, all.Length - 1));
                int last = standIn.lastFrame < 0 ? all.Length - 1 : Mathf.Min(standIn.lastFrame, all.Length - 1);
                if (all.Length == 0 || last < first)
                {
                    Debug.LogWarning("AnimatorGenerator: stand-in " + group.id + " " + standIn.state + " found no frames in " + fromPath + "; skipped.");
                    continue;
                }
                Sprite[] sprites = all.Skip(first).Take(last - first + 1).ToArray();
                AddClipState(machine, folderPath, group.id, standIn.state, sprites, standIn.fps, standIn.loop);
                kept.Add(standIn.state);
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

        /// <summary>One state named <paramref name="stateName"/> playing its own clip &lt;id&gt;_&lt;stateName&gt;.anim.</summary>
        static AnimatorState AddClipState(AnimatorStateMachine machine, string folderPath, string id, string stateName,
                                          Sprite[] sprites, float fps, bool loop)
        {
            string clipPath = folderPath + "/" + id + "_" + stateName + ".anim";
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
                if (child.state.name == stateName) state = child.state;
            }
            if (state == null) state = machine.AddState(stateName);
            state.motion = clip;
            return state;
        }

        static void DeleteClip(string folderPath, string id, string stateName)
        {
            string clipPath = folderPath + "/" + id + "_" + stateName + ".anim";
            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath) != null) AssetDatabase.DeleteAsset(clipPath);
        }

        /// <summary>True if the character's drawn frames for this animation exist (Assets/ArtSource/&lt;Character&gt;/&lt;anim&gt;/).</summary>
        static bool HasSourceFolder(string setId, string anim)
        {
            FrameSourceSpec source = CharacterFrameImporter.Sources.FirstOrDefault(s => s.setId == setId);
            if (source == null) return false;
            string full = EditorUtil.FullPath(source.sourceFolder);
            return Directory.Exists(full) &&
                   Directory.GetDirectories(full).Any(d => string.Equals(Path.GetFileName(d), anim, System.StringComparison.OrdinalIgnoreCase));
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
