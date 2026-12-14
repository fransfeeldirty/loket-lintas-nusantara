using System.Collections.Generic;
using System.IO;
using LoketNusantara.Core;
using LoketNusantara.Gameplay;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LoketNusantara.Tests.EditMode
{
    public sealed class StreamerReadyV4Tests
    {
        private static readonly string[] ExpectedTribes = { "Batak", "Jawa", "Sunda", "Minang", "Papua", "Bali" };
        private static readonly string[] ExpectedBlendShapes = { "MouthOpen", "Blink", "Smile", "Frown", "Surprised" };

        [Test]
        public void ImportedPbrRoomAndNpcMaterials_HaveBaseColorAndNormalMapsBound()
        {
            string[] roomMats = { "M_Wood_Teak", "M_Room_Wall", "M_Room_Floor", "M_Chair_Leather", "M_OfficeProps_Atlas" };
            foreach (string matName in roomMats)
            {
                Material mat = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Art/Materials/{matName}.mat");
                Assert.IsNotNull(mat, $"Missing room material {matName}.mat");
                Assert.IsNotNull(mat.mainTexture, $"Expected _MainTex on {matName}.mat");
                Assert.IsNotNull(mat.GetTexture("_BumpMap"), $"Expected _BumpMap normal map on {matName}.mat");
            }

            foreach (string tribe in ExpectedTribes)
            {
                Material npcMat = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Art/Materials/M_NPC_{tribe}.mat");
                Assert.IsNotNull(npcMat, $"Missing NPC material M_NPC_{tribe}.mat");
                Assert.IsNotNull(npcMat.mainTexture, $"Expected BaseColor texture on M_NPC_{tribe}.mat");
                Assert.IsNotNull(npcMat.GetTexture("_BumpMap"), $"Expected Normal map on M_NPC_{tribe}.mat");
            }
        }

        [Test]
        public void ImportedNpcPrefabs_ExposeAllFiveFacialBlendShapes()
        {
            foreach (string tribe in ExpectedTribes)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/NPCs/NPC_{tribe}.prefab");
                Assert.IsNotNull(prefab, $"Missing NPC prefab for {tribe}");
                SkinnedMeshRenderer smr = prefab.GetComponentInChildren<SkinnedMeshRenderer>();
                Assert.IsNotNull(smr, $"Missing SkinnedMeshRenderer on NPC_{tribe}");
                Assert.IsNotNull(smr.sharedMesh, $"Missing sharedMesh on NPC_{tribe}");

                foreach (string shape in ExpectedBlendShapes)
                {
                    int idx = smr.sharedMesh.GetBlendShapeIndex(shape);
                    Assert.GreaterOrEqual(idx, 0, $"NPC_{tribe} is missing BlendShape '{shape}'");
                }
            }
        }

        [Test]
        public void NpcActorController_TransitionsExpressionsAndAutoBlinksSafely()
        {
            GameObject host = new GameObject("TestNpcActorHost");
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/NPCs/NPC_Batak.prefab");
            GameObject instance = Object.Instantiate(prefab);
            try
            {
                var controller = host.AddComponent<NpcActorController>();
                controller.BindNpcInstance(instance);
                Assert.IsTrue(controller.HasExpressionBlendShapes);

                controller.SetReactionForEvaluation(finalScore: 95, passed: true, spIssued: false);
                Assert.AreEqual(NpcExpression.Surprised, controller.CurrentExpression);

                for (int i = 0; i < 6; i++)
                {
                    controller.StepFacialAnimation(0.05f);
                }
                Assert.Greater(controller.CurrentSurprisedWeight, 20f);

                for (int i = 0; i < 12; i++)
                {
                    controller.StepFacialAnimation(0.05f);
                }
                Assert.AreEqual(NpcExpression.Smile, controller.CurrentExpression);
                Assert.Greater(controller.CurrentSmileWeight, 20f);

                controller.SetExpression(NpcExpression.Neutral, 0f);
                bool observedBlink = false;
                for (int i = 0; i < 200; i++)
                {
                    controller.StepFacialAnimation(0.04f);
                    if (controller.CurrentBlinkWeight > 10f)
                    {
                        observedBlink = true;
                        break;
                    }
                }
                Assert.IsTrue(observedBlink, "Expected automatic blink pulse during neutral idle.");
            }
            finally
            {
                Object.DestroyImmediate(instance);
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void DeskCameraRig_ReactionPunchRespectsReducedMotion()
        {
            GameObject camGo = new GameObject("TestCameraRig", typeof(Camera), typeof(DeskCameraRig));
            try
            {
                Camera cam = camGo.GetComponent<Camera>();
                cam.fieldOfView = 56f;
                DeskCameraRig rig = camGo.GetComponent<DeskCameraRig>();

                rig.ReducedMotion = false;
                rig.TriggerReactionPunch(CameraReactionKind.RoastShock);
                Quaternion shake = rig.StepReaction(0.15f);
                Assert.Less(cam.fieldOfView, 55f, "Expected dramatic FOV zoom-in on RoastShock.");
                Assert.AreNotEqual(Quaternion.identity, shake, "Expected micro-shake offset on RoastShock.");

                for (int i = 0; i < 20; i++)
                {
                    rig.StepReaction(0.05f);
                }
                Assert.AreEqual(56f, cam.fieldOfView, 0.1f, "Expected FOV to return to base 56.");

                rig.ReducedMotion = true;
                rig.TriggerReactionPunch(CameraReactionKind.RoastShock);
                Quaternion reducedShake = rig.StepReaction(0.15f);
                Assert.AreEqual(56f, cam.fieldOfView, 0.01f, "ReducedMotion must keep FOV fixed.");
                Assert.AreEqual(Quaternion.identity, reducedShake, "ReducedMotion must suppress camera shake.");
            }
            finally
            {
                Object.DestroyImmediate(camGo);
            }
        }

        [Test]
        public void EndlessMode_DeckCycleScoreStreakAndLocalRecordsWorkHermetically()
        {
            var calc = new ShiftScoreCalculator(6, isEndlessMode: true);
            for (int i = 0; i < 8; i++)
            {
                AttemptOutcome outcome = calc.RecordAttempt($"tribe_{i % 6}", $"Suku {i}", 80, 65);
                Assert.AreEqual(AttemptOutcome.GuestPassed, outcome);
                Assert.IsFalse(calc.IsShiftOver, "Endless shift must not stop at 6 guests.");
            }
            Assert.AreEqual(8, calc.PassedGuestCount);
            Assert.AreEqual(8, calc.CurrentStreak);
            Assert.AreEqual(8, calc.BestStreak);

            // Trigger 3 SPs to end the endless shift
            for (int sp = 0; sp < 3; sp++)
            {
                calc.RecordAttempt("batak", "Batak", 20, 65);
                calc.RecordAttempt("batak", "Batak", 20, 65);
                AttemptOutcome spOut = calc.RecordAttempt("batak", "Batak", 20, 65);
                Assert.AreEqual(AttemptOutcome.GuestWalkedOutSpIssued, spOut);
            }
            Assert.IsTrue(calc.IsFired);
            Assert.IsTrue(calc.IsShiftOver);
            Assert.AreEqual(0, calc.CurrentStreak);
            Assert.AreEqual(8, calc.BestStreak);

            var data = new PlayerProgressData();
            string emptySummary = LocalProgressStore.FormatEndlessRecordSummary(data);
            Assert.IsTrue(emptySummary.Contains("Belum ada rekor"), "Expected honest empty state for endless records.");
            Assert.IsFalse(emptySummary.Contains("\u2014") || emptySummary.Contains("\u2013"));

            bool isNew = LocalProgressStore.RecordEndlessSession(data, calc.PassedGuestCount, calc.BestStreak, 78.5f);
            Assert.IsTrue(isNew);
            string populatedSummary = LocalProgressStore.FormatEndlessRecordSummary(data);
            Assert.IsTrue(populatedSummary.Contains("8 Tamu"));
            Assert.IsTrue(populatedSummary.Contains("x8"));
            Assert.IsFalse(populatedSummary.Contains("\u2014") || populatedSummary.Contains("\u2013"));

            string tempFile = Path.Combine(Path.GetTempPath(), $"loket_v4_test_{System.Guid.NewGuid():N}.json");
            try
            {
                LocalProgressStore.Save(tempFile, data);
                PlayerProgressData reloaded = LocalProgressStore.Load(tempFile);
                Assert.AreEqual(1, reloaded.endlessSessionsCompleted);
                Assert.AreEqual(8, reloaded.endlessBestGuestsServed);
                Assert.AreEqual(8, reloaded.endlessBestStreak);
            }
            finally
            {
                if (File.Exists(tempFile))
                {
                    File.Delete(tempFile);
                }
            }
        }

        [Test]
        public void ShiftDeckManager_AppendNextCycle_AvoidsBackToBackBoundaryTribeRepeat()
        {
            TribeProfile[] tribes = Resources.LoadAll<TribeProfile>("Tribes");
            Assert.GreaterOrEqual(tribes.Length, 2);

            var deck = new ShiftDeckManager();
            List<ShiftGuestAssignment> queue = deck.BuildShiftQueue(tribes, tribes.Length, seed: 42);
            string lastOfCycle1 = queue[queue.Count - 1].Tribe.tribeId;

            deck.AppendNextCycle(queue, tribes, seed: 99);
            string firstOfCycle2 = queue[tribes.Length].Tribe.tribeId;
            Assert.AreNotEqual(lastOfCycle1, firstOfCycle2, "Next endless cycle should not immediately repeat the last tribe.");
        }
    }
}
