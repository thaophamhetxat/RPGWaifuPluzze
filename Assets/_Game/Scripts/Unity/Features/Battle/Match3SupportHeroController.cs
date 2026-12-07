using RPGWaifuPluzze.Core;
using UnityEngine;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Hero phu Isaiah trong man Match-3 (Prompt 45, Thao chot 2026-12-04 22:10).
    /// Dung o cho hero phu sau-trai arena, tu dung model Vari05 luc chay (Body + Hair + Facial + Weapon_A),
    /// dung tu the chien dau (Astand) khi vao tran. Dung yen: boss khong danh, khong tu danh thuong.
    /// Skill 1 tu kich hoat do Match3BoardController goi PlaySkillCast() (khong bam, khong ton luot/tai nguyen).
    /// HeroFactory/RebelClauseAssembler chi ho tro RebelClause nen Isaiah duoc setup truc tiep o day.
    /// </summary>
    public class Match3SupportHeroController : MonoBehaviour
    {
        private const string BonePrefix = "Bip001";

        [Header("Config")]
        public HeroConfig supportHeroConfig;
        public CostumeConfig defaultCostume;

        [Header("Model (Vari05)")]
        public GameObject bodyPrefab;
        public GameObject hairPrefab;
        public GameObject facialPrefab;
        public GameObject weaponAPrefab;
        // Weapon_B KHONG gan: khong phai do cam tay trai (mesh skinned co xuong rieng Point_Com/Point_Sheath/Point_Weapon
        // + bo clip rieng Hero_Isaiah_Weapon@...); dat thu o goc nhan vat thi treo lo lung duoi chan -> cho Thao chot cach gan.
        // Rig Generic khong co Avatar (FBX import NoAvatar) -> Animator bind clip theo duong dan transform.
        public RuntimeAnimatorController animatorController;

        [Header("Weapon")]
        // Weapon_A gan vao socket tay phai (giong RebelClauseAssembler: Point_Hand_R, khong co thi Bip001 R Hand).
        public string weaponASocketName = "Point_Hand_R";
        public string weaponAFallbackBoneName = "Bip001 R Hand";

        [Header("Animation")]
        public string battleStanceStateName = "Astand";
        public string skillCastStateName = "Skill1";
        public string normalAttackStateName = "Attack1";
        public string normalAttackClipName = "Hero_Isaiah@Attack1_Attack1";

        private Animator _animator;
        private Transform _rightHandSocket;
        private GameObject _currentModel;

        public Animator BodyAnimator => _animator;
        public Transform WeaponAInstance { get; private set; }
        public bool IsSpawned { get; private set; }

        private void Start()
        {
            TrySpawnIfInFormation();
        }

        public bool TrySpawnIfInFormation()
        {
            string expectedHeroId = supportHeroConfig != null && !string.IsNullOrEmpty(supportHeroConfig.heroId)
                ? supportHeroConfig.heroId
                : HeroIds.Isaiah;

            PlayerSaveData save = GameRoot.Instance != null ? GameRoot.Instance.SaveData : null;
            string slot2HeroId = save != null ? HeroFormationService.GetSlotHeroId(save.heroes, 1) : null;
            if (!string.Equals(slot2HeroId, expectedHeroId, System.StringComparison.Ordinal))
            {
                ClearSpawnedModel();
                IsSpawned = false;
                gameObject.SetActive(false);
                return false;
            }

            if (IsSpawned && _currentModel != null)
            {
                gameObject.SetActive(true);
                return true;
            }

            gameObject.SetActive(true);
            ClearSpawnedModel();

            if (GameRoot.Instance != null && GameRoot.Instance.HeroFactory != null && defaultCostume != null)
            {
                _currentModel = GameRoot.Instance.HeroFactory.CreateWorn(
                    expectedHeroId,
                    transform,
                    null,
                    animatorController,
                    facialPrefab,
                    new[] { defaultCostume });

                if (_currentModel == null)
                {
                    IsSpawned = false;
                    return false;
                }

                _rightHandSocket = FindByName(_currentModel.transform, weaponASocketName)
                    ?? FindByName(_currentModel.transform, weaponAFallbackBoneName);
                if (weaponAPrefab != null && _rightHandSocket != null)
                {
                    WeaponAInstance = FindByName(_rightHandSocket, weaponAPrefab.name);
                }

                _animator = _currentModel.GetComponent<Animator>();
                if (_animator != null && _animator.runtimeAnimatorController != null)
                {
                    _animator.Play(battleStanceStateName, 0, 0f);
                    _animator.Update(0f);
                }

                IsSpawned = true;
                return true;
            }

            if (bodyPrefab == null || animatorController == null)
            {
                Debug.LogError("[Match3SupportHero] bodyPrefab/animatorController is not assigned.", this);
                IsSpawned = false;
                return false;
            }

            GameObject body = Instantiate(bodyPrefab, transform);
            body.name = bodyPrefab.name;
            ResetLocal(body.transform);
            _currentModel = body;

            if (hairPrefab != null)
            {
                GameObject hair = Instantiate(hairPrefab, body.transform);
                hair.name = hairPrefab.name;
                ResetLocal(hair.transform);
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

                GameObject facial = Instantiate(facialPrefab, body.transform);
                facial.name = facialPrefab.name;
                ResetLocal(facial.transform);
                RemapToBody(facial, body.transform);
            }

            _rightHandSocket = FindByName(body.transform, weaponASocketName) ?? FindByName(body.transform, weaponAFallbackBoneName);

            if (weaponAPrefab != null)
            {
                if (_rightHandSocket != null)
                {
                    GameObject weaponA = Instantiate(weaponAPrefab, _rightHandSocket);
                    weaponA.name = weaponAPrefab.name;
                    weaponA.transform.localPosition = Vector3.zero;
                    weaponA.transform.localRotation = Quaternion.identity;
                    WeaponAInstance = weaponA.transform;
                }
                else
                {
                    Debug.LogError($"[Match3SupportHero] Missing weapon socket '{weaponASocketName}'/'{weaponAFallbackBoneName}'.", this);
                }
            }

            _animator = body.GetComponent<Animator>();
            if (_animator == null)
            {
                _animator = body.AddComponent<Animator>();
            }

            _animator.applyRootMotion = false;
            _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            _animator.runtimeAnimatorController = animatorController;
            _animator.Rebind();
            // Vao tran dung tu the chien dau (khong phai Idle).
            _animator.Play(battleStanceStateName, 0, 0f);
            IsSpawned = true;
            return true;
        }

        private void ClearSpawnedModel()
        {
            WeaponAInstance = null;
            _rightHandSocket = null;
            _animator = null;
            if (_currentModel != null)
            {
                _currentModel.transform.SetParent(null, false);
                if (Application.isPlaying) Destroy(_currentModel);
                else DestroyImmediate(_currentModel);
                _currentModel = null;
            }
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                child.SetParent(null, false);
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }
        }

        /// <summary>Isaiah dien hoat anh Skill 1 khi skill tu kich hoat (xong quay lai Astand qua transition trong Isaiah.controller).</summary>
        public void PlaySkillCast()
        {
            if (_animator != null && _animator.runtimeAnimatorController != null)
            {
                _animator.Play(skillCastStateName, 0, 0f);
            }
        }

        public void PlayBattleStance()
        {
            PlayStateImmediate(battleStanceStateName);
        }

        public void PlayNormalAttack()
        {
            PlayStateImmediate(normalAttackStateName);
        }

        public Vector3 GetAttackProjectileOrigin()
        {
            return _rightHandSocket != null
                ? _rightHandSocket.position
                : transform.position + new Vector3(-0.35f, 1.15f, 0.25f);
        }

        public float ResolveNormalAttackClipLength()
        {
            if (_animator == null || _animator.runtimeAnimatorController == null)
            {
                return 0f;
            }

            AnimationClip[] clips = _animator.runtimeAnimatorController.animationClips;
            for (int i = 0; i < clips.Length; i++)
            {
                if (clips[i] != null && clips[i].name == normalAttackClipName)
                {
                    return clips[i].length;
                }
            }

            return 0f;
        }

        private void PlayStateImmediate(string stateName)
        {
            if (_animator != null && _animator.runtimeAnimatorController != null && !string.IsNullOrEmpty(stateName))
            {
                _animator.Play(stateName, 0, 0f);
                _animator.Update(0f);
            }
        }

        // Giu nguyen xoay/scale goc cua prefab FBX (chuyen truc), chi dua ve goc toa do cua cha.
        private static void ResetLocal(Transform t)
        {
            t.localPosition = Vector3.zero;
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
                Debug.LogError($"[Match3SupportHero] Missing '{BonePrefix}' in body.");
                return;
            }

            var bones = new System.Collections.Generic.Dictionary<string, Transform>();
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
                    if (oldBones[i] == null || !bones.TryGetValue(oldBones[i].name, out newBones[i]))
                    {
                        Debug.LogError($"[Match3SupportHero] Missing bone '{(oldBones[i] != null ? oldBones[i].name : "null")}' for {part.name}/{smr.name}.");
                        return;
                    }
                }

                smr.bones = newBones;
                if (smr.rootBone != null && bones.TryGetValue(smr.rootBone.name, out Transform root))
                {
                    smr.rootBone = root;
                }
            }

            // Xuong rieng cua part khong con dung -> an de khong thua transform chay theo.
            for (int i = part.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = part.transform.GetChild(i);
                if (child.name == BonePrefix)
                {
                    child.gameObject.SetActive(false);
                }
            }
        }

        private static Transform FindByName(Transform current, string targetName)
        {
            if (string.IsNullOrEmpty(targetName))
            {
                return null;
            }

            if (current.name == targetName)
            {
                return current;
            }

            for (int i = 0; i < current.childCount; i++)
            {
                Transform found = FindByName(current.GetChild(i), targetName);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }
    }
}
