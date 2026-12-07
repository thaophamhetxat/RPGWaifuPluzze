using UnityEngine;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Configures and swaps Rebel Clause costumes on a pre-placed hero root.
    /// </summary>
    public class RebelClauseCostumeAssembler : IHeroAssembler
    {
        private const string ExpectedAnimRootName = "Hero_Clause_Traitor_Vari05_Body";

        public int CostumeCount => RebelClauseAssembler.CostumeCount;

        /// <summary>
        /// Reads the persisted worn costume from the save and applies it to heroRoot.
        /// If costume 0 (Vari05) is already active, normalizes the hierarchy and binds the stable Animator on heroRoot.
        /// </summary>
        public GameObject ApplyWornCostume(
            Transform heroRoot,
            GameObject currentHeroModel,
            RuntimeAnimatorController animatorController,
            GameObject facialPrefab,
            CostumeConfig[] costumes)
        {
            int wornIndex = RebelClauseAssembler.GetWornCostumeIndex();
            if (Application.isPlaying && wornIndex == 0 && IsRebelClauseModel(currentHeroModel))
            {
                GameObject normalized = NormalizeModelForHeroRoot(heroRoot, currentHeroModel);
                BindHeroRootAnimator(heroRoot, animatorController);
                return normalized;
            }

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

        /// <summary>
        /// Shared costume swap for HeroCostume, Hero, MainHall, and Bag scenes.
        /// Keeps a single stable Animator on heroRoot and normalizes the swapped model hierarchy
        /// so Generic Idle clip curves (Hero_Clause_Traitor_Vari05_Body/Bip001/...) bind on every costume.
        /// </summary>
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
            ExtractCostumePrefabs(costumes, out GameObject[] bodies, out GameObject[] weapons, out GameObject[] hairs);

            if (heroRoot == null)
            {
                Debug.LogError("[RebelClauseAssembler] heroRoot is not assigned.");
                return false;
            }

            if (bodies == null || costumeIndex < 0 || costumeIndex >= bodies.Length || bodies[costumeIndex] == null)
            {
                Debug.LogError($"[RebelClauseAssembler] Missing bodyPrefab for costume index {costumeIndex}.");
                return false;
            }

            if (weapons == null || costumeIndex >= weapons.Length || weapons[costumeIndex] == null)
            {
                Debug.LogError($"[RebelClauseAssembler] Missing weaponPrefab for costume index {costumeIndex}.");
                return false;
            }

            if (hairs == null || costumeIndex >= hairs.Length || hairs[costumeIndex] == null)
            {
                Debug.LogError($"[RebelClauseAssembler] Missing hairPrefab for costume index {costumeIndex}.");
                return false;
            }

            if (facialPrefab == null)
            {
                Debug.LogError("[RebelClauseAssembler] facialPrefab is not assigned.");
                return false;
            }

            // Detach & destroy previous model immediately from heroRoot so Animator.Rebind() never binds to a dying child.
            if (currentHeroModel != null)
            {
                DetachAndDestroy(currentHeroModel);
            }

            for (int i = heroRoot.childCount - 1; i >= 0; i--)
            {
                DetachAndDestroy(heroRoot.GetChild(i).gameObject);
            }

            // Instantiate inactive so RebelClauseAssembler.Awake() runs only after attachment fields are assigned.
            bool rootWasActive = heroRoot.gameObject.activeSelf;
            heroRoot.gameObject.SetActive(false);

            GameObject bodyInstance = Object.Instantiate(bodies[costumeIndex], heroRoot);
            bodyInstance.name = bodies[costumeIndex].name;
            bodyInstance.SetActive(false);
            bodyInstance.transform.localPosition = Vector3.zero;
            bodyInstance.transform.localRotation = Quaternion.identity;
            bodyInstance.transform.localScale = Vector3.one;

            heroRoot.gameObject.SetActive(rootWasActive);

            GameObject hairInstance = Object.Instantiate(hairs[costumeIndex], bodyInstance.transform);
            hairInstance.name = hairs[costumeIndex].name;
            hairInstance.transform.localPosition = Vector3.zero;
            hairInstance.transform.localRotation = Quaternion.identity;
            hairInstance.transform.localScale = Vector3.one;

            GameObject facialInstance = Object.Instantiate(facialPrefab, bodyInstance.transform);
            facialInstance.name = facialPrefab.name;
            facialInstance.transform.localPosition = Vector3.zero;
            facialInstance.transform.localRotation = Quaternion.identity;
            facialInstance.transform.localScale = Vector3.one;

            GameObject weaponInstance = Object.Instantiate(weapons[costumeIndex], bodyInstance.transform);
            weaponInstance.name = weapons[costumeIndex].name;
            weaponInstance.transform.localPosition = Vector3.zero;
            weaponInstance.transform.localRotation = Quaternion.identity;
            weaponInstance.transform.localScale = Vector3.one;

            // Attach and configure RebelClauseAssembler (reusing B06 remap logic without modifying it)
            RebelClauseAssembler assembler = bodyInstance.GetComponent<RebelClauseAssembler>();
            if (assembler == null)
            {
                assembler = bodyInstance.AddComponent<RebelClauseAssembler>();
            }
            assembler.ConfigureForSwap(hairInstance, facialInstance, weaponInstance);

            // Activate -> triggers RebelClauseAssembler.Awake() -> Assemble()
            bodyInstance.SetActive(true);
            if (!Application.isPlaying)
            {
                assembler.Assemble();
            }

            // Normalize hierarchy under heroRoot and bind the single stable Animator on heroRoot.
            newHeroModel = NormalizeModelForHeroRoot(heroRoot, bodyInstance);
            BindHeroRootAnimator(heroRoot, animatorController);
            return true;
        }

        private void ExtractCostumePrefabs(CostumeConfig[] costumes, out GameObject[] bodies, out GameObject[] weapons, out GameObject[] hairs)
        {
            int count = costumes != null ? costumes.Length : 0;
            bodies = new GameObject[count];
            weapons = new GameObject[count];
            hairs = new GameObject[count];
            for (int i = 0; i < count; i++)
            {
                if (costumes[i] == null) continue;
                bodies[i] = costumes[i].bodyPrefab;
                weapons[i] = costumes[i].weaponPrefab;
                hairs[i] = costumes[i].hairPrefab;
            }
        }

        private static GameObject NormalizeModelForHeroRoot(Transform heroRoot, GameObject bodyInstance)
        {
            if (heroRoot == null || bodyInstance == null)
            {
                return bodyInstance;
            }

            // Remove any nested Animator on bodyInstance or its children so only heroRoot's Animator drives the rig.
            Animator[] childAnimators = bodyInstance.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < childAnimators.Length; i++)
            {
                if (childAnimators[i] != null && childAnimators[i].transform != heroRoot)
                {
                    childAnimators[i].enabled = false;
                    if (Application.isPlaying) Object.Destroy(childAnimators[i]);
                    else Object.DestroyImmediate(childAnimators[i]);
                }
            }

            Transform bipRoot = FindTransformByName(bodyInstance.transform, RebelClauseAssembler.BonePrefix);
            if (bipRoot == null)
            {
                bodyInstance.name = ExpectedAnimRootName;
                return bodyInstance;
            }

            Transform bipParent = bipRoot.parent;
            if (bipParent == bodyInstance.transform)
            {
                // Cos20Advance / Cos21Ash: Bip001 is a direct child of bodyInstance -> rename bodyInstance to ExpectedAnimRootName.
                bodyInstance.name = ExpectedAnimRootName;
                return bodyInstance;
            }

            // Vari05: Bip001 is under an inner wrapper child (Hero_Clause_Traitor_Vari05_Body).
            // Reparent sibling attachments (Hair, Facial) under bipParent, promote bipParent directly under heroRoot,
            // and destroy the empty outer wrapper so path from heroRoot is always ExpectedAnimRootName/Bip001/...
            for (int i = bodyInstance.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = bodyInstance.transform.GetChild(i);
                if (child == bipParent)
                {
                    continue;
                }

                child.SetParent(bipParent, true);
            }

            bipParent.SetParent(heroRoot, true);
            bipParent.name = ExpectedAnimRootName;
            DetachAndDestroy(bodyInstance);
            return bipParent.gameObject;
        }

        private static void BindHeroRootAnimator(Transform heroRoot, RuntimeAnimatorController animatorController)
        {
            if (heroRoot == null)
            {
                return;
            }

            Animator animator = heroRoot.GetComponent<Animator>();
            if (animator == null)
            {
                animator = heroRoot.gameObject.AddComponent<Animator>();
            }

            animator.avatar = null;
            animator.runtimeAnimatorController = animatorController;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.speed = 1f;
            animator.enabled = true;

            if (animator.runtimeAnimatorController != null)
            {
                animator.Rebind();
                animator.Play("Idle", 0, 0f);
                animator.Update(0f);
            }
        }

        private static Transform FindTransformByName(Transform root, string targetName)
        {
            if (root == null) return null;
            if (root.name == targetName) return root;

            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindTransformByName(root.GetChild(i), targetName);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        private static bool IsRebelClauseModel(GameObject model)
        {
            return model != null && model.name.Contains("Clause");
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
