using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace MFPS.Addon.ClassCustomization
{
    public class bl_SoldierPreview : MonoBehaviour
    {
        public Transform soldierReference;
        public Animator playerAnimator;
        public RuntimeAnimatorController playerController;
        public bl_RemoteWeapons remoteWeapons;

        public bl_PlayerNetworkBase tempPlayer;
        public List<bl_SoldierPreviewWeapons> weapons = new List<bl_SoldierPreviewWeapons>();
        public bl_SoldierPreviewWeapons ActiveWeapon { get; set; }


        /// <summary>
        /// 
        /// </summary>
        private void Awake()
        {
            playerAnimator.SetInteger("UpperState", 0);
        }

        /// <summary>
        /// 
        /// </summary>
        public void ShowWeapon(int gunID)
        {
            weapons.ForEach(x => x.gameObject.SetActive(false));
            if (weapons.Exists(x => x.GunID == gunID))
            {
                weapons.Find(x => x.GunID == gunID).gameObject.SetActive(true);
            }
            else
            {
                if (remoteWeapons != null)
                {
                    bl_NetworkGun weapon = remoteWeapons.GetWeapon(gunID, playerAnimator.avatar);
                    if (weapon != null)
                    {
                        weapon.gameObject.SetActive(false);
                        var previewWeapon = SetupWeapon(weapon);
                        previewWeapon.gameObject.SetActive(true);
                    }
                }
                else
                {
                    Debug.LogWarning($"The weapon '{gunID}' has not been set up in the preview player, check the Class Customizer documentation > Soldier Model.");
                }
            }
        }

        /// <summary>
        /// 
        /// </summary>
        public void SetActiveWeapon(bl_SoldierPreviewWeapons weapon)
        {
            playerAnimator.SetInteger("GunType", (int)weapon.gunType);
            playerAnimator.Play("Switch", 0, 0.2f);
            ActiveWeapon = weapon;
        }

        [ContextMenu("Integrate")]
        public void IntegratePlayer()
        {
            if (tempPlayer == null) return;

            if (soldierReference != null) DestroyImmediate(soldierReference.gameObject);
            weapons = new List<bl_SoldierPreviewWeapons>();

            var newPlayer = Instantiate(tempPlayer.gameObject) as GameObject;

            soldierReference = newPlayer.transform;
            soldierReference.parent = transform;
            soldierReference.localPosition = Vector3.zero;
            soldierReference.localEulerAngles = Vector3.zero;

            soldierReference = newPlayer.GetComponent<bl_PlayerSettings>().RemoteObjects.transform;
            soldierReference.parent = transform;
            playerAnimator = soldierReference.GetComponentInChildren<Animator>();
            playerAnimator.runtimeAnimatorController = playerController;
            var spa = playerAnimator.gameObject.AddComponent<bl_SoldierPreviewAnimation>();
#if UNITY_EDITOR
            EditorUtility.SetDirty(spa);
            EditorUtility.SetDirty(playerAnimator.gameObject);
            EditorUtility.SetDirty(playerAnimator);
#endif
            FetchNetworkWeapons(soldierReference);

            var cj = soldierReference.GetComponentsInChildren<CharacterJoint>(true);
            for (int i = 0; i < cj.Length; i++)
                DestroyImmediate(cj[i]);

            var rig = soldierReference.GetComponentsInChildren<Rigidbody>(true);
            for (int i = 0; i < rig.Length; i++)
                DestroyImmediate(rig[i]);

            var monos = soldierReference.GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = 0; i < monos.Length; i++)
            {
                if (monos[i] is bl_SoldierPreviewWeapons || monos[i] is bl_SoldierPreview || monos[i] is bl_SoldierPreviewAnimation) continue;
#if CUSTOMIZER
                if (monos[i] is bl_CustomizerWeapon) continue;
#endif
                DestroyImmediate(monos[i]);
            }
#if UNITY_EDITOR
            EditorUtility.SetDirty(soldierReference);
#endif
            DestroyImmediate(newPlayer);
        }

        public void FetchNetworkWeapons(Transform root)
        {
            var all = root.GetComponentsInChildren<bl_NetworkGun>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].LocalGun == null) continue;

                SetupWeapon(all[i]);
            }
        }

        private bl_SoldierPreviewWeapons SetupWeapon(bl_NetworkGun weapon)
        {
            var w = weapon.gameObject.AddComponent<bl_SoldierPreviewWeapons>();
            w.GunID = weapon.LocalGun.GunID;
            w.gunType = bl_GameData.Instance.GetWeapon(weapon.LocalGun.GunID).Type;
            w.leftHandIK = weapon.LeftHandPosition;
            weapons.Add(w);
            DestroyImmediate(weapon);

#if UNITY_EDITOR
            if (!Application.isPlaying) EditorUtility.SetDirty(w);
#endif
            return w;
        }

        private static bl_SoldierPreview _instance;
        public static bl_SoldierPreview Instance
        {
            get
            {
                if (_instance == null) { _instance = FindAnyObjectByType<bl_SoldierPreview>(); }
                return _instance;
            }
        }
    }
}