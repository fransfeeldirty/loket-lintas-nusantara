using System;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace LoketNusantara.Editor
{
    public static class NpcAnimationGenerator
    {
        public const string OutputDirectory = "Assets/Art/Animations";
        public const string ControllerPath = OutputDirectory + "/NpcLoketController.controller";

        public static AnimatorController GenerateSharedControllerAndClips()
        {
            EnsureFolder("Assets/Art");
            EnsureFolder(OutputDirectory);

            AnimationClip walk = CreateWalkClip();
            AnimationClip sitDown = CreateSitDownClip();
            AnimationClip sitIdle = CreateSitIdleClip();
            AnimationClip talkGesture = CreateTalkGestureClip();
            AnimationClip reactFail = CreateReactFailClip();
            AnimationClip reactPass = CreateReactPassClip();

            SaveClip(walk, OutputDirectory + "/Walk.anim", loop: true);
            SaveClip(sitDown, OutputDirectory + "/SitDown.anim", loop: false);
            SaveClip(sitIdle, OutputDirectory + "/SitIdle.anim", loop: true);
            SaveClip(talkGesture, OutputDirectory + "/TalkGesture.anim", loop: true);
            SaveClip(reactFail, OutputDirectory + "/ReactFail.anim", loop: false);
            SaveClip(reactPass, OutputDirectory + "/ReactPass.anim", loop: false);

            if (File.Exists(ControllerPath))
            {
                AssetDatabase.DeleteAsset(ControllerPath);
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            AnimatorStateMachine sm = controller.layers[0].stateMachine;

            AnimatorState idleState = sm.AddState("SitIdle");
            idleState.motion = sitIdle;
            sm.defaultState = idleState;

            AnimatorState walkState = sm.AddState("Walk");
            walkState.motion = walk;

            AnimatorState sitDownState = sm.AddState("SitDown");
            sitDownState.motion = sitDown;

            AnimatorState talkState = sm.AddState("TalkGesture");
            talkState.motion = talkGesture;

            AnimatorState failState = sm.AddState("ReactFail");
            failState.motion = reactFail;

            AnimatorState passState = sm.AddState("ReactPass");
            passState.motion = reactPass;

            AddReturnToSitIdle(sitDownState, idleState, exitTime: 0.95f);
            AddReturnToSitIdle(failState, idleState, exitTime: 0.95f);
            AddReturnToSitIdle(passState, idleState, exitTime: 0.95f);

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static void AddReturnToSitIdle(AnimatorState from, AnimatorState sitIdle, float exitTime)
        {
            AnimatorStateTransition tr = from.AddTransition(sitIdle);
            tr.hasExitTime = true;
            tr.exitTime = exitTime;
            tr.duration = 0.2f;
        }

        private static AnimationClip CreateWalkClip()
        {
            var clip = new AnimationClip { name = "Walk" };
            SetMuscleWave(clip, "Left Upper Leg Front-Back", 0.9f, -0.45f, 0.45f);
            SetMuscleWave(clip, "Right Upper Leg Front-Back", 0.9f, 0.45f, -0.45f);
            SetMuscleWave(clip, "Left Lower Leg Stretch", 0.9f, 0.2f, 0.7f);
            SetMuscleWave(clip, "Right Lower Leg Stretch", 0.9f, 0.7f, 0.2f);
            SetMuscleWave(clip, "Left Arm Down-Up", 0.9f, -0.35f, -0.25f);
            SetMuscleWave(clip, "Right Arm Down-Up", 0.9f, -0.25f, -0.35f);
            SetMuscleWave(clip, "Left Arm Front-Back", 0.9f, 0.3f, -0.3f);
            SetMuscleWave(clip, "Right Arm Front-Back", 0.9f, -0.3f, 0.3f);
            SetRootPose(clip, 0.9f, startY: 0.95f, endY: 0.95f);
            return clip;
        }

        private static AnimationClip CreateSitDownClip()
        {
            var clip = new AnimationClip { name = "SitDown" };
            SetMuscleRamp(clip, "Left Upper Leg Front-Back", 0.6f, 0f, 0.75f);
            SetMuscleRamp(clip, "Right Upper Leg Front-Back", 0.6f, 0f, 0.75f);
            SetMuscleRamp(clip, "Left Lower Leg Stretch", 0.6f, 0.8f, -0.35f);
            SetMuscleRamp(clip, "Right Lower Leg Stretch", 0.6f, 0.8f, -0.35f);
            SetMuscleRamp(clip, "Left Arm Down-Up", 0.6f, -0.3f, -0.15f);
            SetMuscleRamp(clip, "Right Arm Down-Up", 0.6f, -0.3f, -0.15f);
            SetRootPose(clip, 0.6f, startY: 0.95f, endY: 0.62f);
            return clip;
        }

        private static AnimationClip CreateSitIdleClip()
        {
            var clip = new AnimationClip { name = "SitIdle" };
            ApplySeatedLegPose(clip, 2.0f);
            SetMuscleWave(clip, "Chest Front-Back", 2.0f, -0.04f, 0.04f);
            SetMuscleWave(clip, "Head Nod Down-Up", 2.0f, -0.03f, 0.05f);
            SetMuscleConstant(clip, "Left Arm Down-Up", 2.0f, -0.18f);
            SetMuscleConstant(clip, "Right Arm Down-Up", 2.0f, -0.18f);
            SetMuscleConstant(clip, "Left Forearm Stretch", 2.0f, 0.1f);
            SetMuscleConstant(clip, "Right Forearm Stretch", 2.0f, 0.1f);
            SetRootPose(clip, 2.0f, startY: 0.62f, endY: 0.62f);
            return clip;
        }

        private static AnimationClip CreateTalkGestureClip()
        {
            var clip = new AnimationClip { name = "TalkGesture" };
            ApplySeatedLegPose(clip, 1.4f);
            SetMuscleWave(clip, "Head Nod Down-Up", 1.4f, -0.08f, 0.12f);
            SetMuscleWave(clip, "Right Arm Down-Up", 1.4f, -0.1f, 0.15f);
            SetMuscleWave(clip, "Right Forearm Stretch", 1.4f, -0.25f, 0.1f);
            SetMuscleConstant(clip, "Left Arm Down-Up", 1.4f, -0.18f);
            SetRootPose(clip, 1.4f, startY: 0.62f, endY: 0.62f);
            return clip;
        }

        private static AnimationClip CreateReactFailClip()
        {
            var clip = new AnimationClip { name = "ReactFail" };
            ApplySeatedLegPose(clip, 1.3f);
            SetMuscleWave(clip, "Head Turn Left-Right", 1.3f, -0.45f, 0.45f);
            SetMuscleWave(clip, "Left Arm Down-Up", 1.3f, -0.15f, 0.35f);
            SetMuscleWave(clip, "Right Arm Down-Up", 1.3f, -0.15f, 0.35f);
            SetMuscleWave(clip, "Left Forearm Stretch", 1.3f, 0.1f, -0.35f);
            SetMuscleWave(clip, "Right Forearm Stretch", 1.3f, 0.1f, -0.35f);
            SetRootPose(clip, 1.3f, startY: 0.62f, endY: 0.62f);
            return clip;
        }

        private static AnimationClip CreateReactPassClip()
        {
            var clip = new AnimationClip { name = "ReactPass" };
            ApplySeatedLegPose(clip, 1.4f);
            SetMuscleWave(clip, "Head Nod Down-Up", 1.4f, -0.2f, 0.25f);
            SetMuscleWave(clip, "Left Arm Down-Up", 1.4f, 0.1f, 0.45f);
            SetMuscleWave(clip, "Right Arm Down-Up", 1.4f, 0.1f, 0.45f);
            SetMuscleWave(clip, "Chest Front-Back", 1.4f, 0.0f, 0.12f);
            SetRootPose(clip, 1.4f, startY: 0.62f, endY: 0.62f);
            return clip;
        }

        private static void ApplySeatedLegPose(AnimationClip clip, float duration)
        {
            SetMuscleConstant(clip, "Left Upper Leg Front-Back", duration, 0.75f);
            SetMuscleConstant(clip, "Right Upper Leg Front-Back", duration, 0.75f);
            SetMuscleConstant(clip, "Left Lower Leg Stretch", duration, -0.35f);
            SetMuscleConstant(clip, "Right Lower Leg Stretch", duration, -0.35f);
        }

        private static void SetRootPose(AnimationClip clip, float duration, float startY, float endY)
        {
            clip.SetCurve("", typeof(Animator), "RootT.x", AnimationCurve.Constant(0f, duration, 0f));
            clip.SetCurve("", typeof(Animator), "RootT.y", AnimationCurve.Linear(0f, startY, duration, endY));
            clip.SetCurve("", typeof(Animator), "RootT.z", AnimationCurve.Constant(0f, duration, 0f));
            clip.SetCurve("", typeof(Animator), "RootQ.x", AnimationCurve.Constant(0f, duration, 0f));
            clip.SetCurve("", typeof(Animator), "RootQ.y", AnimationCurve.Constant(0f, duration, 0f));
            clip.SetCurve("", typeof(Animator), "RootQ.z", AnimationCurve.Constant(0f, duration, 0f));
            clip.SetCurve("", typeof(Animator), "RootQ.w", AnimationCurve.Constant(0f, duration, 1f));
        }

        private static void SetMuscleConstant(AnimationClip clip, string muscleName, float duration, float value)
        {
            string resolved = ResolveMuscleProperty(muscleName);
            if (resolved != null)
            {
                clip.SetCurve("", typeof(Animator), resolved, AnimationCurve.Constant(0f, duration, value));
            }
        }

        private static void SetMuscleRamp(AnimationClip clip, string muscleName, float duration, float from, float to)
        {
            string resolved = ResolveMuscleProperty(muscleName);
            if (resolved != null)
            {
                clip.SetCurve("", typeof(Animator), resolved, AnimationCurve.EaseInOut(0f, from, duration, to));
            }
        }

        private static void SetMuscleWave(AnimationClip clip, string muscleName, float duration, float minVal, float maxVal)
        {
            string resolved = ResolveMuscleProperty(muscleName);
            if (resolved == null)
            {
                return;
            }
            var curve = new AnimationCurve(
                new Keyframe(0f, minVal),
                new Keyframe(duration * 0.5f, maxVal),
                new Keyframe(duration, minVal));
            clip.SetCurve("", typeof(Animator), resolved, curve);
        }

        private static string ResolveMuscleProperty(string target)
        {
            string[] names = HumanTrait.MuscleName;
            for (int i = 0; i < names.Length; i++)
            {
                if (string.Equals(names[i], target, StringComparison.OrdinalIgnoreCase))
                {
                    return names[i];
                }
            }
            return null;
        }

        private static void SaveClip(AnimationClip clip, string assetPath, bool loop)
        {
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            settings.keepOriginalOrientation = true;
            settings.keepOriginalPositionXZ = true;
            settings.keepOriginalPositionY = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            if (File.Exists(assetPath))
            {
                AssetDatabase.DeleteAsset(assetPath);
            }
            AssetDatabase.CreateAsset(clip, assetPath);
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath))
            {
                return;
            }
            string parent = Path.GetDirectoryName(assetPath)?.Replace('\\', '/') ?? "Assets";
            string folderName = Path.GetFileName(assetPath);
            if (!AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }
}
