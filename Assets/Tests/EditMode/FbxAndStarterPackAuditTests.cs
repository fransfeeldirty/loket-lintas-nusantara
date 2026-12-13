using System.IO;
using LoketNusantara.Core;
using LoketNusantara.Editor;
using LoketNusantara.Gameplay;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LoketNusantara.Tests.EditMode
{
    public class FbxAndStarterPackAuditTests
    {
        [Test]
        public void ImportedRoomAndNpcPrefabs_MatchVerifiedBlenderHierarchyHumanoidAndMouthOpenContracts()
        {
            var room = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Room/Room_LoketUtama.prefab");
            Assert.IsNotNull(room, "Room_LoketUtama.prefab missing");

            string[] requiredRoomChildren =
            {
                "Door_Loket",
                "Panorama_Screen",
                "Lamp_Desk_Bulb",
                "Lamp_Door_Bulb",
                "Desk_Nameplate",
                "Prop_SpawnPoint",
                "NPC_Chair"
            };
            foreach (string child in requiredRoomChildren)
            {
                Assert.IsNotNull(room.transform.Find(child), $"Missing child {child}");
            }

            string[] tribes = { "Batak", "Jawa", "Sunda", "Minang", "Papua", "Bali" };
            string[] propFiles =
            {
                "Prop_Batak_KopiUlos",
                "Prop_Jawa_BlangkonWedang",
                "Prop_Sunda_Angklung",
                "Prop_Minang_MiniGadang",
                "Prop_Papua_Tifa",
                "Prop_Bali_UkiranCanang"
            };

            foreach (string tribe in tribes)
            {
                var npc = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/NPCs/NPC_{tribe}.prefab");
                Assert.IsNotNull(npc, $"Missing NPC_{tribe}");
                var animator = npc.GetComponent<Animator>();
                Assert.IsNotNull(animator, $"Missing Animator on NPC_{tribe}");
                Assert.IsNotNull(animator.runtimeAnimatorController, $"Missing AnimatorController on NPC_{tribe}");
                Assert.IsTrue(
                    animator.avatar != null && animator.avatar.isValid && animator.avatar.isHuman,
                    $"NPC_{tribe} avatar not valid Humanoid");

                var smr = npc.GetComponentInChildren<SkinnedMeshRenderer>();
                Assert.IsNotNull(smr, $"Missing SkinnedMeshRenderer on NPC_{tribe}");
                Assert.GreaterOrEqual(
                    smr.sharedMesh.GetBlendShapeIndex("MouthOpen"),
                    0,
                    $"NPC_{tribe} missing MouthOpen blendshape");
            }

            foreach (string propName in propFiles)
            {
                var prop = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Props/{propName}.prefab");
                Assert.IsNotNull(prop, $"Missing {propName}.prefab");
            }
        }

        [Test]
        public void StarterPackTribeProfiles_ContainSixCompleteTribesWithValidAudioPanoramasProsodyAndNoEmDashes()
        {
            TribeProfile[] tribes = Resources.LoadAll<TribeProfile>("Tribes");
            Assert.AreEqual(6, tribes.Length, "Expected 6 TribeProfile assets in Resources/Tribes");

            foreach (var t in tribes)
            {
                Assert.IsNotNull(t.npcPrefab, t.tribeId);
                Assert.IsNotNull(t.deskPropPrefab, t.tribeId);
                Assert.IsNotNull(t.panoramaTexture, t.tribeId);
                Assert.IsNotNull(t.entranceStingClip, t.tribeId);
                Assert.IsNotNull(t.greetingClip, t.tribeId);
                Assert.IsNotNull(t.passPraiseClip, t.tribeId);
                Assert.IsNotNull(t.failTeaseClip, t.tribeId);
                Assert.GreaterOrEqual(t.challengePhrases.Count, 6, t.tribeId);
                Assert.IsFalse(t.greetingSubtitle.Contains('\u2014') || t.greetingSubtitle.Contains('\u2013'));
                Assert.IsFalse(t.passSubtitle.Contains('\u2014') || t.passSubtitle.Contains('\u2013'));
                Assert.IsFalse(t.failSubtitle.Contains('\u2014') || t.failSubtitle.Contains('\u2013'));

                foreach (var p in t.challengePhrases)
                {
                    Assert.IsNotNull(p.referenceVoiceClip, p.phraseId);
                    Assert.IsTrue(p.bakedProsody.IsValid, p.phraseId);
                    Assert.Greater(p.bakedProsody.normalizedPitch.Length, 10, p.phraseId);
                    Assert.IsFalse(p.targetPhrase.Contains('\u2014') || p.targetPhrase.Contains('\u2013'));
                    Assert.IsFalse(p.targetPhrase.StartsWith(" "), $"Leading space in {p.phraseId}");
                }
            }

            TribeProfile tempClone = Object.Instantiate(tribes[0]);
            tempClone.tribeId = "TempRecorderTest";
            string tempWavPath = "Assets/Audio/Voices/TempRecorderTest/temp_recorder_test.wav";
            try
            {
                float[] humanPcm = ProsodyExtractorAndDtwTests.SynthesizePitchGlide(16000, 1.2f, 130f, 205f, 145f);
                ReferenceVoiceRecorderWindow.SaveRecordedClipAndBakeProsody(
                    tempClone,
                    phraseIndex: 0,
                    humanPcm,
                    overrideAssetWavPath: tempWavPath);
                Assert.IsTrue(tempClone.challengePhrases[0].isHumanRecorded);
                Assert.IsNotNull(tempClone.challengePhrases[0].referenceVoiceClip);
                Assert.IsTrue(tempClone.challengePhrases[0].bakedProsody.IsValid);
            }
            finally
            {
                Object.DestroyImmediate(tempClone);
                if (File.Exists(tempWavPath))
                {
                    AssetDatabase.DeleteAsset("Assets/Audio/Voices/TempRecorderTest");
                }
            }
        }

        [Test]
        public void MainSceneAndScripts_ExistAreWiredAndContainZeroEmDashes()
        {
            Assert.IsTrue(File.Exists("Assets/Scenes/LoketMain.unity"), "LoketMain.unity missing");
            Assert.IsTrue(File.Exists("Assets/StreamingAssets/Whisper/ggml-tiny.bin"), "ggml-tiny.bin missing");
            Assert.GreaterOrEqual(EditorBuildSettings.scenes.Length, 1, "No scenes registered in EditorBuildSettings");
            Assert.AreEqual("Assets/Scenes/LoketMain.unity", EditorBuildSettings.scenes[0].path);

            foreach (string csFile in Directory.GetFiles("Assets/Scripts", "*.cs", SearchOption.AllDirectories))
            {
                string text = File.ReadAllText(csFile);
                Assert.IsFalse(text.Contains('\u2014') || text.Contains('\u2013'), $"Forbidden dash in {csFile}");
            }
        }

        [Test]
        public void LoadedMainScene_KeepsRoomFloorHorizontalAndPlacesCameraAndChairOutsideDeskBounds()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/LoketMain.unity", OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            GameObject roomGo = GameObject.Find("Room_LoketUtama");
            Assert.IsNotNull(roomGo);

            Renderer floorRenderer = roomGo.transform.Find("Room_Floor").GetComponent<Renderer>();
            Assert.Less(floorRenderer.bounds.size.y, 0.25f, "Room_Floor is tipped vertically instead of horizontal!");
            Assert.Greater(floorRenderer.bounds.size.x, 3.5f);
            Assert.Greater(floorRenderer.bounds.size.z, 4.0f);

            Renderer deskRenderer = roomGo.transform.Find("Service_Desk").GetComponent<Renderer>();
            Renderer chairRenderer = roomGo.transform.Find("NPC_Chair").GetComponent<Renderer>();
            Renderer deskBulbRenderer = roomGo.transform.Find("Lamp_Desk_Bulb").GetComponent<Renderer>();
            Renderer doorBulbRenderer = roomGo.transform.Find("Lamp_Door_Bulb").GetComponent<Renderer>();
            Renderer nameplateRenderer = roomGo.transform.Find("Desk_Nameplate").GetComponent<Renderer>();
            Renderer doorRenderer = roomGo.transform.Find("Door_Loket").GetComponent<Renderer>();

            var stage = roomGo.GetComponent<RoomStageController>();
            stage.BindRoomHierarchy(roomGo.transform);

            Vector3 seatPos = stage.SeatedNpcWorldPosition;
            Assert.Greater(Mathf.Abs(seatPos.z - deskRenderer.bounds.center.z), 0.45f, "NPC seat position overlaps Service_Desk!");
            Assert.Less(Vector3.Distance( new Vector3(seatPos.x, chairRenderer.bounds.center.y, seatPos.z), chairRenderer.bounds.center), 0.25f);

            Light deskLight = roomGo.transform.Find("Lamp_Desk_Bulb/IndicatorPointLight").GetComponent<Light>();
            Light doorLight = roomGo.transform.Find("Lamp_Door_Bulb/IndicatorPointLight").GetComponent<Light>();
            Assert.Less(Vector3.Distance(deskLight.transform.position, deskBulbRenderer.bounds.center), 0.30f, "Desk indicator light misplaced");
            Assert.Less(Vector3.Distance(doorLight.transform.position, doorBulbRenderer.bounds.center), 0.30f, "Door indicator light misplaced");

            Transform nameplateCanvas = stage.NameplateCanvasTransform;
            Assert.IsNotNull(nameplateCanvas);
            Assert.Less(Vector3.Distance(nameplateCanvas.position, nameplateRenderer.bounds.center), 0.25f, "NameplateCanvas misplaced");

            Camera mainCam = Camera.main;
            Assert.IsNotNull(mainCam);
            Assert.Greater(Mathf.Abs(mainCam.transform.position.z - deskRenderer.bounds.center.z), 0.45f);
            Assert.AreNotEqual(Mathf.Sign(mainCam.transform.position.z - deskRenderer.bounds.center.z),
                               Mathf.Sign(chairRenderer.bounds.center.z - deskRenderer.bounds.center.z),
                               "Camera and NPC chair must be on opposite sides of Service_Desk");

            stage.SetDoorOpen(true);
            Assert.Greater(doorRenderer.bounds.size.y, 1.90f, "Door_Loket tipped sideways when opened instead of rotating around vertical hinge!");
            stage.SetDoorOpen(false);
        }

        [Test]
        public void HumanVoicePackImporter_ConvertsAvailableOggOpusTribesToHumanRecordedWavsAndKeepsMissingTribesValid()
        {
            string[] humanTribes = { "Bali", "Jawa", "Minang", "Papua", "Sunda" };
            foreach (string id in humanTribes)
            {
                var t = Resources.Load<TribeProfile>($"Tribes/Tribe_{id}");
                Assert.IsNotNull(t, $"Missing Tribe_{id}");
                Assert.IsNotNull(t.greetingClip, $"{id} greetingClip");
                Assert.AreEqual(16000, t.greetingClip.frequency, $"{id} greeting frequency");
                Assert.AreEqual(1, t.greetingClip.channels, $"{id} greeting channels");
                Assert.Greater(t.greetingClip.length, 0.4f, $"{id} greeting length");

                Assert.IsNotNull(t.passPraiseClip, $"{id} passPraiseClip");
                Assert.IsNotNull(t.failTeaseClip, $"{id} failTeaseClip");

                foreach (var p in t.challengePhrases)
                {
                    Assert.IsTrue(p.isHumanRecorded, $"{p.phraseId} should be marked isHumanRecorded");
                    Assert.IsNotNull(p.referenceVoiceClip, p.phraseId);
                    Assert.AreEqual(16000, p.referenceVoiceClip.frequency, p.phraseId);
                    Assert.AreEqual(1, p.referenceVoiceClip.channels, p.phraseId);
                    Assert.Greater(p.referenceVoiceClip.length, 0.4f, p.phraseId);
                    Assert.IsTrue(p.bakedProsody.IsValid, p.phraseId);
                }
            }

            var sunda = Resources.Load<TribeProfile>("Tribes/Tribe_Sunda");
            Assert.IsFalse(sunda.challengePhrases[4].targetPhrase.StartsWith(" "), "Sunda #5 leading space not fixed");
            var bali = Resources.Load<TribeProfile>("Tribes/Tribe_Bali");
            StringAssert.Contains("angine", bali.challengePhrases[3].targetPhrase, "Bali #4 angine typo not fixed");

            var batak = Resources.Load<TribeProfile>("Tribes/Tribe_Batak");
            Assert.IsNotNull(batak);
            foreach (var p in batak.challengePhrases)
            {
                Assert.IsFalse(p.isHumanRecorded, $"{p.phraseId} should remain [CONTOH AWAL] until Batak WAV is imported");
                Assert.IsNotNull(p.referenceVoiceClip, p.phraseId);
                Assert.IsTrue(p.bakedProsody.IsValid, p.phraseId);
            }

            Assert.IsTrue(HumanVoicePackImporter.HasValidWavHeader("Assets/Audio/Voices/Bali/Bali_greeting_human.wav"));
        }
    }
}
