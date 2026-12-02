using System.Collections.Generic;
using UnityEngine;

namespace RPGWaifuPluzze.Unity
{
    public class RebelClauseAssembler : MonoBehaviour
    {
        internal const string BonePrefix = "Bip001";
        private const string DefaultWeaponBoneName = "Bip001 R Hand";

        public const int CostumeCount = 3;

        [SerializeField] private GameObject hairRoot;
        [SerializeField] private GameObject facialRoot;
        [SerializeField] private GameObject weaponRoot;
        [SerializeField] private string weaponBoneName = DefaultWeaponBoneName;
        [SerializeField] private Vector3 weaponLocalEulerOffset = new Vector3(5.18f, -11.38f, -0.52f);

        [Header("Optional Auto-Sync Worn Costume On Start (MainHall/Bag)")]
        [SerializeField] private bool syncWornCostumeOnStart;
        [SerializeField] private Transform syncHeroRoot;
        [SerializeField] private RuntimeAnimatorController syncAnimatorController;
        [SerializeField] private GameObject syncFacialPrefab;
        [SerializeField] private CostumeConfig[] syncCostumes;

        internal void ConfigureForSwap(GameObject hair, GameObject facial, GameObject weapon)
        {
            hairRoot = hair;
            facialRoot = facial;
            weaponRoot = weapon;
            syncWornCostumeOnStart = false;
        }

        private void Awake()
        {
            Assemble();
        }

        private void Start()
        {
            if (Application.isPlaying && syncWornCostumeOnStart && syncHeroRoot != null)
            {
                if (GameRoot.Instance == null || GameRoot.Instance.HeroFactory == null)
                {
                    Debug.LogError("[RebelClauseAssembler] GameRoot/HeroFactory is missing; worn costume was not applied.", this);
                    return;
                }
                GameRoot.Instance.HeroFactory.CreateWorn(HeroFactory.RebelClauseId, syncHeroRoot, gameObject, syncAnimatorController, syncFacialPrefab, syncCostumes);
            }
        }

        public static int GetWornCostumeIndex()
        {
            if (GameRoot.Instance != null && GameRoot.Instance.SaveData != null)
            {
                return Mathf.Clamp(GameRoot.Instance.SaveData.costumes.wornIndex, 0, CostumeCount - 1);
            }
            Debug.LogError("[RebelClauseAssembler] GameRoot/SaveData is missing; worn costume defaults to 0.");
            return 0;
        }

        public static void SaveWornCostumeIndex(int costumeIndex)
        {
            if (GameRoot.Instance == null || GameRoot.Instance.SaveData == null)
            {
                Debug.LogError("[RebelClauseAssembler] GameRoot/SaveData is missing; worn costume was not saved.");
                return;
            }
            GameRoot.Instance.SaveData.costumes.wornIndex = Mathf.Clamp(costumeIndex, 0, CostumeCount - 1);
            if (GameRoot.Instance.AutoSaveRunner != null)
            {
                GameRoot.Instance.AutoSaveRunner.SaveNow();
            }
        }

        public void Assemble()
        {
            Dictionary<string, Transform> bodyBones = CollectBodyBones();
            Transform bodyRootBone = FindBodyRootBone(bodyBones);

            if (bodyRootBone == null)
            {
                Debug.LogError($"[RebelClauseAssembler] Missing root bone '{BonePrefix}' in Body hierarchy.", this);
                return;
            }

            if (hairRoot != null)
            {
                RemapPart(hairRoot, "Hair", bodyBones, bodyRootBone);
            }
            else
            {
                Debug.LogError("[RebelClauseAssembler] hairRoot is not assigned.", this);
            }

            if (facialRoot != null)
            {
                RemapPart(facialRoot, "Facial", bodyBones, bodyRootBone);
            }
            else
            {
                Debug.LogError("[RebelClauseAssembler] facialRoot is not assigned.", this);
            }

            AttachWeapon(bodyBones);
        }

        private Dictionary<string, Transform> CollectBodyBones()
        {
            var bones = new Dictionary<string, Transform>();
            Transform bipRoot = FindBodyBipRoot(transform);
            if (bipRoot != null)
            {
                CollectSubtree(bipRoot, bones);
            }

            return bones;
        }

        private Transform FindBodyBipRoot(Transform current)
        {
            if (IsAttachmentRoot(current))
            {
                return null;
            }

            if (current.name == BonePrefix)
            {
                return current;
            }

            for (int i = 0; i < current.childCount; i++)
            {
                Transform found = FindBodyBipRoot(current.GetChild(i));
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        private void CollectSubtree(Transform current, Dictionary<string, Transform> bones)
        {
            if (IsAttachmentRoot(current))
            {
                return;
            }

            if (!bones.ContainsKey(current.name))
            {
                bones.Add(current.name, current);
            }

            for (int i = 0; i < current.childCount; i++)
            {
                CollectSubtree(current.GetChild(i), bones);
            }
        }

        private bool IsAttachmentRoot(Transform candidate)
        {
            return (hairRoot != null && candidate == hairRoot.transform)
                || (facialRoot != null && candidate == facialRoot.transform)
                || (weaponRoot != null && candidate == weaponRoot.transform);
        }

        private Transform FindBodyRootBone(Dictionary<string, Transform> bodyBones)
        {
            if (bodyBones.TryGetValue(BonePrefix, out Transform bipRoot))
            {
                return bipRoot;
            }

            var renderers = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                SkinnedMeshRenderer smr = renderers[i];
                if (IsUnderAttachment(smr.transform))
                {
                    continue;
                }

                if (smr.rootBone != null)
                {
                    return smr.rootBone;
                }
            }

            return null;
        }

        private bool IsUnderAttachment(Transform candidate)
        {
            return (hairRoot != null && candidate.IsChildOf(hairRoot.transform))
                || (facialRoot != null && candidate.IsChildOf(facialRoot.transform))
                || (weaponRoot != null && candidate.IsChildOf(weaponRoot.transform));
        }

        private void RemapPart(
            GameObject partRoot,
            string partLabel,
            Dictionary<string, Transform> bodyBones,
            Transform bodyRootBone)
        {
            SkinnedMeshRenderer[] renderers = partRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (renderers.Length == 0)
            {
                Debug.LogError($"[RebelClauseAssembler] No SkinnedMeshRenderer found in '{partLabel}' ({partRoot.name}).", this);
                return;
            }

            for (int r = 0; r < renderers.Length; r++)
            {
                SkinnedMeshRenderer smr = renderers[r];
                Transform[] oldBones = smr.bones;
                Transform[] newBones = new Transform[oldBones.Length];
                bool hasMissingBone = false;

                for (int i = 0; i < oldBones.Length; i++)
                {
                    Transform oldBone = oldBones[i];
                    if (oldBone == null)
                    {
                        Debug.LogError($"[RebelClauseAssembler] Null bone reference at index {i} in '{partLabel}' ({smr.name}). Stopping remap for this part.", this);
                        hasMissingBone = true;
                        break;
                    }

                    if (!bodyBones.TryGetValue(oldBone.name, out Transform matchedBone))
                    {
                        Debug.LogError($"[RebelClauseAssembler] Missing bone '{oldBone.name}' in Body hierarchy for '{partLabel}' ({smr.name}). Stopping remap for this part.", this);
                        hasMissingBone = true;
                        break;
                    }

                    newBones[i] = matchedBone;
                }

                if (hasMissingBone)
                {
                    return;
                }

                smr.bones = newBones;
                smr.rootBone = bodyRootBone;
            }
        }

        private void AttachWeapon(Dictionary<string, Transform> bodyBones)
        {
            if (weaponRoot == null)
            {
                Debug.LogError("[RebelClauseAssembler] weaponRoot is not assigned.", this);
                return;
            }

            if (!bodyBones.TryGetValue(weaponBoneName, out Transform handBone))
            {
                Debug.LogError($"[RebelClauseAssembler] Missing weapon bone '{weaponBoneName}' in Body hierarchy. Stopping weapon attach.", this);
                return;
            }

            weaponRoot.transform.SetParent(handBone, false);
            weaponRoot.transform.localPosition = Vector3.zero;
            weaponRoot.transform.localRotation = Quaternion.Euler(weaponLocalEulerOffset);
        }
    }
}
