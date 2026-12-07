using System.Collections.Generic;
using RPGWaifuPluzze.Core;
using UnityEngine;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Configures and swaps Isaiah costumes on a hero root.
    /// Instantiates Body + Hair + Facial + Weapon_A (no Weapon_B, per Prompt 45)
    /// and drives Animator on the body instance so Bip001 curves bind directly.
    /// </summary>
    public class IsaiahCostumeAssembler : IHeroAssembler
    {
        private const string BonePrefix = "Bip001";
        private const string WeaponSocketName = "Point_Hand_R";
        private const string WeaponFallbackBoneName = "Bip001 R Hand";
        private const string DefaultStateName = "Idle";

        public int CostumeCount => 4;

        public GameObject ApplyWornCostume(
            Transform heroRoot,
            GameObject currentHeroModel,
            RuntimeAnimatorController animatorController,
            GameObject facialPrefab,
            CostumeConfig[] costumes)
        {
            CostumesData costumesData = GameRoot.Instance != null && GameRoot.Instance.SaveData != null
                ? GameRoot.Instance.SaveData.costumes
                : null;
            int count = costumes != null && costumes.Length > 0 ? costumes.Length : CostumeCount;
            int wornIndex = HeroFormationService.GetWornCostumeIndex(costumesData, HeroIds.Isaiah, count);

            if (SwapCostume(
                heroRoot,
                currentHeroModel,
                wornIndex,
                animatorController,
                facialPrefab,
                costumes,
                out GameObject newModel))
            {
                return newModel;
            }

            return currentHeroModel;
        }

        public bool SwapCostume(
            Transform heroRoot,
            GameObject currentHeroModel,
            int costumeIndex,
            RuntimeAnimatorController animatorController,
            GameObject facialPrefab,
            CostumeConfig[] costumes,
            out GameObject newHeroModel)
        {
            newHeroModel = currentHeroModel;

            if (heroRoot == null)
            {
                Debug.LogError("[IsaiahCostumeAssembler] heroRoot is not assigned.");
                return false;
            }

            if (costumes == null || costumeIndex < 0 || costumeIndex >= costumes.Length || costumes[costumeIndex] == null)
            {
                Debug.LogError($"[IsaiahCostumeAssembler] Missing CostumeConfig at index {costumeIndex}.");
                return false;
            }

            CostumeConfig config = costumes[costumeIndex];
            if (config.bodyPrefab == null)
            {
                Debug.LogError($"[IsaiahCostumeAssembler] Missing bodyPrefab on '{config.name}'.");
                return false;
            }

            if (currentHeroModel != null)
            {
                DetachAndDestroy(currentHeroModel);
            }

            for (int i = heroRoot.childCount - 1; i >= 0; i--)
            {
                DetachAndDestroy(heroRoot.GetChild(i).gameObject);
            }

            // Disable any RebelClause root Animator so it cannot interfere with Isaiah's body Animator.
            Animator rootAnimator = heroRoot.GetComponent<Animator>();
            if (rootAnimator != null)
            {
                rootAnimator.runtimeAnimatorController = null;
                rootAnimator.enabled = false;
            }

            GameObject body = Object.Instantiate(config.bodyPrefab, heroRoot);
            body.name = config.bodyPrefab.name;
            body.transform.localPosition = Vector3.zero;

            if (config.hairPrefab != null)
            {
                GameObject hair = Object.Instantiate(config.hairPrefab, body.transform);
                hair.name = config.hairPrefab.name;
                hair.transform.localPosition = Vector3.zero;
                RemapToBody(hair, body.transform);
            }

            if (facialPrefab != null)
            {
                foreach (SkinnedMeshRenderer smr in body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (smr.transform.parent == body.transform && smr.name.Contains("Facial"))
                    {
                        smr.gameObject.SetActive(false);
                    }
                }

                GameObject facial = Object.Instantiate(facialPrefab, body.transform);
                facial.name = facialPrefab.name;
                facial.transform.localPosition = Vector3.zero;
                RemapToBody(facial, body.transform);
            }

            if (config.weaponPrefab != null)
            {
                Transform rightHandSocket = FindByName(body.transform, WeaponSocketName)
                    ?? FindByName(body.transform, WeaponFallbackBoneName);
                if (rightHandSocket != null)
                {
                    GameObject weaponA = Object.Instantiate(config.weaponPrefab, rightHandSocket);
                    weaponA.name = config.weaponPrefab.name;
                    weaponA.transform.localPosition = Vector3.zero;
                    weaponA.transform.localRotation = Quaternion.identity;
                }
                else
                {
                    Debug.LogError($"[IsaiahCostumeAssembler] Missing weapon socket '{WeaponSocketName}'/'{WeaponFallbackBoneName}'.");
                }
            }

            Animator bodyAnimator = body.GetComponent<Animator>();
            if (bodyAnimator == null)
            {
                bodyAnimator = body.AddComponent<Animator>();
            }

            bodyAnimator.avatar = null;
            bodyAnimator.applyRootMotion = false;
            bodyAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            bodyAnimator.speed = 1f;
            bodyAnimator.runtimeAnimatorController = animatorController;
            bodyAnimator.enabled = true;

            if (bodyAnimator.runtimeAnimatorController != null)
            {
                bodyAnimator.Rebind();
                bodyAnimator.Play(DefaultStateName, 0, 0f);
                bodyAnimator.Update(0f);
            }

            newHeroModel = body;
            return true;
        }

        private static void RemapToBody(GameObject part, Transform body)
        {
            Transform bodyBip = null;
            for (int i = 0; i < body.childCount; i++)
            {
                if (body.GetChild(i).name == BonePrefix)
                {
                    bodyBip = body.GetChild(i);
                    break;
                }
            }

            if (bodyBip == null)
            {
                Debug.LogError($"[IsaiahCostumeAssembler] Missing '{BonePrefix}' in body.");
                return;
            }

            var bones = new Dictionary<string, Transform>();
            foreach (Transform t in bodyBip.GetComponentsInChildren<Transform>(true))
            {
                if (!bones.ContainsKey(t.name))
                {
                    bones.Add(t.name, t);
                }
            }

            foreach (SkinnedMeshRenderer smr in part.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Transform[] oldBones = smr.bones;
                Transform[] newBones = new Transform[oldBones.Length];
                for (int i = 0; i < oldBones.Length; i++)
                {
                    Transform resolved = ResolveOrGraftBone(oldBones[i], bones);
                    if (resolved == null)
                    {
                        Debug.LogError($"[IsaiahCostumeAssembler] Missing bone '{(oldBones[i] != null ? oldBones[i].name : "null")}' for {part.name}/{smr.name}.");
                        return;
                    }
                    newBones[i] = resolved;
                }

                smr.bones = newBones;
                if (smr.rootBone != null)
                {
                    Transform root = ResolveOrGraftBone(smr.rootBone, bones);
                    if (root != null)
                    {
                        smr.rootBone = root;
                    }
                }
            }

            for (int i = part.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = part.transform.GetChild(i);
                if (child.name == BonePrefix)
                {
                    child.gameObject.SetActive(false);
                }
            }
        }

        private static Transform ResolveOrGraftBone(Transform oldBone, Dictionary<string, Transform> bodyBones)
        {
            if (oldBone == null)
            {
                return null;
            }

            if (bodyBones.TryGetValue(oldBone.name, out Transform existing))
            {
                return existing;
            }

            Transform graftRoot = oldBone;
            Transform parentInPart = oldBone.parent;
            Transform matchedBodyParent = null;
            while (parentInPart != null)
            {
                if (bodyBones.TryGetValue(parentInPart.name, out matchedBodyParent))
                {
                    break;
                }

                graftRoot = parentInPart;
                parentInPart = parentInPart.parent;
            }

            if (matchedBodyParent == null)
            {
                return null;
            }

            graftRoot.SetParent(matchedBodyParent, false);
            foreach (Transform t in graftRoot.GetComponentsInChildren<Transform>(true))
            {
                if (!bodyBones.ContainsKey(t.name))
                {
                    bodyBones.Add(t.name, t);
                }
            }

            return bodyBones.TryGetValue(oldBone.name, out Transform mapped) ? mapped : null;
        }

        private static Transform FindByName(Transform current, string targetName)
        {
            if (current == null || string.IsNullOrEmpty(targetName)) return null;
            if (current.name == targetName) return current;

            for (int i = 0; i < current.childCount; i++)
            {
                Transform found = FindByName(current.GetChild(i), targetName);
                if (found != null) return found;
            }

            return null;
        }

        private static void DetachAndDestroy(GameObject obj)
        {
            if (obj == null) return;
            obj.SetActive(false);
            obj.transform.SetParent(null, false);
            if (Application.isPlaying) Object.Destroy(obj);
            else Object.DestroyImmediate(obj);
        }
    }
}
