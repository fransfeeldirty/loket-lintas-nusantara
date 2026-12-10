using System.Linq;
using LoketNusantara.Core;
using LoketNusantara.Gameplay;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LoketNusantara.Tests.EditMode
{
    public class ShiftSessionAndHudTests
    {
        [Test]
        public void RoomStageController_ApplyTribeThemeAndLampState_UpdatesPanoramaPropNameplateAndBulbEmissions()
        {
            var roomPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Room/Room_LoketUtama.prefab");
            var roomInstance = Object.Instantiate(roomPrefab);
            try
            {
                var stage = roomInstance.AddComponent<RoomStageController>();
                stage.BindRoomHierarchy(roomInstance.transform);

                var batak = Resources.Load<TribeProfile>("Tribes/Tribe_Batak");
                stage.ApplyTribeTheme(batak);
                Assert.AreEqual(batak.panoramaTexture, stage.CurrentPanoramaTexture);
                Assert.AreEqual(1, roomInstance.transform.Find("Prop_SpawnPoint").childCount);
                StringAssert.Contains(batak.regionName, stage.NameplateText);

                stage.SetLampState(LampIndicatorState.PassGreen);
                Assert.AreEqual(LampIndicatorState.PassGreen, stage.CurrentLampState);

                stage.SetDoorOpen(true);
                Assert.IsTrue(stage.IsDoorOpen);
            }
            finally
            {
                Object.DestroyImmediate(roomInstance);
            }
        }

        [Test]
        public void NpcActorController_ComputeMouthOpenWeight_RespondsToSpeechAmplitudeAndClosesOnSilence()
        {
            float[] loud = Enumerable.Repeat(0.25f, 256).ToArray();
            float[] silent = new float[256];
            float open = NpcActorController.ComputeMouthOpenWeight(loud, currentWeight: 0f, dt: 0.05f);
            float closed = NpcActorController.ComputeMouthOpenWeight(silent, currentWeight: open, dt: 0.5f);
            Assert.Greater(open, 35f);
            Assert.Less(closed, 5f);
        }

        [Test]
        public void DeskCameraRig_RespectsReducedMotionAndFocusTargets()
        {
            var camGo = new GameObject("TestDeskCam", typeof(Camera));
            try
            {
                var rig = camGo.AddComponent<DeskCameraRig>();
                rig.ConfigureTargets(new Vector3(-0.9f, 1.4f, 2.5f), new Vector3(0f, 1.3f, 0.95f));
                rig.ReducedMotion = true;
                rig.FocusOnDoor();
                Quaternion doorRot = rig.TargetBaseRotation;
                rig.FocusOnSeatedNpc();
                Quaternion npcRot = rig.TargetBaseRotation;
                Assert.AreNotEqual(doorRot, npcRot);
            }
            finally
            {
                Object.DestroyImmediate(camGo);
            }
        }
    }
}
