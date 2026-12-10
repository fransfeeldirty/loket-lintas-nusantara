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
    }
}
