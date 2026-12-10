using System.IO;
using LoketNusantara.Core;
using LoketNusantara.Editor;
using NUnit.Framework;
using UnityEditor;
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
                    Assert.IsFalse(p.isHumanRecorded, p.phraseId);
                    Assert.IsTrue(p.bakedProsody.IsValid, p.phraseId);
                    Assert.Greater(p.bakedProsody.normalizedPitch.Length, 10, p.phraseId);
                    Assert.IsFalse(p.targetPhrase.Contains('\u2014') || p.targetPhrase.Contains('\u2013'));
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
    }
}
