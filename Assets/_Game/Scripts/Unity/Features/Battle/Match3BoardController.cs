using System.Collections;
using System.Collections.Generic;
using RPGWaifuPluzze.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Loai gem tren ban Match-3 (Thao chot 2026-12-04: 5 loai, moi loai 1 hieu ung khi an).
    /// </summary>
    public enum GemType
    {
        Attack = 0,  // Do        (gem_red_sword)     — gay sat thuong theo % Atk
        Defense = 1, // Tim       (gem_purple_lotus)  — +Def tam thoi
        Rage = 2,    // Cam       (gem_orange_flame)  — +No
        Mana = 3,    // Xanh duong (gem_blue_drop)    — +Mana
        Heal = 4     // Xanh la   (gem_green_leaf)    — hoi HP
    }

    /// <summary>
    /// Chu luot hien tai (Thao chot 2026-12-04 08:18: Hero turn 1, Boss turn 2, xoay vong).
    /// </summary>
    public enum TurnOwner
    {
        Hero = 0,
        Boss = 1
    }

    /// <summary>
    /// Loai gem dac biet (Thao chot 2026-12-04 08:18: match 5 vien -> A, match 6+ vien -> B).
    /// Vien dac biet giu nguyen GemType cua no de tinh hieu ung theo loai + B chon loai.
    /// </summary>
    public enum SpecialKind
    {
        None = 0,
        A = 1, // Match 5 -> no 3x3 khi match-3 cung loai; A+A -> 4x4; A+A+A -> 5x5
        B = 2  // Match 6+ -> keo sang vien thuong clear het loai thuong do; B+B -> ca san; B+A -> bien roi no 3x3
    }

    /// <summary>
    /// Logic ban Match-3 7x7 (Prompt 40..46):
    /// doi/keo vien, match ngang/doc 3+, gem dac biet A/B (tao tu match 5/6+, kich hoat, ket hop, no day chuyen theo lop),
    /// ap hieu ung theo loai gem, roi/cascade, luot xoay vong hero &lt;-&gt; boss, bonus turn khi match &gt;3 vien, boss phan don, thang/thua.
    /// Gem dung anh that 256x256 qua serialized field (Prompt 46: 5 vien thuong + 5 vien A _special + 1 vien B cau vong chung).
    /// Gem sinh luc chay lam con cua BoardFrame (khong luu vao scene).
    /// </summary>
    public class Match3BoardController : MonoBehaviour
    {
        public const int GemTypeCount = 5;
        public const int BoardSize = 7;              // Ban 7x7 (bo cuc da chot 2026-12-02)
        public const float heroTurnSeconds = 10f;    // Luat Prompt 88 — Thao chot 10 giay / luot
        private const float TurnTimerWarningThresholdSeconds = 3f;
        private const float TimeoutBannerDurationSeconds = 1.0f;
        public const int MatchLengthForSpecialA = 5; // Thao chot 2026-12-04 08:18: match 5 vien -> vien A
        public const int MatchLengthForSpecialB = 6; // Thao chot 2026-12-04 08:18: match 6+ vien -> vien B
        private const float CellSize = 144f;         // O 144px (Prompt 44: board 1080x1080 full vien, luoi 7x7 trong khung)
        private const int GemDiameter = 138;         // Gem O138 can giua o (Prompt 44)
        private const int SelectionRingSize = 140;   // Vong chon O140 (Prompt 44)
        private const float GridInset = 36f;         // Luoi gem lui vao trong khung BoardFrame = spriteBorder 36 cua minimap_square_frame (Prompt 44)
        private const int MinMatchLength = 3;
        private const int MaxCascadePasses = 64;     // Chan vong lap vo han khi cascade
        private const int MaxBoardGenerateAttempts = 64;
        private const string HeroStanceStateName = "Astand";
        private const string HeroRunStateName = "Run";
        private const string HeroSkill1StateName = "Skill1";
        private const string HeroSkill2StateName = "Skill2";
        private const string HeroSkill3StateName = "Skill3";
        private const string HeroSkill3SlamStateName = "Skill3_Slam";
        public const string HeroSkill1ClipName = "Hero_Clause_Traitor@Skill1_Skill1";
        public const string HeroSkill2ClipName = "Hero_Clause_Traitor@Skill2_Skill2";
        public const string HeroSkill3RainClipName = "Hero_Clause_Traitor@Skill3_Skill3-1";
        public const string HeroSkill3SlamClipName = "Hero_Clause_Traitor@Skill3_Skill3-3";
        public const string TrongKichSkillId = "trong_kich";
        public const string KhongKhoanNhuongSkillId = "khong_khoan_nhuong";
        public const string DonQuyetDinhSkillId = "don_quyet_dinh";
        public const string SucManhGaiaSkillId = "suc_manh_gaia";
        public const string HoTheSkillId = "ho_the";
        private static readonly int BaseColorPropertyId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorPropertyId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorPropertyId = Shader.PropertyToID("_EmissionColor");
        public const int HeroNormalAttackSlashCount = 3;
        private static readonly string[] HeroAttackStateNames = { "Attack1_1", "Attack1_2", "Attack1_3" };
        private static readonly string[] HeroAttackClipNames =
        {
            "Hero_Clause_Traitor@Attack1_Attack1-1",
            "Hero_Clause_Traitor@Attack1_Attack1-2",
            "Hero_Clause_Traitor@Attack1_Attack1-3"
        };
        private const float FocusGemScale = 1.06f;   // Phong to nhe 6% (trong nguong 5-8%) khi gem duoc focus (Prompt 49)
        private const float FocusRingStrokePx = 4f;  // Vien tron manh mau vang nhat quanh gem (Prompt 49)
        private const int FocusArrowSize = 36;       // Kich thuoc mui ten chi huong dat ngoai mep gem (Prompt 49)
        private static readonly float FocusArrowOffset = GemDiameter * 0.5f * FocusGemScale + 10f;

        /// <summary>Mo ta 1 chuyen dong roi theo cot (dung cho animation runtime va test EditMode).</summary>
        public struct GemFallMove
        {
            public int Col;
            public int FromRow; // Am (-1, -2, ...) voi vien moi sinh phia tren board
            public int ToRow;
            public bool IsNew;

            public int DropCells => ToRow - FromRow;
        }

        /// <summary>Trang thai noi suy 1 vien gem dang roi tren UI.</summary>
        public struct ActiveGemFall
        {
            public RectTransform Rect;
            public Vector2 StartPos;
            public Vector2 EndPos;
            public float Duration;
        }

        /// <summary>Thong tin 1 nhom match thuong bi xoa.</summary>
        public struct NormalGroupClear
        {
            public GemType Type;
            public int ClearedCount;

            public NormalGroupClear(GemType type, int clearedCount)
            {
                Type = type;
                ClearedCount = clearedCount;
            }
        }

        /// <summary>Ket qua xu ly 1 buoc match/no tren luoi (dung chung cho runtime va test EditMode).</summary>
        public struct StepResolutionResult
        {
            public HashSet<Vector2Int> ClearedCells;
            public List<NormalGroupClear> NormalGroupClears;
            public HashSet<Vector2Int> ExplosionClearedCells;
            public int BonusTurnsAdded;
            public int ConvertedToACount;
            public int Explosion3x3Count;
            public int ChainLayers;
        }

        /// <summary>Ung vien nuoc di cua Boss AI tren board (Prompt 50).</summary>
        public struct BossMoveCandidate
        {
            public Vector2Int From;
            public Vector2Int To;
            public int EstimatedAtkDamage;
            public int MatchedGemCount;
        }

        [Header("Configs")]
        public StageConfig stageConfig;
        public HeroConfig heroConfig;

        [Header("Hero phu (Prompt 45)")]
        // Isaiah — hero phu: chi spawn & hoat dong khi co trong doi hinh (Prompt 69); Skill 1 tu kich hoat moi 5 luot.
        public HeroConfig supportHeroConfig;
        public Match3SupportHeroController supportHero;
        public GameObject supportSkillBarSlot;

        private bool _hasActiveSupportHero;
        public bool HasActiveSupportHero => _hasActiveSupportHero;

        [Header("Board")]
        public RectTransform boardArea; // BoardFrame — gem sinh lam con

        [Header("Gem Art (Prompt 46 — theo thu tu GemType: 0=Attack, 1=Defense, 2=Rage, 3=Mana, 4=Heal)")]
        public Sprite[] gemSprites;   // 5 vien thuong: [0] red_sword, [1] purple_lotus, [2] orange_flame, [3] blue_drop, [4] green_leaf
        public Sprite[] gemSpritesA;  // 5 vien dac biet A (_special) cung thu tu GemType
        public Sprite gemSpriteB;     // 1 vien dac biet B chung (gem_rainbow_galaxy)

        [Header("Hero HUD")]
        public Image[] heroManaSegments;
        public Image heroRageFillImage;
        public TMP_Text heroRageValueText;
        public Image heroHpFillImage;
        public TMP_Text heroHpValueText;
        public RectTransform heroBuffRow;

        [Header("Boss HUD")]
        public TMP_Text bossNameText;
        public Image bossHpFillImage;
        public TMP_Text bossHpValueText;
        public Image[] bossManaSegments;
        public Image bossRageFillImage;
        public TMP_Text bossRageValueText;

        [Header("Turn / Overlays")]
        public TMP_Text turnCountText;
        public TMP_Text turnTimerText;
        public GameObject turnTimerBarRoot;
        public Image turnTimerFillImage;
        public GameObject menuPopupRoot;
        public GameObject winPanel;
        public GameObject losePanel; // LosePanel — hien khi hero HP <= 0 (Prompt 41)

        [Header("Hieu ung theo loai gem")]
        // Thao chot 2026-12-04: moi vien Mana +5 Mana (thay luat cu theo lan match), toi da manaMax.
        public int manaPerGem = 5;
        // Thao chot 2026-12-04: moi vien No +5 No, toi da rageMax.
        public int ragePerGem = 5;
        // Thao chot 2026-12-04: moi vien DEF +3 Def tam thoi trong tran (cong don, reset khi het tran).
        public int defPerGem = 3;
        // Thao chot 2026-12-04: moi vien HP hoi 50 HP (toi da HP hero).
        public int hpPerGem = 50;
        // Thao chot 2026-12-04: 5 dot x 50 Mana = 250 toi da.
        public int manaMax = 250;
        // Thao chot 2026-12-04: No toi da 100.
        public int rageMax = 100;

        [Header("Animation (Prompt 48 / 53)")]
        // Toc do roi — Prompt 89 giu nguyen, Thao bao so sau Play-test
        public const float NewGemFallMinDuration = 0.30f; // Thoi gian roi toi thieu cho gem moi spawn tu tren board (game cu BoardManager.cs dong 1384: isNewGem ? .30f : 0)
        // Toc do roi giong game cu (Match3RPG BoardManager.cs dong 21): 0.07 giay / 1 o.
        public float fallSecondsPerCell = 0.07f;
        // Thoi gian roi toi thieu cho gem cu (Match3RPG BoardManager.cs dong 22: gemFallMinDuration = 0.20f).
        public float fallMinDuration = 0.20f;
        // Thoi gian roi toi da (Match3RPG BoardManager.cs dong 23: gemFallMaxDuration = 0.50f).
        public float fallMaxDuration = 0.50f;
        /// <summary>Sai số vị trí tối đa (px) để xác nhận mọi gem đã về đúng ô đích sau khi rơi (Luật Prompt 89).</summary>
        public const float GemSettlePositionTolerance = 0.01f;
        private const int MaxGemSettleWaitFrames = 5;

        [Header("Arena Animation (Prompt 49)")]
        public Transform heroRoot;
        public RectTransform bossPlaceholderRect;
        public float runSpeed = 2.1f;
        public float attackStopDistance = 1.2f;
        public float bossTurnDelaySeconds = 0.8f;

        [Header("Boss 3D Model (Prompt 55)")]
        public Transform bossRoot;
        public RuntimeAnimatorController bossAnimatorController;

        [Header("Normal Attack Effect (Prompt 51)")]
        public Sprite normalAttackSlashMainSprite;
        public Sprite normalAttackSlashTrailSprite;
        public Sprite normalAttackSlashWindSprite;
        public float normalAttackEffectScale = 2.1f;

        [Header("Isaiah Normal Attack Effect (Prompt 54 / 56)")]
        public Sprite isaiahAttackHitStarSprite;
        public Sprite isaiahAttackHitLightSprite;
        public Sprite isaiahAttackHitWaveSprite;
        public float isaiahAttackEffectScale = 2.0f;
        public float isaiahProjectileFlightSeconds = IsaiahAttackProjectile.DefaultFlightSeconds;

        [Header("Kiem Vu Skill Effect (Prompt 64)")]
        public Sprite kiemVuSwordRainSprite;
        public Sprite kiemVuVortexSprite;
        public Sprite kiemVuPillarSprite;
        public float kiemVuEffectScale = KiemVuSkillEffect.DefaultWorldScale;
        public float kiemVuEffectDuration = KiemVuSkillEffect.DefaultDurationSeconds;

        [Header("Trong Kich Skill Effect (Prompt 65)")]
        public Sprite trongKichAuraSprite;
        public Sprite trongKichSwordGlowSprite;
        public Sprite trongKichHeavySlashSprite;
        public Sprite trongKichImpactFlashSprite;
        public float trongKichEffectScale = TrongKichSkillEffect.DefaultWorldScale;
        public float trongKichEffectDuration = TrongKichSkillEffect.DefaultDurationSeconds;
        public float trongKichChargeSeconds = TrongKichSkillEffect.ChargePhaseSeconds;

        [Header("Ho The Skill Effect (Prompt 66)")]
        public Sprite hoTheLightRainSprite;
        public Sprite hoTheLightMotesSprite;
        public Sprite hoTheGroundCrackSprite;
        public Sprite hoTheShockwaveSprite;
        public float hoTheEffectScale = HoTheSkillEffect.DefaultWorldScale;
        public float hoTheEffectDuration = HoTheSkillEffect.DefaultDurationSeconds;
        public float hoTheRainSeconds = HoTheSkillEffect.RainPhaseSeconds;

        private GemType[,] _grid;
        private SpecialKind[,] _specials;
        private Image[,] _gemImages;
        private Sprite[] _gemSprites;  // Anh gem thuong that theo GemType (Prompt 46)
        private Sprite[] _gemSpritesA; // Anh vien dac biet A (_special) that theo GemType (Prompt 46)
        private Sprite[] _gemSpritesB; // Anh vien dac biet B chung (gem_rainbow_galaxy) tai dung mang cu (Prompt 46)
        private Image _selectionRing;
        private Image _focusGlow;
        private Image[] _focusArrows;
        private Image _focusedGemImage;
        private Vector2Int _focusedCell = NoSelection;
        private Vector2Int _selected = NoSelection;
        private bool _boardLocked;
        private bool _isFalling;
        private bool _isAnimatingGemFalls;
        private bool _isCombatAnimating;
        private bool _isTimeoutAnimating;
        private float _heroTurnTimeRemaining = heroTurnSeconds;
        private Coroutine _timeoutCoroutine;
        private bool _isDraggingGem;
        private Vector2Int _dragSourceCell = NoSelection;
        private bool _dragCancelledByTimeout;
        private Match3SkillController _skillController;
        private GameObject _runtimeMenuPopupRoot;
        private bool _isShowingTimeoutBanner;
        private bool _deferAtkDamageForHeroAttack;
        private int _pendingHeroAtkDamage;
        private bool _pendingHeroAtkCrit;
        private bool _deferAtkDamageForBossAttack;
        private int _pendingBossAtkDamage;
        private Coroutine _fallCoroutine;
        private Coroutine _skillTurnCoroutine;
        private Coroutine _heroSkillStanceCoroutine;
        private Coroutine _isaiahAttackCoroutine;
        private float _pendingSkillEffectWaitSeconds;
        private GameObject _currentBossModel;

        private int turnCount;
        private int bossCurrentHp;
        private int bossMana;
        private int bossRage;
        private int bossTempDefenseBonus;
        private int heroCurrentHp;
        private int heroMana;
        private int heroRage;
        private int tempDefenseBonus;
        private TurnOwner currentTurnOwner;
        private bool isHeroTurn;
        private int bonusTurns;
        // Khien cua hero chinh (Prompt 45 / Prompt 66): 1 pool khien duy nhat chan sat thuong boss truoc HP, reset moi tran.
        // Ho The cong don vao heroShield hien co va dat lai hen gio heroShieldRemainingTurns (3 luot ca hero + boss).
        private int heroShield;
        private int heroShieldRemainingTurns;
        private int _heroShieldGrantedTurn = -1;
        // Buff Atk từ Skill 2 Không Khoan Nhượng (Prompt 86): cộng thẳng vào Atk, đếm cả lượt hero + boss, ghi đè không cộng dồn (TẠM).
        private int heroAtkBuffFlat;
        private int heroAtkBuffRemainingTurns;
        private int _heroAtkBuffGrantedTurn = -1;
        private Sprite _heroAtkBuffIconSprite;
        private GameObject _atkBuffSlotGo;
        private Image _atkBuffIconImage;
        private TMP_Text _atkBuffTurnsText;
        // Choáng boss từ Skill 3 Đòn Quyết Định (Prompt 86): bỏ qua lượt boss và chuyển lượt tiếp cho hero qua ApplyHeroBonusTurn.
        private int bossStunRemainingTurns;
        private bool _showBossStunLabelThisHeroTurn;
        private TMP_Text _bossStunLabel;
        // Bị động Skill 4 Sức Mạnh Của Gaia (Prompt 86): đếm mỗi đòn tấn công gây sát thương của hero chính.
        private int _heroDamagingAttackCount;
        private int _gaiaTriggerCount;
        private int _lastGaiaBonusDamage;
        private float _lastGaiaFlashTime = -1f;
        private Coroutine _gaiaFlashCoroutine;
        private bool _syncTurnHadHeroAtkDamage;
        private int lastSupportCastTurn;
        private Color _heroHpFillBaseColor = Color.white;
        private Color _heroHpTextBaseColor = Color.white;

        // Thao chot 2026-12-04 22:10: Skill 1 Isaiah tu kich hoat o dau moi luot chia het cho 5 (5, 10, 15...).
        public const int SupportSkillIntervalTurns = 5;
        // Thanh HP hero khi co khien: trang, day, hien so khien o giua (chu toi de doc tren nen trang).
        private static readonly Color HeroShieldBarColor = Color.white;
        private static readonly Color HeroShieldTextColor = new Color(0.16f, 0.16f, 0.22f, 1f);
        private static readonly Color32 FocusRingColor = new Color32(0xFF, 0xEC, 0x99, 0xFF);
        private static readonly Color32 FocusGlowColor = new Color32(0xFF, 0xF5, 0xB8, 0x33);
        private static readonly Color32 FocusArrowColor = new Color32(0xFF, 0xDE, 0x59, 0xFF);
        private static readonly Color32 TimerNormalTextColor = new Color32(0xF0, 0xE6, 0xD2, 255);
        private static readonly Color32 TimerBarGoldColor = new Color32(0xDE, 0xBA, 0x6A, 255);
        private static readonly Color32 TimerWarningRedColor = new Color32(0xFF, 0x44, 0x44, 255);

        private readonly List<Texture2D> _runtimeTextures = new List<Texture2D>();
        private readonly List<Sprite> _runtimeSprites = new List<Sprite>();

        private static readonly Vector2Int NoSelection = new Vector2Int(-1, -1);

        public int TurnCount => turnCount;
        public int BossCurrentHp => bossCurrentHp;
        public int BossMana => bossMana;
        public int BossRage => bossRage;
        public int BossTempDefenseBonus => bossTempDefenseBonus;
        public int HeroCurrentHp => heroCurrentHp;
        public int HeroMana => heroMana;
        public int HeroRage => heroRage;
        public int TempDefenseBonus => tempDefenseBonus;
        public bool IsBoardLocked => _boardLocked || _isFalling || _isCombatAnimating || _isTimeoutAnimating;
        public bool IsFalling => _isFalling;
        /// <summary>Số giây còn lại của lượt hero hiện tại (Luật Prompt 88: 10 giây / lượt).</summary>
        public float HeroTurnTimeRemaining => _heroTurnTimeRemaining;
        /// <summary>Kiểm tra có bất kỳ popup modal nào (chi tiết skill, MENU, thắng/thua) đang mở hay không.</summary>
        public bool IsAnyModalPopupOpen
        {
            get
            {
                if (_skillController == null)
                {
                    _skillController = FindAnyObjectByType<Match3SkillController>();
                }
                if (_skillController != null && _skillController.IsSkillInfoPopupOpen)
                {
                    return true;
                }
                if (IsMenuPopupOpen)
                {
                    return true;
                }
                if (winPanel != null && winPanel.activeInHierarchy)
                {
                    return true;
                }
                if (losePanel != null && losePanel.activeInHierarchy)
                {
                    return true;
                }
                return false;
            }
        }
        /// <summary>Kiểm tra popup MENU tạm dừng có đang mở hay không.</summary>
        public bool IsMenuPopupOpen =>
            (menuPopupRoot != null && menuPopupRoot.activeInHierarchy) ||
            (_runtimeMenuPopupRoot != null && _runtimeMenuPopupRoot.activeSelf);
        /// <summary>Kiểm tra đồng hồ đếm ngược 10 giây của lượt hero có đang chạy hay không.</summary>
        public bool IsHeroTurnTimerRunning =>
            isHeroTurn &&
            currentTurnOwner == TurnOwner.Hero &&
            !IsBoardLocked &&
            heroCurrentHp > 0 &&
            bossCurrentHp > 0 &&
            !IsAnyModalPopupOpen;
        /// <summary>Kiểm tra người chơi có đang giữ/kéo một viên gem trên bàn hay không.</summary>
        public bool IsDraggingGem => _isDraggingGem;
        /// <summary>Kiểm tra chữ "HẾT GIỜ!" có đang hiển thị trên dải lượt hay không.</summary>
        public bool IsTimeoutBannerVisible => _isShowingTimeoutBanner;
        /// <summary>Kiểm tra hoạt ảnh kim cương đang rơi (hoặc đang đợi về đúng ô đích) có đang chạy hay không (Luật Prompt 89).</summary>
        public bool IsAnimatingGemFalls => _isAnimatingGemFalls;
        public TurnOwner CurrentTurnOwner => currentTurnOwner;
        public bool IsHeroTurn => isHeroTurn;
        public int BonusTurns => bonusTurns;
        public int HeroShield => heroShield;
        public int HeroShieldRemainingTurns => heroShieldRemainingTurns;
        /// <summary>Lượng Atk cộng thêm từ buff Không Khoan Nhượng hiện có trong trận.</summary>
        public int HeroAtkBuffFlat => heroAtkBuffFlat;
        /// <summary>Số lượt còn lại của buff Atk (đếm cả lượt hero + lượt boss).</summary>
        public int HeroAtkBuffRemainingTurns => heroAtkBuffRemainingTurns;
        /// <summary>Chỉ số Atk hiện tại của hero (Atk gốc + buff Atk đang hiệu lực).</summary>
        public int EffectiveHeroAttack => (heroConfig != null ? heroConfig.attack : 0) + heroAtkBuffFlat;
        /// <summary>Kiểm tra ô icon buff Atk dưới thanh Nộ có đang hiển thị hay không.</summary>
        public bool IsAtkBuffIconVisible => _atkBuffSlotGo != null && _atkBuffSlotGo.activeSelf;
        /// <summary>Chữ số lượt còn lại hiển thị trên ô buff Atk.</summary>
        public string AtkBuffBadgeText => _atkBuffTurnsText != null ? _atkBuffTurnsText.text : string.Empty;
        /// <summary>Số viên kim cương thường bị triệt tiêu trong lần cast Không Khoan Nhượng gần nhất.</summary>
        public int LastSkillDestroyedGemCount { get; private set; }
        /// <summary>Số lượt choáng còn lại trên boss (từ Skill 3 Đòn Quyết Định).</summary>
        public int BossStunRemainingTurns => bossStunRemainingTurns;
        /// <summary>Boss có đang trong trạng thái choáng hay không.</summary>
        public bool IsBossStunned => bossStunRemainingTurns > 0;
        /// <summary>Nhãn TẠM "CHOÁNG" trên đầu boss có đang hiển thị hay không.</summary>
        public bool IsBossStunLabelVisible => _bossStunLabel != null && _bossStunLabel.gameObject.activeSelf;
        /// <summary>Kết quả roll choáng gần nhất của Skill 3 Đòn Quyết Định.</summary>
        public bool LastSkillStunSucceeded { get; private set; }
        /// <summary>Seam test tùy chọn cho roll choáng (mặc định null dùng UnityEngine.Random.value, không đổi xác suất 50% thật).</summary>
        public System.Func<float> StunRandomProvider;
        /// <summary>Tổng số đòn tấn công gây sát thương của hero chính trong trận (cho bị động Gaia).</summary>
        public int HeroDamagingAttackCount => _heroDamagingAttackCount;
        /// <summary>Số lần bị động Sức Mạnh Của Gaia đã kích hoạt trong trận.</summary>
        public int GaiaTriggerCount => _gaiaTriggerCount;
        /// <summary>Sát thương cộng thêm của lần kích hoạt Gaia gần nhất.</summary>
        public int LastGaiaBonusDamage => _lastGaiaBonusDamage;
        /// <summary>Thời điểm gần nhất hero lóe sáng vàng khi Gaia kích hoạt.</summary>
        public float LastGaiaFlashTime => _lastGaiaFlashTime;
        public Vector2Int FocusedCell => _focusedCell;
        public int ActiveFocusArrowCount
        {
            get
            {
                if (_focusArrows == null)
                {
                    return 0;
                }

                int count = 0;
                for (int i = 0; i < _focusArrows.Length; i++)
                {
                    if (_focusArrows[i] != null && _focusArrows[i].gameObject.activeSelf)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public static int GetExpectedFocusArrowCount(int row, int col)
        {
            if (row < 0 || row >= BoardSize || col < 0 || col >= BoardSize)
            {
                return 0;
            }

            int count = 0;
            if (row > 0) count++;
            if (row < BoardSize - 1) count++;
            if (col > 0) count++;
            if (col < BoardSize - 1) count++;
            return count;
        }

        public GemType GetGem(int row, int col) => _grid[row, col];
        public SpecialKind GetSpecial(int row, int col) => _specials[row, col];

        /// <summary>Ban sao luoi hien tai ([hang, cot]) — dung de tim nuoc di khi choi thu.</summary>
        public GemType[,] CopyGrid() => (GemType[,])_grid.Clone();

        /// <summary>Ban sao luoi trang thai dac biet hien tai ([hang, cot]).</summary>
        public SpecialKind[,] CopySpecials() => (SpecialKind[,])_specials.Clone();

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void Awake()
        {
            ApplySavedCharacterPositions();
        }

        private void ApplySavedCharacterPositions()
        {
            Transform hero = heroRoot;
            if (hero == null)
            {
                Match3ArenaController arena = FindAnyObjectByType<Match3ArenaController>();
                if (arena != null)
                {
                    hero = arena.heroRoot;
                }
            }

            Transform isaiah = supportHero != null ? supportHero.transform : null;
            if (isaiah == null)
            {
                Match3SupportHeroController foundSupport = FindAnyObjectByType<Match3SupportHeroController>();
                if (foundSupport != null)
                {
                    isaiah = foundSupport.transform;
                }
            }

            CharacterPositionConfigStore.ApplyForScene(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().name,
                hero,
                isaiah,
                bossRoot);
        }
#endif

        public void RefreshSupportHeroPresenceFromFormation()
        {
            PlayerSaveData save = GameRoot.Instance != null ? GameRoot.Instance.SaveData : null;
            string slot2HeroId = save != null ? HeroFormationService.GetSlotHeroId(save.heroes, 1) : null;
            _hasActiveSupportHero = supportHeroConfig != null &&
                !string.IsNullOrEmpty(slot2HeroId) &&
                string.Equals(slot2HeroId, supportHeroConfig.heroId, System.StringComparison.Ordinal);

            if (supportSkillBarSlot == null)
            {
                supportSkillBarSlot = GameObject.Find("Img_SkillSupportEmpty");
            }
            if (supportSkillBarSlot != null)
            {
                supportSkillBarSlot.SetActive(_hasActiveSupportHero);
            }

            if (supportHero != null)
            {
                supportHero.TrySpawnIfInFormation();
            }
        }

        private void Start()
        {
            RefreshSupportHeroPresenceFromFormation();

            if (stageConfig == null || stageConfig.boss == null || heroConfig == null || boardArea == null)
            {
                Debug.LogError("[Match3BoardController] stageConfig/boss/heroConfig/boardArea is not assigned.", this);
                enabled = false;
                return;
            }

            // Chi so tich luy trong tran deu bat dau tu gia tri ban dau (Thao chot 2026-12-04 08:06).
            turnCount = 1;
            bossCurrentHp = stageConfig.boss.hp;
            bossMana = 0;
            bossRage = 0;
            bossTempDefenseBonus = 0;
            heroCurrentHp = heroConfig.hp;
            heroMana = 0;
            heroRage = 0;
            tempDefenseBonus = 0;
            currentTurnOwner = TurnOwner.Hero;
            isHeroTurn = true;
            bonusTurns = 0;
            heroShield = 0;
            heroShieldRemainingTurns = 0;
            _heroShieldGrantedTurn = -1;
            heroAtkBuffFlat = 0;
            heroAtkBuffRemainingTurns = 0;
            _heroAtkBuffGrantedTurn = -1;
            _heroAtkBuffIconSprite = null;
            bossStunRemainingTurns = 0;
            _showBossStunLabelThisHeroTurn = false;
            LastSkillStunSucceeded = false;
            LastSkillDestroyedGemCount = 0;
            _heroDamagingAttackCount = 0;
            _gaiaTriggerCount = 0;
            _lastGaiaBonusDamage = 0;
            _lastGaiaFlashTime = -1f;
            _syncTurnHadHeroAtkDamage = false;
            lastSupportCastTurn = 0;
            _boardLocked = false;
            _isFalling = false;
            _isCombatAnimating = false;
            _isTimeoutAnimating = false;
            _isShowingTimeoutBanner = false;
            _isDraggingGem = false;
            _dragSourceCell = NoSelection;
            _dragCancelledByTimeout = false;
            _heroTurnTimeRemaining = heroTurnSeconds;
            _deferAtkDamageForHeroAttack = false;
            _pendingHeroAtkDamage = 0;
            _pendingHeroAtkCrit = false;
            _deferAtkDamageForBossAttack = false;
            _pendingBossAtkDamage = 0;
            if (_fallCoroutine != null)
            {
                StopCoroutine(_fallCoroutine);
                _fallCoroutine = null;
            }
            if (_skillTurnCoroutine != null)
            {
                StopCoroutine(_skillTurnCoroutine);
                _skillTurnCoroutine = null;
            }
            if (_heroSkillStanceCoroutine != null)
            {
                StopCoroutine(_heroSkillStanceCoroutine);
                _heroSkillStanceCoroutine = null;
            }
            _pendingSkillEffectWaitSeconds = 0f;
            if (_isaiahAttackCoroutine != null)
            {
                StopCoroutine(_isaiahAttackCoroutine);
                _isaiahAttackCoroutine = null;
            }
            if (_gaiaFlashCoroutine != null)
            {
                StopCoroutine(_gaiaFlashCoroutine);
                _gaiaFlashCoroutine = null;
            }
            if (_timeoutCoroutine != null)
            {
                StopCoroutine(_timeoutCoroutine);
                _timeoutCoroutine = null;
            }
            _skillController = FindAnyObjectByType<Match3SkillController>();
            WireMenuButtonIfUnassigned();
            EnsureTurnTimerUI();
            ResetHeroTurnTimer();
            RefreshHeroBuffRowUI();
            RefreshBossStunLabel();
            bool needsArenaFallback = heroRoot == null
                || bossNameText == null
                || bossManaSegments == null
                || bossManaSegments.Length == 0
                || bossRageFillImage == null
                || bossRageValueText == null;
            if (needsArenaFallback)
            {
                Match3ArenaController arena = FindAnyObjectByType<Match3ArenaController>();
                if (arena != null)
                {
                    if (heroRoot == null && arena.heroRoot != null)
                    {
                        heroRoot = arena.heroRoot;
                    }
                    if (bossNameText == null && arena.bossNameText != null)
                    {
                        bossNameText = arena.bossNameText;
                    }
                    if ((bossManaSegments == null || bossManaSegments.Length == 0) && arena.bossManaSegments != null)
                    {
                        bossManaSegments = arena.bossManaSegments;
                    }
                    if (bossRageFillImage == null && arena.bossRageFillImage != null)
                    {
                        bossRageFillImage = arena.bossRageFillImage;
                    }
                    if (bossRageValueText == null && arena.bossRageValueText != null)
                    {
                        bossRageValueText = arena.bossRageValueText;
                    }
                }
            }
            _selected = NoSelection;
            _focusedCell = NoSelection;
            _focusedGemImage = null;

            if (heroHpFillImage != null)
            {
                _heroHpFillBaseColor = heroHpFillImage.color;
            }

            if (heroHpValueText != null)
            {
                _heroHpTextBaseColor = heroHpValueText.color;
            }

            if (winPanel != null)
            {
                winPanel.SetActive(false);
            }

            if (losePanel != null)
            {
                losePanel.SetActive(false);
            }

            BuildGemSprites();
            SpawnActiveBoss();
            _grid = GenerateBoardWithoutMatches(BoardSize, BoardSize);
            _specials = new SpecialKind[BoardSize, BoardSize];
            SpawnGemViews();
            RefreshAllGemViews();
            RefreshHud();
        }

        private void OnDestroy()
        {
            if (_fallCoroutine != null)
            {
                StopCoroutine(_fallCoroutine);
                _fallCoroutine = null;
            }
            if (_skillTurnCoroutine != null)
            {
                StopCoroutine(_skillTurnCoroutine);
                _skillTurnCoroutine = null;
            }
            if (_heroSkillStanceCoroutine != null)
            {
                StopCoroutine(_heroSkillStanceCoroutine);
                _heroSkillStanceCoroutine = null;
            }
            _pendingSkillEffectWaitSeconds = 0f;
            if (_isaiahAttackCoroutine != null)
            {
                StopCoroutine(_isaiahAttackCoroutine);
                _isaiahAttackCoroutine = null;
            }
            if (_gaiaFlashCoroutine != null)
            {
                StopCoroutine(_gaiaFlashCoroutine);
                _gaiaFlashCoroutine = null;
            }
            if (_timeoutCoroutine != null)
            {
                StopCoroutine(_timeoutCoroutine);
                _timeoutCoroutine = null;
            }
            _isFalling = false;
            _isCombatAnimating = false;
            _isTimeoutAnimating = false;
            _isShowingTimeoutBanner = false;
            _isDraggingGem = false;
            _dragSourceCell = NoSelection;
            _dragCancelledByTimeout = false;
            _deferAtkDamageForHeroAttack = false;
            _pendingHeroAtkDamage = 0;
            _pendingHeroAtkCrit = false;
            _deferAtkDamageForBossAttack = false;
            _pendingBossAtkDamage = 0;
            ReleaseRuntimeSprites();
        }

        private void Update()
        {
            AdvanceHeroTurnTimer(Time.deltaTime);
        }

        /// <summary>
        /// Reset đồng hồ đếm ngược lượt hero về đúng heroTurnSeconds (10 giây) ở đầu mỗi lượt hero (kể cả lượt cộng thêm).
        /// </summary>
        public void ResetHeroTurnTimer()
        {
            _heroTurnTimeRemaining = heroTurnSeconds;
            _isShowingTimeoutBanner = false;
            _dragCancelledByTimeout = false;
            RefreshTurnTimerUI();
        }

        /// <summary>
        /// Cập nhật đồng hồ đếm ngược lượt hero bằng deltaTime (gọi từ Update với Time.deltaTime).
        /// Đồng hồ chỉ chạy khi đủ 3 điều kiện: (a) lượt hero, (b) board không khóa, (c) không có popup modal nào đang mở.
        /// </summary>
        public void AdvanceHeroTurnTimer(float deltaTime)
        {
            if (heroCurrentHp <= 0 || bossCurrentHp <= 0 || _boardLocked)
            {
                SetTurnTimerVisible(false);
                return;
            }

            if (_isShowingTimeoutBanner)
            {
                return;
            }

            if (!isHeroTurn || currentTurnOwner != TurnOwner.Hero)
            {
                SetTurnTimerVisible(false);
                return;
            }

            if (IsBoardLocked || IsAnyModalPopupOpen)
            {
                // Giữ nguyên số giây hiện tại khi tạm dừng bởi animation/cascade hoặc popup modal.
                RefreshTurnTimerUI();
                return;
            }

            if (deltaTime > 0f)
            {
                _heroTurnTimeRemaining = Mathf.Max(0f, _heroTurnTimeRemaining - deltaTime);
            }

            if (_heroTurnTimeRemaining <= 0f)
            {
                HandleHeroTurnTimeout();
                return;
            }

            RefreshTurnTimerUI();
        }

        /// <summary>
        /// Hủy nước đi đang kéo dở trên bàn cờ khi hết giờ: trả gem về ô cũ, bỏ chọn, không đổi ô, không tính match.
        /// </summary>
        public void CancelActiveGemDrag()
        {
            if (_isDraggingGem)
            {
                _dragCancelledByTimeout = true;
            }

            _isDraggingGem = false;
            _dragSourceCell = NoSelection;
            Select(NoSelection);
            ClearGemFocus();
            RefreshAllGemViews();
        }

        /// <summary>
        /// Xử lý hết 10 giây trong lượt hero (Luật Prompt 88):
        /// hủy nước đi đang kéo, không match/skill/tài nguyên, không trừ bonusTurns đã bank,
        /// hiện chữ "HẾT GIỜ!" 1 giây trên dải lượt rồi chuyển thẳng sang lượt boss.
        /// </summary>
        private void HandleHeroTurnTimeout()
        {
            if (_isTimeoutAnimating || _boardLocked || !isHeroTurn || heroCurrentHp <= 0 || bossCurrentHp <= 0)
            {
                return;
            }

            _heroTurnTimeRemaining = 0f;
            CancelActiveGemDrag();
            Debug.Log($"[Match3Board] Turn {turnCount}: HERO TURN TIMEOUT ({heroTurnSeconds:0.##}s) -> mất 1 lượt, chuyển sang lượt boss (bonusTurns giữ nguyên={bonusTurns}).");

            if (Application.isPlaying && isActiveAndEnabled)
            {
                _isTimeoutAnimating = true;
                if (_timeoutCoroutine != null)
                {
                    StopCoroutine(_timeoutCoroutine);
                }
                _timeoutCoroutine = StartCoroutine(HeroTurnTimeoutRoutine());
                return;
            }

            // Nhánh đồng bộ (không play): tạm cất bonusTurns đã bank của hero để boss không dùng nhầm, rồi khôi phục sau lượt boss.
            SetTurnTimerVisible(false);
            int savedHeroBonusTurns = bonusTurns;
            bonusTurns = 0;
            ExecuteBossTurn();
            if (savedHeroBonusTurns > 0 && !_boardLocked && heroCurrentHp > 0 && bossCurrentHp > 0)
            {
                bonusTurns += savedHeroBonusTurns;
            }
            EnsurePlayableBoardAndRefresh();
        }

        private IEnumerator HeroTurnTimeoutRoutine()
        {
            _isShowingTimeoutBanner = true;
            ShowTimeoutBannerOnTurnStrip();

            yield return new WaitForSeconds(TimeoutBannerDurationSeconds);

            _isShowingTimeoutBanner = false;
            SetTurnTimerVisible(false);

            if (bossCurrentHp > 0 && heroCurrentHp > 0 && !_boardLocked)
            {
                // Tạm cất lượt cộng thêm đã bank của hero trong lúc boss đi (do bonusTurns dùng chung cho phe đang hành động).
                int savedHeroBonusTurns = bonusTurns;
                bonusTurns = 0;

                if (ShouldAnimateBossTurn())
                {
                    yield return ExecuteBossTurnRoutine();
                }
                else
                {
                    ExecuteBossTurn();
                }

                // Khôi phục lượt cộng thêm đã bank của hero sau khi lượt boss kết thúc (hết giờ chỉ mất lượt hiện tại).
                if (savedHeroBonusTurns > 0 && !_boardLocked && heroCurrentHp > 0 && bossCurrentHp > 0)
                {
                    bonusTurns += savedHeroBonusTurns;
                }
            }

            _isTimeoutAnimating = false;
            _timeoutCoroutine = null;
            EnsurePlayableBoardAndRefresh();
        }

        /// <summary>Mở popup MENU tạm dừng trận đấu (tạm dừng đồng hồ đếm ngược 10 giây).</summary>
        public void OpenMenuPopup()
        {
            if (menuPopupRoot != null)
            {
                menuPopupRoot.SetActive(true);
                RefreshTurnTimerUI();
                return;
            }

            EnsureRuntimeMenuPopup();
            if (_runtimeMenuPopupRoot != null)
            {
                _runtimeMenuPopupRoot.SetActive(true);
                _runtimeMenuPopupRoot.transform.SetAsLastSibling();
                RefreshTurnTimerUI();
            }
        }

        /// <summary>Đóng popup MENU tạm dừng trận đấu (đồng hồ tiếp tục chạy từ số giây còn lại).</summary>
        public void CloseMenuPopup()
        {
            if (menuPopupRoot != null)
            {
                menuPopupRoot.SetActive(false);
            }
            if (_runtimeMenuPopupRoot != null)
            {
                _runtimeMenuPopupRoot.SetActive(false);
            }
            RefreshTurnTimerUI();
        }

        /// <summary>Bật/tắt popup MENU tạm dừng trận đấu.</summary>
        public void ToggleMenuPopup()
        {
            if (IsMenuPopupOpen)
            {
                CloseMenuPopup();
            }
            else
            {
                OpenMenuPopup();
            }
        }

        private void WireMenuButtonIfUnassigned()
        {
            GameObject btnMenuGo = GameObject.Find("Btn_Menu");
            if (btnMenuGo == null)
            {
                return;
            }

            Button btn = btnMenuGo.GetComponent<Button>();
            if (btn != null && btn.onClick.GetPersistentEventCount() == 0)
            {
                btn.onClick.RemoveListener(ToggleMenuPopup);
                btn.onClick.AddListener(ToggleMenuPopup);
            }
        }

        private void EnsureRuntimeMenuPopup()
        {
            if (_runtimeMenuPopupRoot != null)
            {
                return;
            }

            Canvas canvas = turnCountText != null ? turnCountText.GetComponentInParent<Canvas>() : GetComponentInParent<Canvas>();
            Transform parent = canvas != null ? canvas.transform : transform;
            int uiLayer = parent.gameObject.layer;

            _runtimeMenuPopupRoot = new GameObject("BattleMenuPopup_Runtime", typeof(RectTransform), typeof(Image), typeof(Button));
            _runtimeMenuPopupRoot.layer = uiLayer;
            _runtimeMenuPopupRoot.transform.SetParent(parent, false);
            RectTransform rootRt = _runtimeMenuPopupRoot.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            Image dimImg = _runtimeMenuPopupRoot.GetComponent<Image>();
            dimImg.color = new Color(0f, 0f, 0f, 0.55f);
            Button dimBtn = _runtimeMenuPopupRoot.GetComponent<Button>();
            dimBtn.transition = Selectable.Transition.None;
            dimBtn.onClick.AddListener(CloseMenuPopup);

            GameObject cardGo = new GameObject("MenuCard", typeof(RectTransform), typeof(Image));
            cardGo.layer = uiLayer;
            cardGo.transform.SetParent(_runtimeMenuPopupRoot.transform, false);
            RectTransform cardRt = cardGo.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.anchoredPosition = Vector2.zero;
            cardRt.sizeDelta = new Vector2(560f, 260f);
            cardGo.GetComponent<Image>().color = new Color(0.10f, 0.09f, 0.13f, 0.96f);

            GameObject titleGo = new GameObject("Txt_MenuTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGo.layer = uiLayer;
            titleGo.transform.SetParent(cardGo.transform, false);
            RectTransform titleRt = titleGo.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0f, 1f);
            titleRt.anchorMax = new Vector2(1f, 1f);
            titleRt.pivot = new Vector2(0.5f, 1f);
            titleRt.anchoredPosition = new Vector2(0f, -32f);
            titleRt.sizeDelta = new Vector2(0f, 52f);
            TextMeshProUGUI titleTmp = titleGo.GetComponent<TextMeshProUGUI>();
            if (turnCountText != null && turnCountText.font != null) titleTmp.font = turnCountText.font;
            titleTmp.text = "TẠM DỪNG";
            titleTmp.fontSize = 38f;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.color = TimerBarGoldColor;
            titleTmp.alignment = TextAlignmentOptions.Center;
            titleTmp.raycastTarget = false;

            GameObject resumeGo = new GameObject("Btn_ResumeBattle", typeof(RectTransform), typeof(Image), typeof(Button));
            resumeGo.layer = uiLayer;
            resumeGo.transform.SetParent(cardGo.transform, false);
            RectTransform resumeRt = resumeGo.GetComponent<RectTransform>();
            resumeRt.anchorMin = new Vector2(0.5f, 0f);
            resumeRt.anchorMax = new Vector2(0.5f, 0f);
            resumeRt.pivot = new Vector2(0.5f, 0f);
            resumeRt.anchoredPosition = new Vector2(0f, 38f);
            resumeRt.sizeDelta = new Vector2(300f, 76f);
            resumeGo.GetComponent<Image>().color = new Color(0.24f, 0.20f, 0.12f, 1f);
            Button resumeBtn = resumeGo.GetComponent<Button>();
            resumeBtn.onClick.AddListener(CloseMenuPopup);

            GameObject resumeLabelGo = new GameObject("Txt_Resume", typeof(RectTransform), typeof(TextMeshProUGUI));
            resumeLabelGo.layer = uiLayer;
            resumeLabelGo.transform.SetParent(resumeGo.transform, false);
            RectTransform lblRt = resumeLabelGo.GetComponent<RectTransform>();
            lblRt.anchorMin = Vector2.zero;
            lblRt.anchorMax = Vector2.one;
            lblRt.offsetMin = Vector2.zero;
            lblRt.offsetMax = Vector2.zero;
            TextMeshProUGUI lblTmp = resumeLabelGo.GetComponent<TextMeshProUGUI>();
            if (turnCountText != null && turnCountText.font != null) lblTmp.font = turnCountText.font;
            lblTmp.text = "TIẾP TỤC";
            lblTmp.fontSize = 30f;
            lblTmp.fontStyle = FontStyles.Bold;
            lblTmp.color = TimerNormalTextColor;
            lblTmp.alignment = TextAlignmentOptions.Center;
            lblTmp.raycastTarget = false;

            _runtimeMenuPopupRoot.SetActive(false);
        }

        private void EnsureTurnTimerUI()
        {
            if (turnTimerText != null && turnTimerBarRoot != null && turnTimerFillImage != null)
            {
                return;
            }

            Transform strip = turnCountText != null ? turnCountText.transform.parent : null;
            if (strip == null)
            {
                GameObject found = GameObject.Find("TurnStripPanel");
                if (found != null) strip = found.transform;
            }
            if (strip == null)
            {
                return;
            }

            int uiLayer = strip.gameObject.layer;

            if (turnTimerText == null)
            {
                Transform existingTxt = strip.Find("Txt_TurnTimer");
                if (existingTxt != null)
                {
                    turnTimerText = existingTxt.GetComponent<TMP_Text>();
                }
                else
                {
                    GameObject txtGo = new GameObject("Txt_TurnTimer", typeof(RectTransform), typeof(TextMeshProUGUI));
                    txtGo.layer = uiLayer;
                    txtGo.transform.SetParent(strip, false);
                    RectTransform rt = txtGo.GetComponent<RectTransform>();
                    rt.anchorMin = new Vector2(0f, 1f);
                    rt.anchorMax = new Vector2(0f, 1f);
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.anchoredPosition = new Vector2(540f, -38f);
                    rt.sizeDelta = new Vector2(240f, 60f);

                    TextMeshProUGUI tmp = txtGo.GetComponent<TextMeshProUGUI>();
                    if (turnCountText != null && turnCountText.font != null) tmp.font = turnCountText.font;
                    tmp.fontSize = 36f;
                    tmp.fontStyle = FontStyles.Bold;
                    tmp.color = TimerNormalTextColor;
                    tmp.alignment = TextAlignmentOptions.Center;
                    tmp.raycastTarget = false;
                    turnTimerText = tmp;
                }
            }

            if (turnTimerBarRoot == null)
            {
                Transform existingBar = strip.Find("TurnTimerBarBg");
                if (existingBar != null)
                {
                    turnTimerBarRoot = existingBar.gameObject;
                    Transform fillTf = existingBar.Find("TurnTimerBarFill");
                    if (fillTf != null) turnTimerFillImage = fillTf.GetComponent<Image>();
                }
                else
                {
                    GameObject barBgGo = new GameObject("TurnTimerBarBg", typeof(RectTransform), typeof(Image));
                    barBgGo.layer = uiLayer;
                    barBgGo.transform.SetParent(strip, false);
                    RectTransform bgRt = barBgGo.GetComponent<RectTransform>();
                    bgRt.anchorMin = new Vector2(0f, 0f);
                    bgRt.anchorMax = new Vector2(1f, 0f);
                    bgRt.pivot = new Vector2(0.5f, 0f);
                    bgRt.anchoredPosition = Vector2.zero;
                    bgRt.sizeDelta = new Vector2(0f, 6f);
                    Image bgImg = barBgGo.GetComponent<Image>();
                    bgImg.color = new Color(0.18f, 0.16f, 0.22f, 0.85f);
                    bgImg.raycastTarget = false;
                    turnTimerBarRoot = barBgGo;

                    GameObject fillGo = new GameObject("TurnTimerBarFill", typeof(RectTransform), typeof(Image));
                    fillGo.layer = uiLayer;
                    fillGo.transform.SetParent(barBgGo.transform, false);
                    RectTransform fillRt = fillGo.GetComponent<RectTransform>();
                    fillRt.anchorMin = new Vector2(0f, 0f);
                    fillRt.anchorMax = new Vector2(1f, 1f);
                    fillRt.offsetMin = Vector2.zero;
                    fillRt.offsetMax = Vector2.zero;
                    Image fillImg = fillGo.GetComponent<Image>();
                    fillImg.color = TimerBarGoldColor;
                    fillImg.raycastTarget = false;
                    turnTimerFillImage = fillImg;
                }
            }
        }

        private void ShowTimeoutBannerOnTurnStrip()
        {
            EnsureTurnTimerUI();
            if (turnTimerText != null)
            {
                turnTimerText.gameObject.SetActive(true);
                turnTimerText.text = "HẾT GIỜ!";
                turnTimerText.color = TimerWarningRedColor;
                turnTimerText.rectTransform.localScale = Vector3.one;
            }
            if (turnTimerBarRoot != null)
            {
                turnTimerBarRoot.SetActive(true);
            }
            if (turnTimerFillImage != null)
            {
                SetAnchorBarFill(turnTimerFillImage, 0f);
                turnTimerFillImage.color = TimerWarningRedColor;
            }
        }

        private void SetTurnTimerVisible(bool visible)
        {
            if (turnTimerText != null && turnTimerText.gameObject.activeSelf != visible)
            {
                turnTimerText.gameObject.SetActive(visible);
            }
            if (turnTimerBarRoot != null && turnTimerBarRoot.activeSelf != visible)
            {
                turnTimerBarRoot.SetActive(visible);
            }
        }

        private void RefreshTurnTimerUI()
        {
            if (_isShowingTimeoutBanner)
            {
                return;
            }

            bool show = isHeroTurn && currentTurnOwner == TurnOwner.Hero && !_boardLocked && heroCurrentHp > 0 && bossCurrentHp > 0;
            SetTurnTimerVisible(show);
            if (!show)
            {
                return;
            }

            int maxSec = Mathf.Max(1, Mathf.CeilToInt(heroTurnSeconds));
            int displaySeconds = Mathf.Clamp(Mathf.CeilToInt(_heroTurnTimeRemaining), 0, maxSec);
            bool isWarning = _heroTurnTimeRemaining < TurnTimerWarningThresholdSeconds;

            if (turnTimerText != null)
            {
                turnTimerText.text = displaySeconds.ToString();
                turnTimerText.color = isWarning ? TimerWarningRedColor : TimerNormalTextColor;
                if (isWarning)
                {
                    float pulse = 1f + 0.14f * Mathf.Abs(Mathf.Sin(Time.time * 8f));
                    turnTimerText.rectTransform.localScale = new Vector3(pulse, pulse, 1f);
                }
                else
                {
                    turnTimerText.rectTransform.localScale = Vector3.one;
                }
            }

            if (turnTimerFillImage != null)
            {
                float ratio = heroTurnSeconds > 0f ? Mathf.Clamp01(_heroTurnTimeRemaining / heroTurnSeconds) : 0f;
                SetAnchorBarFill(turnTimerFillImage, ratio);
                turnTimerFillImage.color = isWarning ? TimerWarningRedColor : TimerBarGoldColor;
            }
        }

        // ===================================================================================
        // Input (Click + Drag tren Gem_<r>_<c>)
        // ===================================================================================

        private void OnGemImagePointerDown(Image img)
        {
            if (TryFindCellForImage(img, out int row, out int col))
            {
                OnGemPointerDown(row, col);
            }
        }

        private void OnGemImagePointerUp(Image img)
        {
            if (_dragCancelledByTimeout)
            {
                _isDraggingGem = false;
                _dragSourceCell = NoSelection;
                return;
            }

            _isDraggingGem = false;
            _dragSourceCell = NoSelection;
        }

        private void OnGemImageDrag(Image img)
        {
            if (_dragCancelledByTimeout || IsBoardLocked || !isHeroTurn)
            {
                return;
            }

            if (TryFindCellForImage(img, out int row, out int col))
            {
                _isDraggingGem = true;
                _dragSourceCell = new Vector2Int(row, col);
            }
        }

        private void OnGemImageDragReleased(Image img, PointerEventData eventData)
        {
            if (TryFindCellForImage(img, out int row, out int col))
            {
                OnGemDragReleased(row, col, eventData);
            }
        }

        private void OnGemImageClicked(Image img)
        {
            if (_dragCancelledByTimeout)
            {
                _dragCancelledByTimeout = false;
                return;
            }

            if (TryFindCellForImage(img, out int row, out int col))
            {
                OnGemClicked(row, col);
            }
        }

        private bool TryFindCellForImage(Image target, out int row, out int col)
        {
            if (_gemImages != null && target != null)
            {
                for (int r = 0; r < BoardSize; r++)
                {
                    for (int c = 0; c < BoardSize; c++)
                    {
                        if (_gemImages[r, c] == target)
                        {
                            row = r;
                            col = c;
                            return true;
                        }
                    }
                }
            }

            row = -1;
            col = -1;
            return false;
        }

        /// <summary>
        /// Ghi nhận bắt đầu chạm/kéo một ô gem (hỗ trợ hủy kéo sạch khi hết 10 giây — Luật Prompt 88).
        /// </summary>
        public void OnGemPointerDown(int row, int col)
        {
            if (IsBoardLocked || !isHeroTurn || !InBounds(new Vector2Int(row, col)))
            {
                return;
            }

            _dragCancelledByTimeout = false;
            _isDraggingGem = true;
            _dragSourceCell = new Vector2Int(row, col);

            // Nhan giu vien B -> hien vong chon vang ngay lap tuc (Thao / Viec 1(e)).
            if (_specials != null && _specials[row, col] == SpecialKind.B && _selected == NoSelection)
            {
                ShowSelectionRingVisual(new Vector2Int(row, col));
            }
        }

        private void OnGemDragReleased(int fromRow, int fromCol, PointerEventData eventData)
        {
            if (_dragCancelledByTimeout)
            {
                // Nước đi đang kéo đã bị hủy do hết giờ -> bỏ qua sự kiện thả tay cũ, trả gem về ô gốc.
                _dragCancelledByTimeout = false;
                _isDraggingGem = false;
                _dragSourceCell = NoSelection;
                Select(NoSelection);
                RefreshAllGemViews();
                return;
            }

            _isDraggingGem = false;
            _dragSourceCell = NoSelection;

            if (IsBoardLocked || !isHeroTurn)
            {
                return;
            }

            Vector2Int from = new Vector2Int(fromRow, fromCol);
            if (!TryScreenToBoardCell(eventData, out Vector2Int to))
            {
                // Keo tha ra ngoai board -> huy, khong tieu thu vien B, khong tinh luot.
                Select(NoSelection);
                return;
            }

            TryDragGem(from, to);
        }

        /// <summary>
        /// Xu ly keo tha tu o 'from' sang o 'to'.
        /// - Neu 'from' la vien B: keo sang vien thuong bat ky tren board -> clear het vien thuong cung loai;
        ///   keo sang vien dac biet -> ket hop B+A / B+B; keo ra ngoai board hoac chinh vien B -> huy.
        /// - Neu 'from' la vien thuong hoac vien A: chi doi khi 'to' ke 4 huong (TrySwap).
        /// </summary>
        public bool TryDragGem(Vector2Int from, Vector2Int to)
        {
            if (IsBoardLocked || !isHeroTurn || !InBounds(from))
            {
                return false;
            }

            if (!InBounds(to) || from == to)
            {
                Select(NoSelection);
                return false;
            }

            Select(NoSelection);

            if (_specials[from.x, from.y] == SpecialKind.B)
            {
                return ExecuteDirectSpecialAction(from, to);
            }

            if (AreAdjacent(from, to))
            {
                return TrySwap(from, to);
            }

            return false;
        }

        private void OnGemClicked(int row, int col)
        {
            if (IsBoardLocked || !isHeroTurn)
            {
                return;
            }

            Vector2Int clicked = new Vector2Int(row, col);
            if (_selected == NoSelection)
            {
                Select(clicked);
                return;
            }

            if (_selected == clicked)
            {
                Select(NoSelection);
                return;
            }

            // Neu vien dang chon la vien B -> cho phep bam chon vien dich bat ky tren board (hoac ke nhau) de kich hoat/ket hop B.
            if (_specials[_selected.x, _selected.y] == SpecialKind.B)
            {
                Vector2Int fromB = _selected;
                Select(NoSelection);
                ExecuteDirectSpecialAction(fromB, clicked);
                return;
            }

            if (AreAdjacent(_selected, clicked))
            {
                Vector2Int from = _selected;
                Select(NoSelection);
                TrySwap(from, clicked);
                return;
            }

            // Bam vien khong ke -> chon vien moi thay vien cu.
            Select(clicked);
        }

        private void Select(Vector2Int cell)
        {
            _selected = cell;
            ShowSelectionRingVisual(cell);
        }

        private void ShowSelectionRingVisual(Vector2Int cell)
        {
            if (!InBounds(cell))
            {
                ClearGemFocus();
                return;
            }

            SetGemFocus(cell.x, cell.y);
        }

        /// <summary>
        /// Focus chung cho gem (Prompt 49): vien vang nhat manh + glow sang nhe ~20% + phong 6% + 4/3/2 mui ten theo bien.
        /// Dung chung cho nguoi choi bam chon gem va luot boss neu boss co chon gem.
        /// </summary>
        public void SetGemFocus(int row, int col)
        {
            Vector2Int cell = new Vector2Int(row, col);
            if (!InBounds(cell))
            {
                ClearGemFocus();
                return;
            }

            if (_focusedGemImage != null)
            {
                _focusedGemImage.rectTransform.localScale = Vector3.one;
                _focusedGemImage = null;
            }

            _focusedCell = cell;
            Vector2 center = CellCenter(row, col);

            if (_gemImages != null)
            {
                _focusedGemImage = _gemImages[row, col];
                if (_focusedGemImage != null)
                {
                    _focusedGemImage.rectTransform.localScale = new Vector3(FocusGemScale, FocusGemScale, 1f);
                }
            }

            if (_focusGlow != null)
            {
                RectTransform glowRt = _focusGlow.rectTransform;
                glowRt.anchoredPosition = center;
                _focusGlow.gameObject.SetActive(true);
                glowRt.SetAsLastSibling();
            }

            if (_selectionRing != null)
            {
                RectTransform ringRt = _selectionRing.rectTransform;
                ringRt.anchoredPosition = center;
                _selectionRing.gameObject.SetActive(true);
                ringRt.SetAsLastSibling();
            }

            if (_focusArrows != null && _focusArrows.Length == 4)
            {
                bool[] visible =
                {
                    row > 0,              // Up
                    row < BoardSize - 1,  // Down
                    col > 0,              // Left
                    col < BoardSize - 1   // Right
                };
                Vector2[] offsets =
                {
                    new Vector2(0f, FocusArrowOffset),
                    new Vector2(0f, -FocusArrowOffset),
                    new Vector2(-FocusArrowOffset, 0f),
                    new Vector2(FocusArrowOffset, 0f)
                };

                for (int i = 0; i < 4; i++)
                {
                    Image arrow = _focusArrows[i];
                    if (arrow == null)
                    {
                        continue;
                    }

                    if (visible[i])
                    {
                        RectTransform arrowRt = arrow.rectTransform;
                        arrowRt.anchoredPosition = center + offsets[i];
                        arrow.gameObject.SetActive(true);
                        arrowRt.SetAsLastSibling();
                    }
                    else
                    {
                        arrow.gameObject.SetActive(false);
                    }
                }
            }
        }

        /// <summary>Tat toan bo focus (vien, glow, scale, mui ten) tren board.</summary>
        public void ClearGemFocus()
        {
            if (_focusedGemImage != null)
            {
                _focusedGemImage.rectTransform.localScale = Vector3.one;
                _focusedGemImage = null;
            }

            _focusedCell = NoSelection;

            if (_focusGlow != null)
            {
                _focusGlow.gameObject.SetActive(false);
            }

            if (_selectionRing != null)
            {
                _selectionRing.gameObject.SetActive(false);
            }

            if (_focusArrows != null)
            {
                for (int i = 0; i < _focusArrows.Length; i++)
                {
                    if (_focusArrows[i] != null)
                    {
                        _focusArrows[i].gameObject.SetActive(false);
                    }
                }
            }
        }

        private bool TryScreenToBoardCell(PointerEventData eventData, out Vector2Int cell)
        {
            cell = NoSelection;
            if (boardArea == null || eventData == null)
            {
                return false;
            }

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    boardArea,
                    eventData.position,
                    eventData.pressEventCamera,
                    out Vector2 localPt))
            {
                return false;
            }

            // Goc luoi nam trong khung BoardFrame lui vao GridInset (Prompt 44).
            localPt.x -= GridInset;
            localPt.y += GridInset;

            float width = BoardSize * CellSize;
            float height = BoardSize * CellSize;
            if (localPt.x < 0f || localPt.x >= width || localPt.y > 0f || localPt.y <= -height)
            {
                return false;
            }

            int col = Mathf.Clamp(Mathf.FloorToInt(localPt.x / CellSize), 0, BoardSize - 1);
            int row = Mathf.Clamp(Mathf.FloorToInt(-localPt.y / CellSize), 0, BoardSize - 1);
            cell = new Vector2Int(row, col);
            return true;
        }

        /// <summary>
        /// Doi 2 vien ke nhau (x = hang, y = cot).
        /// - Uu tien kiem tra A+A+A (3 vien A xep hang/doc -> no 5x5) truoc A+A.
        /// - Neu ca 2 vien deu la vien dac biet (A+A, B+B, B+A, A+B) hoac 'a' la vien B keo sang vien thuong 'b' -> kich hoat ngay.
        /// - Doi thuong: khong co match -> doi ve cho cu, khong tinh luot, boss khong danh.
        /// </summary>
        public bool TrySwap(Vector2Int a, Vector2Int b)
        {
            if (IsBoardLocked || !isHeroTurn || !InBounds(a) || !InBounds(b) || !AreAdjacent(a, b))
            {
                return false;
            }

            // Kiem tra uu tien A+A+A (Thao chot 2026-12-04 08:29): neu doi tao thanh hang/doc 3 vien A -> no 5x5 (uu tien hon A+A).
            SwapBoardCells(_grid, _specials, a, b);
            bool formsTripleA = TryFindTripleALine(_specials, out _, out _);
            SwapBoardCells(_grid, _specials, a, b);

            if (!formsTripleA)
            {
                bool aSpecial = _specials[a.x, a.y] != SpecialKind.None;
                bool bSpecial = _specials[b.x, b.y] != SpecialKind.None;
                if ((aSpecial && bSpecial) || (_specials[a.x, a.y] == SpecialKind.B && !bSpecial))
                {
                    return ExecuteDirectSpecialAction(a, b);
                }
            }

            SwapBoardCells(_grid, _specials, a, b);
            if (!formsTripleA && FindMatches(_grid).Count == 0)
            {
                SwapBoardCells(_grid, _specials, a, b);
                RefreshAllGemViews();
                return false;
            }

            SwapGemViewObjects(a, b);

            if (ShouldAnimateFalls())
            {
                _isFalling = true;
                _fallCoroutine = StartCoroutine(ResolveSwapAndCascadeRoutine(a, b));
                return true;
            }

            _syncTurnHadHeroAtkDamage = false;
            RunCascadeLoop(a, b, startPassIndex: 0);
            ApplySyncNormalAttackGaiaIfNeeded();
            FinishHeroActionAndAdvanceTurn();
            return true;
        }

        private bool ExecuteDirectSpecialAction(Vector2Int from, Vector2Int to)
        {
            if (IsBoardLocked || !isHeroTurn || !InBounds(from) || !InBounds(to) || from == to)
            {
                return false;
            }

            StepResolutionResult directResult = ResolveDirectSpecialDrag(_grid, _specials, from, to);
            if (directResult.ClearedCells == null || directResult.ClearedCells.Count == 0)
            {
                return false;
            }

            if (ShouldAnimateFalls())
            {
                _isFalling = true;
                _fallCoroutine = StartCoroutine(ResolveDirectSpecialAndCascadeRoutine(directResult));
                return true;
            }

            _syncTurnHadHeroAtkDamage = false;
            ApplyStepResultEffects(directResult, passIndex: 0);
            CollapseAndRefillMask(directResult.ClearedCells);
            RefreshAllGemViews();

            // Cascade sau khi no van tinh match/bonus turn nhu thuong (Prompt 42 Viec 1(e)-(f)).
            RunCascadeLoop(NoSelection, NoSelection, startPassIndex: 1);
            ApplySyncNormalAttackGaiaIfNeeded();
            FinishHeroActionAndAdvanceTurn();
            return true;
        }

        private void RunCascadeLoop(Vector2Int swapA, Vector2Int swapB, int startPassIndex)
        {
            int pass = startPassIndex;
            while (pass < MaxCascadePasses)
            {
                bool isInitialSwap = (pass == 0);
                bool hasMatches = FindMatches(_grid).Count > 0;
                bool hasTripleA = TryFindTripleALine(_specials, out _, out _);
                if (!hasMatches && !hasTripleA)
                {
                    break;
                }

                StepResolutionResult step = ResolveBoardPass(_grid, _specials, swapA, swapB, isInitialSwap);
                if (step.ClearedCells.Count == 0)
                {
                    break;
                }

                ApplyStepResultEffects(step, pass);
                CollapseAndRefillMask(step.ClearedCells);
                RefreshAllGemViews();
                pass++;
            }
        }

        private IEnumerator ResolveSwapAndCascadeRoutine(Vector2Int swapA, Vector2Int swapB)
        {
            _deferAtkDamageForHeroAttack = true;
            _pendingHeroAtkDamage = 0;
            _pendingHeroAtkCrit = false;
            yield return RunCascadeLoopRoutine(swapA, swapB, startPassIndex: 0);
            int pendingAtkDamage = _pendingHeroAtkDamage;
            bool pendingAtkCrit = _pendingHeroAtkCrit;
            _deferAtkDamageForHeroAttack = false;
            _pendingHeroAtkDamage = 0;
            _pendingHeroAtkCrit = false;
            _isFalling = false;

            if (pendingAtkDamage > 0)
            {
                // Điểm móc 1 của bị động Gaia (Prompt 86): 1 hành động đòn đánh thường (gồm cả combo 3 nhát) chỉ tính 1 đòn.
                TryApplyGaiaPassiveOnHeroAttack(ref pendingAtkDamage, "NORMAL_ATTACK");
                _isCombatAnimating = true;
                yield return PlayHeroAttackRoutine(pendingAtkDamage, pendingAtkCrit);
            }

            _isCombatAnimating = true;
            yield return FinishHeroActionAndAdvanceTurnRoutine();
            _isCombatAnimating = false;
            _fallCoroutine = null;
        }

        private IEnumerator ResolveDirectSpecialAndCascadeRoutine(StepResolutionResult directResult)
        {
            _deferAtkDamageForHeroAttack = true;
            _pendingHeroAtkDamage = 0;
            _pendingHeroAtkCrit = false;

            // Chụp số lượng gem nổ trước khi CollapseAndRefillMask ghi đè _grid (Luật Prompt 89).
            ExplosionGemCounts explosionCounts = CaptureExplosionGemCounts(directResult, _grid);
            CollapseAndRefillMask(directResult.ClearedCells);
            List<ActiveGemFall> falls = PrepareColumnFallViews(directResult.ClearedCells);
            yield return AnimateFallsRoutine(falls);
            yield return WaitUntilAllGemsSettledRoutine();

            // Đợi tất cả gem rơi về đúng vị trí mới áp hiệu ứng và cập nhật HUD.
            ApplyStepResultEffects(directResult, passIndex: 0, explosionCounts);
            RefreshHud();
            RefreshAllGemViews();

            // Cascade sau khi no van tinh match/bonus turn nhu thuong (Prompt 42 Viec 1(e)-(f)).
            yield return RunCascadeLoopRoutine(NoSelection, NoSelection, startPassIndex: 1);
            int pendingAtkDamage = _pendingHeroAtkDamage;
            bool pendingAtkCrit = _pendingHeroAtkCrit;
            _deferAtkDamageForHeroAttack = false;
            _pendingHeroAtkDamage = 0;
            _pendingHeroAtkCrit = false;
            _isFalling = false;

            if (pendingAtkDamage > 0)
            {
                TryApplyGaiaPassiveOnHeroAttack(ref pendingAtkDamage, "NORMAL_ATTACK_SPECIAL");
                _isCombatAnimating = true;
                yield return PlayHeroAttackRoutine(pendingAtkDamage, pendingAtkCrit);
            }

            _isCombatAnimating = true;
            yield return FinishHeroActionAndAdvanceTurnRoutine();
            _isCombatAnimating = false;
            _fallCoroutine = null;
        }

        private IEnumerator RunCascadeLoopRoutine(Vector2Int swapA, Vector2Int swapB, int startPassIndex)
        {
            int pass = startPassIndex;
            while (pass < MaxCascadePasses)
            {
                bool isInitialSwap = (pass == 0);
                bool hasMatches = FindMatches(_grid).Count > 0;
                bool hasTripleA = TryFindTripleALine(_specials, out _, out _);
                if (!hasMatches && !hasTripleA)
                {
                    break;
                }

                StepResolutionResult step = ResolveBoardPass(_grid, _specials, swapA, swapB, isInitialSwap);
                if (step.ClearedCells.Count == 0)
                {
                    break;
                }

                // Chụp số lượng gem nổ trước khi CollapseAndRefillMask ghi đè _grid để giữ nguyên kết quả tính khi áp sau bước rơi (Luật Prompt 89).
                ExplosionGemCounts explosionCounts = CaptureExplosionGemCounts(step, _grid);

                CollapseAndRefillMask(step.ClearedCells);
                List<ActiveGemFall> falls = PrepareColumnFallViews(step.ClearedCells);
                yield return AnimateFallsRoutine(falls);
                yield return WaitUntilAllGemsSettledRoutine();

                // Luật Prompt 89: sau khi toàn bộ gem rơi đúng vị trí mới cộng hiệu ứng (ATK/DEF/RAGE/MANA/HEAL/bonus turn) và cập nhật HUD.
                ApplyStepResultEffects(step, pass, explosionCounts);
                RefreshHud();
                RefreshAllGemViews();
                pass++;
            }
        }

        // ===================================================================================
        // Skill API (Prompt 43) — controller skill (tren SkillBarPanel) goi vao; board controller KHONG goi nguoc lai.
        // ===================================================================================

        /// <summary>
        /// Tru No khi dung skill co energyKind = "No" trong SkillConfig (D02). Khong du No thi tra false, khong tru.
        /// </summary>
        public bool TrySpendRage(int amount)
        {
            if (amount < 0 || heroRage < amount)
            {
                return false;
            }

            heroRage -= amount;
            RefreshHud();
            return true;
        }

        /// <summary>
        /// Tru Mana khi dung skill co energyKind = "Mana" trong SkillConfig.
        /// Mana dung de dung skill (Thao chot 2026-12-04 10:25). Khong du Mana thi tra false, khong tru.
        /// </summary>
        public bool TrySpendMana(int amount)
        {
            if (amount < 0 || heroMana < amount)
            {
                return false;
            }

            heroMana -= amount;
            RefreshHud();
            return true;
        }

        /// <summary>
        /// Skill tru HP boss truc tiep (khong qua board). HP boss kep toi thieu 0;
        /// boss het HP thi dung dung logic thang da co (FinishHeroActionAndAdvanceTurn -> hien WinPanel, khoa board).
        /// </summary>
        public void ApplySkillDamage(int damage)
        {
            if (IsBoardLocked)
            {
                return;
            }

            int before = bossCurrentHp;
            bossCurrentHp = Mathf.Max(0, bossCurrentHp - Mathf.Max(0, damage));
            Debug.Log($"[Match3Board] SKILL damage {damage}, boss HP {before} -> {bossCurrentHp}");

            if (bossCurrentHp <= 0)
            {
                FinishHeroActionAndAdvanceTurn();
                return;
            }

            RefreshHud();
        }

        /// <summary>
        /// Thực thi kỹ năng chủ động gây sát thương của hero (Prompt 86):
        /// - Trọng Kích (ô 1): pha A tụ lực -> pha B chém từ trên xuống tại boss + ApplySkillDamage đồng bộ lúc chém -> chuyển lượt.
        /// - Đòn Quyết Định (ô 3): dùng hiệu ứng KiemVuSkillEffect (vortex tối + trụ sáng + mưa kiếm) -> ApplySkillDamage -> roll choáng 50% (1 lượt) -> chuyển lượt.
        /// </summary>
        public void ExecuteActiveHeroSkill(string skillId, int totalDamage, int stunChancePercent = 0, int stunDurationTurns = 0)
        {
            LastSkillStunSucceeded = false;

            // Điểm móc 2 của bị động Gaia (Prompt 86): kỹ năng gây sát thương trúng (damage > 0) tính 1 đòn; trượt (0) không đếm.
            if (totalDamage > 0)
            {
                TryApplyGaiaPassiveOnHeroAttack(ref totalDamage, $"SKILL:{skillId}");
            }

            if (string.Equals(skillId, TrongKichSkillId, System.StringComparison.OrdinalIgnoreCase))
            {
                if (Application.isPlaying && isActiveAndEnabled)
                {
                    Select(NoSelection);
                    _isCombatAnimating = true;
                    if (_skillTurnCoroutine != null)
                    {
                        StopCoroutine(_skillTurnCoroutine);
                    }
                    _skillTurnCoroutine = StartCoroutine(ExecuteTrongKichSkillRoutine(totalDamage));
                    return;
                }

                TriggerTrongKichSkillPresentation();
                ApplySkillDamage(totalDamage);
                EndHeroTurnAfterSkill();
                return;
            }

            ApplySkillDamage(totalDamage);
            TriggerHeroSkillPresentation(skillId);

            // Roll choáng sau khi gây sát thương (chỉ roll nếu boss còn sống và skill có tỉ lệ choáng).
            if (bossCurrentHp > 0 && stunChancePercent > 0 && stunDurationTurns > 0)
            {
                float roll = StunRandomProvider != null ? StunRandomProvider() : Random.value;
                bool stunned = RollStun(stunChancePercent, roll);
                LastSkillStunSucceeded = stunned;
                if (stunned)
                {
                    ApplyBossStun(stunDurationTurns);
                }
                Debug.Log($"[Match3Board] SKILL '{skillId}' stun roll={roll:0.000} vs {stunChancePercent}% -> stunned={stunned}");
            }

            EndHeroTurnAfterSkill();
        }

        /// <summary>
        /// Chọn ngẫu nhiên [minCount..maxCount] ô kim cương THƯỜNG (loại trừ gem đặc biệt A/B trong specials).
        /// Quy tắc validation: trả về tập rỗng nếu specials null hoặc không có ô thường hợp lệ; tự kẹp theo số ô thường còn lại.
        /// </summary>
        public static HashSet<Vector2Int> SelectRandomNormalCells(
            SpecialKind[,] specials,
            int minCount,
            int maxCount,
            System.Func<int, int, int> randomRange = null)
        {
            HashSet<Vector2Int> result = new HashSet<Vector2Int>();
            if (specials == null)
            {
                return result;
            }

            int rows = specials.GetLength(0);
            int cols = specials.GetLength(1);
            List<Vector2Int> candidates = new List<Vector2Int>(rows * cols);
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (specials[r, c] == SpecialKind.None)
                    {
                        candidates.Add(new Vector2Int(r, c));
                    }
                }
            }

            if (candidates.Count == 0)
            {
                return result;
            }

            int lo = Mathf.Max(0, Mathf.Min(minCount, maxCount));
            int hi = Mathf.Max(lo, maxCount);
            System.Func<int, int, int> rng = randomRange ?? ((minInc, maxExc) => Random.Range(minInc, maxExc));
            int targetCount = Mathf.Min(candidates.Count, rng(lo, hi + 1));

            for (int i = 0; i < targetCount; i++)
            {
                int pick = rng(i, candidates.Count);
                Vector2Int chosen = candidates[pick];
                candidates[pick] = candidates[i];
                candidates[i] = chosen;
                result.Add(chosen);
            }

            return result;
        }

        /// <summary>
        /// Thực thi Skill 2 — Không Khoan Nhượng (Prompt 86):
        /// triệt tiêu ngẫu nhiên 4–6 gem thường (không tính vào mana/nộ/hp/def/atk) -> rơi & refill + cascade bình thường ->
        /// áp buff +50 Atk trong 3 lượt (ghi đè, không cộng dồn) -> kết thúc lượt hero.
        /// </summary>
        public void ExecuteActiveHeroGemDestroyBuffSkill(
            string skillId,
            int destroyGemMin,
            int destroyGemMax,
            int buffAtkFlat,
            int buffDurationTurns,
            Sprite buffIcon = null)
        {
            if (IsBoardLocked)
            {
                return;
            }

            if (Application.isPlaying && isActiveAndEnabled)
            {
                Select(NoSelection);
                _isCombatAnimating = true;
                if (_skillTurnCoroutine != null)
                {
                    StopCoroutine(_skillTurnCoroutine);
                }
                _skillTurnCoroutine = StartCoroutine(ExecuteKhongKhoanNhuongSkillRoutine(
                    skillId,
                    destroyGemMin,
                    destroyGemMax,
                    buffAtkFlat,
                    buffDurationTurns,
                    buffIcon));
                return;
            }

            // Nhánh đồng bộ (không play animation): xóa gem thường -> refill -> cascade -> áp buff -> chuyển lượt.
            HashSet<Vector2Int> destroyed = SelectRandomNormalCells(_specials, destroyGemMin, destroyGemMax);
            LastSkillDestroyedGemCount = destroyed.Count;
            if (destroyed.Count > 0)
            {
                // Gem bị xóa trực tiếp bởi Không Khoan Nhượng KHÔNG tính vào mana/nộ/hp/def tích lũy (chỉ gem match mới tính).
                CollapseAndRefillMask(destroyed);
                RefreshAllGemViews();
                _syncTurnHadHeroAtkDamage = false;
                RunCascadeLoop(NoSelection, NoSelection, startPassIndex: 1);
                ApplySyncNormalAttackGaiaIfNeeded();
            }
            else
            {
                Debug.LogWarning($"[Match3Board] SKILL '{skillId}': không còn gem thường để triệt tiêu — vẫn áp buff Atk.");
            }

            ApplyHeroAtkBuff(buffAtkFlat, buffDurationTurns, buffIcon);
            EndHeroTurnAfterSkill();
        }

        private IEnumerator ExecuteKhongKhoanNhuongSkillRoutine(
            string skillId,
            int destroyGemMin,
            int destroyGemMax,
            int buffAtkFlat,
            int buffDurationTurns,
            Sprite buffIcon)
        {
            HashSet<Vector2Int> destroyed = SelectRandomNormalCells(_specials, destroyGemMin, destroyGemMax);
            LastSkillDestroyedGemCount = destroyed.Count;

            _deferAtkDamageForHeroAttack = true;
            _pendingHeroAtkDamage = 0;
            _pendingHeroAtkCrit = false;

            if (destroyed.Count > 0)
            {
                Debug.Log($"[Match3Board] SKILL '{skillId}': triệt tiêu ngẫu nhiên {destroyed.Count} gem thường (không tính tài nguyên).");
                // Hiệu ứng nhấp nháy thu nhỏ nhanh trên các viên gem bị triệt tiêu (dùng lại view gem sẵn có, không vẽ VFX mới).
                yield return AnimateDestroyedGemsPopRoutine(destroyed, 0.16f);

                // Gem bị xóa bởi skill 2 KHÔNG tính vào mana/nộ/hp/def tích lũy (chỉ gem match/cascade mới tính).
                CollapseAndRefillMask(destroyed);
                List<ActiveGemFall> falls = PrepareColumnFallViews(destroyed);
                yield return AnimateFallsRoutine(falls);
                yield return WaitUntilAllGemsSettledRoutine();
                RefreshAllGemViews();

                // Cascade sinh ra từ gem rơi xử lý như cascade thường (kể cả bonus turn và đòn đánh thường nếu match đỏ).
                yield return RunCascadeLoopRoutine(NoSelection, NoSelection, startPassIndex: 1);
            }
            else
            {
                Debug.LogWarning($"[Match3Board] SKILL '{skillId}': board không đủ gem thường (0 ô thường) — vẫn áp buff Atk.");
            }

            // Áp buff +50 Atk trong 3 lượt sau khi xóa gem + refill.
            ApplyHeroAtkBuff(buffAtkFlat, buffDurationTurns, buffIcon);

            int pendingAtkDamage = _pendingHeroAtkDamage;
            bool pendingAtkCrit = _pendingHeroAtkCrit;
            _deferAtkDamageForHeroAttack = false;
            _pendingHeroAtkDamage = 0;
            _pendingHeroAtkCrit = false;

            if (pendingAtkDamage > 0)
            {
                TryApplyGaiaPassiveOnHeroAttack(ref pendingAtkDamage, "CASCADE_AFTER_SKILL2");
                yield return PlayHeroAttackRoutine(pendingAtkDamage, pendingAtkCrit);
            }

            yield return FinishHeroActionAndAdvanceTurnRoutine();
            _isCombatAnimating = false;
            _skillTurnCoroutine = null;
        }

        private IEnumerator AnimateDestroyedGemsPopRoutine(HashSet<Vector2Int> cells, float duration)
        {
            if (_gemImages == null || cells == null || cells.Count == 0 || duration <= 0f)
            {
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float scale = Mathf.Lerp(1.18f, 0.15f, t);
                foreach (Vector2Int p in cells)
                {
                    if (InBounds(p) && _gemImages[p.x, p.y] != null)
                    {
                        _gemImages[p.x, p.y].rectTransform.localScale = new Vector3(scale, scale, 1f);
                    }
                }
                yield return null;
            }

            foreach (Vector2Int p in cells)
            {
                if (InBounds(p) && _gemImages[p.x, p.y] != null)
                {
                    _gemImages[p.x, p.y].rectTransform.localScale = Vector3.one;
                }
            }
        }

        /// <summary>
        /// Áp buff cộng thẳng Atk cho hero trong N lượt (đếm cả lượt hero + lượt boss).
        /// TẠM (Prompt 86) — Thao chỉnh sau Play-test: bấm lại khi còn lượt sẽ ghi đè (refresh), không cộng dồn.
        /// </summary>
        public void ApplyHeroAtkBuff(int flatBonus, int durationTurns, Sprite buffIcon = null)
        {
            if (flatBonus <= 0 || durationTurns <= 0)
            {
                return;
            }

            // TẠM (Prompt 86) — ghi đè, không cộng dồn
            heroAtkBuffFlat = flatBonus;
            heroAtkBuffRemainingTurns = Mathf.Max(1, durationTurns);
            _heroAtkBuffGrantedTurn = turnCount;
            if (buffIcon != null)
            {
                _heroAtkBuffIconSprite = buffIcon;
            }

            Debug.Log($"[Match3Board] SKILL buff Atk +{heroAtkBuffFlat} (EffectiveAtk={EffectiveHeroAttack}) trong {heroAtkBuffRemainingTurns} lượt (castTurn={turnCount})");
            RefreshHeroBuffRowUI();
            RefreshHud();
        }

        /// <summary>
        /// Kiểm tra xác suất choáng (0..100%) theo giá trị roll [0, 1).
        /// </summary>
        public static bool RollStun(int stunChancePercent, float roll01)
        {
            if (stunChancePercent <= 0)
            {
                return false;
            }
            if (stunChancePercent >= 100)
            {
                return true;
            }

            return roll01 * 100f < stunChancePercent;
        }

        /// <summary>
        /// Áp trạng thái choáng cho boss trong N lượt (không cộng dồn) và hiển thị nhãn TẠM "CHOÁNG" trên đầu boss.
        /// </summary>
        public void ApplyBossStun(int durationTurns)
        {
            if (durationTurns <= 0)
            {
                return;
            }

            bossStunRemainingTurns = Mathf.Max(1, durationTurns);
            RefreshBossStunLabel();
            Debug.Log($"[Match3Board] BOSS STUNNED ({bossStunRemainingTurns} lượt) — lượt tiếp theo sẽ bỏ qua boss và chuyển cho hero.");
        }

        /// <summary>
        /// Đếm ngược buff Atk ở đầu mỗi lượt mới (đếm cả lượt hero + lượt boss, cùng cách đếm với khiên).
        /// </summary>
        private void TickHeroAtkBuffOnTurnStarted()
        {
            if (heroAtkBuffFlat <= 0 || heroAtkBuffRemainingTurns <= 0)
            {
                heroAtkBuffFlat = 0;
                heroAtkBuffRemainingTurns = 0;
                _heroAtkBuffGrantedTurn = -1;
                RefreshHeroBuffRowUI();
                return;
            }

            // Lượt ngay sau lượt cast (turnCount == _heroAtkBuffGrantedTurn + 1) là lượt hiệu lực đầu tiên.
            if (_heroAtkBuffGrantedTurn >= 0 && turnCount <= _heroAtkBuffGrantedTurn + 1)
            {
                RefreshHeroBuffRowUI();
                return;
            }

            heroAtkBuffRemainingTurns = Mathf.Max(0, heroAtkBuffRemainingTurns - 1);
            if (heroAtkBuffRemainingTurns <= 0)
            {
                int expiredBonus = heroAtkBuffFlat;
                heroAtkBuffFlat = 0;
                _heroAtkBuffGrantedTurn = -1;
                Debug.Log($"[Match3Board] Turn {turnCount}: Hero Atk buff EXPIRED (+{expiredBonus} -> 0, EffectiveAtk={EffectiveHeroAttack})");
            }

            RefreshHeroBuffRowUI();
        }

        /// <summary>
        /// Tìm SkillConfig bị động Sức Mạnh Của Gaia trong danh sách skill của hero (đọc từ asset, không hardcode số).
        /// </summary>
        private SkillConfig FindGaiaPassiveConfig()
        {
            if (heroConfig == null || heroConfig.skills == null)
            {
                return null;
            }

            for (int i = 0; i < heroConfig.skills.Count; i++)
            {
                SkillConfig sk = heroConfig.skills[i];
                if (sk != null && sk.isPassive && sk.passiveEveryNthAttack > 0 && sk.passiveBonusAtkPercent > 0f)
                {
                    return sk;
                }
            }

            return null;
        }

        /// <summary>
        /// Móc đếm đòn bị động Sức Mạnh Của Gaia:
        /// - Chỉ đếm hành động tấn công gây sát thương của hero chính (baseDamage > 0); đòn trượt (0) và đòn của Isaiah không đếm.
        /// - Đúng đòn thứ N (3, 6, 9...) cộng thêm % Atk hiện tại (tính qua CalculateSkillDamage chịu Def boss) và lóe sáng vàng hero.
        /// </summary>
        private bool TryApplyGaiaPassiveOnHeroAttack(ref int totalDamage, string sourceTag)
        {
            if (totalDamage <= 0)
            {
                return false;
            }

            SkillConfig gaia = FindGaiaPassiveConfig();
            if (gaia == null || stageConfig == null || stageConfig.boss == null)
            {
                return false;
            }

            _heroDamagingAttackCount++;
            if (_heroDamagingAttackCount % gaia.passiveEveryNthAttack != 0)
            {
                return false;
            }

            int effectiveBossDef = stageConfig.boss.defense + bossTempDefenseBonus;
            int bonusDamage = Match3SkillController.CalculateSkillDamage(
                gaia.passiveBonusAtkPercent,
                EffectiveHeroAttack,
                effectiveBossDef,
                heroConfig.pen);

            totalDamage += bonusDamage;
            _gaiaTriggerCount++;
            _lastGaiaBonusDamage = bonusDamage;
            TriggerGaiaHeroFlash();
            Debug.Log($"[Match3Board] GAIA PASSIVE TRIGGERED ({sourceTag}, attack #{_heroDamagingAttackCount}): +{gaia.passiveBonusAtkPercent:0.##}% Atk ({EffectiveHeroAttack}) -> +{bonusDamage} dmg (total={totalDamage})");
            return true;
        }

        private void ApplySyncNormalAttackGaiaIfNeeded()
        {
            if (!_syncTurnHadHeroAtkDamage || bossCurrentHp <= 0)
            {
                return;
            }

            _syncTurnHadHeroAtkDamage = false;
            int extra = 1;
            int beforeBase = extra;
            if (TryApplyGaiaPassiveOnHeroAttack(ref extra, "NORMAL_ATTACK_SYNC"))
            {
                int bonus = extra - beforeBase;
                if (bonus > 0)
                {
                    bossCurrentHp = Mathf.Max(0, bossCurrentHp - bonus);
                    RefreshHud();
                }
            }
        }

        /// <summary>
        /// Hiệu ứng TẠM (Prompt 86): lóe sáng vàng ngắn trên hero khi bị động Sức Mạnh Của Gaia kích hoạt.
        /// Dùng MaterialPropertyBlock để không tạo Material mới.
        /// </summary>
        private void TriggerGaiaHeroFlash()
        {
            _lastGaiaFlashTime = Time.time;
            if (!Application.isPlaying || !isActiveAndEnabled || heroRoot == null)
            {
                return;
            }

            if (_gaiaFlashCoroutine != null)
            {
                StopCoroutine(_gaiaFlashCoroutine);
            }
            _gaiaFlashCoroutine = StartCoroutine(PlayGaiaHeroFlashRoutine());
        }

        private IEnumerator PlayGaiaHeroFlashRoutine()
        {
            Renderer[] renderers = heroRoot.GetComponentsInChildren<Renderer>(true);
            if (renderers == null || renderers.Length == 0)
            {
                _gaiaFlashCoroutine = null;
                yield break;
            }

            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            Color goldTint = new Color(1.0f, 0.88f, 0.35f, 1.0f);
            Color goldEmission = new Color(0.85f, 0.65f, 0.12f, 1.0f);

            const float flashDuration = 0.26f;
            float elapsed = 0f;
            while (elapsed < flashDuration)
            {
                elapsed += Time.deltaTime;
                float pulse = Mathf.Sin(Mathf.Clamp01(elapsed / flashDuration) * Mathf.PI);
                for (int i = 0; i < renderers.Length; i++)
                {
                    Renderer r = renderers[i];
                    if (r == null) continue;
                    r.GetPropertyBlock(mpb);
                    mpb.SetColor(BaseColorPropertyId, Color.Lerp(Color.white, goldTint, pulse));
                    mpb.SetColor(ColorPropertyId, Color.Lerp(Color.white, goldTint, pulse));
                    mpb.SetColor(EmissionColorPropertyId, goldEmission * pulse);
                    r.SetPropertyBlock(mpb);
                }
                yield return null;
            }

            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                {
                    renderers[i].SetPropertyBlock(null);
                }
            }

            _gaiaFlashCoroutine = null;
        }

        /// <summary>
        /// Cập nhật ô icon buff Atk (vuông 44px + số lượt còn lại) trong hàng BuffRow_Hero dưới thanh Nộ.
        /// </summary>
        private void RefreshHeroBuffRowUI()
        {
            if (heroBuffRow == null)
            {
                GameObject found = GameObject.Find("BuffRow_Hero");
                if (found != null)
                {
                    heroBuffRow = found.GetComponent<RectTransform>();
                }
            }

            if (heroBuffRow == null)
            {
                return;
            }

            bool active = heroAtkBuffFlat > 0 && heroAtkBuffRemainingTurns > 0;
            if (!active)
            {
                if (_atkBuffSlotGo != null)
                {
                    _atkBuffSlotGo.SetActive(false);
                }
                return;
            }

            if (_atkBuffSlotGo == null)
            {
                _atkBuffSlotGo = new GameObject("BuffIcon_Atk", typeof(RectTransform), typeof(Image));
                _atkBuffSlotGo.layer = heroBuffRow.gameObject.layer;
                _atkBuffSlotGo.transform.SetParent(heroBuffRow, false);

                RectTransform slotRt = _atkBuffSlotGo.GetComponent<RectTransform>();
                slotRt.anchorMin = new Vector2(0f, 1f);
                slotRt.anchorMax = new Vector2(0f, 1f);
                slotRt.pivot = new Vector2(0f, 1f);
                slotRt.anchoredPosition = new Vector2(0f, 0f);
                slotRt.sizeDelta = new Vector2(44f, 44f);

                Image bgImg = _atkBuffSlotGo.GetComponent<Image>();
                bgImg.color = new Color(0.95f, 0.78f, 0.25f, 1f);
                bgImg.raycastTarget = false;

                GameObject iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                iconGo.layer = heroBuffRow.gameObject.layer;
                iconGo.transform.SetParent(_atkBuffSlotGo.transform, false);
                RectTransform iconRt = iconGo.GetComponent<RectTransform>();
                iconRt.anchorMin = Vector2.zero;
                iconRt.anchorMax = Vector2.one;
                iconRt.offsetMin = new Vector2(3f, 3f);
                iconRt.offsetMax = new Vector2(-3f, -3f);
                _atkBuffIconImage = iconGo.GetComponent<Image>();
                _atkBuffIconImage.preserveAspect = true;
                _atkBuffIconImage.raycastTarget = false;

                GameObject badgeGo = new GameObject("TurnsText", typeof(RectTransform), typeof(TextMeshProUGUI));
                badgeGo.layer = heroBuffRow.gameObject.layer;
                badgeGo.transform.SetParent(_atkBuffSlotGo.transform, false);
                RectTransform badgeRt = badgeGo.GetComponent<RectTransform>();
                badgeRt.anchorMin = new Vector2(1f, 0f);
                badgeRt.anchorMax = new Vector2(1f, 0f);
                badgeRt.pivot = new Vector2(1f, 0f);
                badgeRt.anchoredPosition = new Vector2(-2f, 1f);
                badgeRt.sizeDelta = new Vector2(28f, 22f);

                _atkBuffTurnsText = badgeGo.GetComponent<TextMeshProUGUI>();
                if (turnCountText != null && turnCountText.font != null)
                {
                    _atkBuffTurnsText.font = turnCountText.font;
                }
                _atkBuffTurnsText.fontSize = 18f;
                _atkBuffTurnsText.fontStyle = FontStyles.Bold;
                _atkBuffTurnsText.color = Color.white;
                _atkBuffTurnsText.alignment = TextAlignmentOptions.BottomRight;
                _atkBuffTurnsText.raycastTarget = false;
            }

            if (_atkBuffIconImage != null)
            {
                _atkBuffIconImage.sprite = _heroAtkBuffIconSprite;
                _atkBuffIconImage.color = _heroAtkBuffIconSprite != null ? Color.white : new Color(0.95f, 0.45f, 0.2f, 1f);
            }

            if (_atkBuffTurnsText != null)
            {
                _atkBuffTurnsText.text = heroAtkBuffRemainingTurns.ToString();
            }

            _atkBuffSlotGo.SetActive(true);
            _atkBuffSlotGo.transform.SetAsLastSibling();
        }

        /// <summary>
        /// Hiển thị/ẩn nhãn TẠM "CHOÁNG" phía trên boss khi boss đang bị choáng bởi Skill 3 Đòn Quyết Định.
        /// </summary>
        private void RefreshBossStunLabel()
        {
            bool visible = bossCurrentHp > 0 && (bossStunRemainingTurns > 0 || _showBossStunLabelThisHeroTurn);
            if (!visible)
            {
                if (_bossStunLabel != null)
                {
                    _bossStunLabel.gameObject.SetActive(false);
                }
                return;
            }

            if (_bossStunLabel == null)
            {
                Transform parent = bossNameText != null ? bossNameText.transform.parent : (boardArea != null ? boardArea.parent : transform);
                GameObject go = new GameObject("BossStunLabel_Temp", typeof(RectTransform), typeof(TextMeshProUGUI));
                go.layer = parent.gameObject.layer;
                go.transform.SetParent(parent, false);

                RectTransform rt = go.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = bossNameText != null
                    ? new Vector2(bossNameText.rectTransform.anchoredPosition.x, bossNameText.rectTransform.anchoredPosition.y - 44f)
                    : new Vector2(-240f, -240f);
                rt.sizeDelta = new Vector2(240f, 44f);

                _bossStunLabel = go.GetComponent<TextMeshProUGUI>();
                if (bossNameText != null && bossNameText.font != null)
                {
                    _bossStunLabel.font = bossNameText.font;
                }
                else if (turnCountText != null && turnCountText.font != null)
                {
                    _bossStunLabel.font = turnCountText.font;
                }
                _bossStunLabel.text = "CHOÁNG";
                _bossStunLabel.fontSize = 32f;
                _bossStunLabel.fontStyle = FontStyles.Bold;
                _bossStunLabel.color = new Color(1.0f, 0.86f, 0.22f, 1.0f);
                _bossStunLabel.alignment = TextAlignmentOptions.Center;
                _bossStunLabel.raycastTarget = false;
            }

            _bossStunLabel.text = "CHOÁNG";
            _bossStunLabel.gameObject.SetActive(true);
            _bossStunLabel.transform.SetAsLastSibling();
        }

        private IEnumerator ExecuteTrongKichSkillRoutine(int totalDamage)
        {
            float totalDur = trongKichEffectDuration > 0f ? trongKichEffectDuration : TrongKichSkillEffect.DefaultDurationSeconds;
            float chargeDur = Mathf.Clamp(trongKichChargeSeconds, 0f, totalDur * 0.75f);

            TriggerTrongKichSkillPresentation();

            if (chargeDur > 0f)
            {
                yield return new WaitForSeconds(chargeDur);
            }

            _isCombatAnimating = false;
            ApplySkillDamage(totalDamage);
            if (bossCurrentHp <= 0)
            {
                float remainAfterKill = Mathf.Max(0f, totalDur - chargeDur);
                if (remainAfterKill > 0f)
                {
                    yield return new WaitForSeconds(remainAfterKill);
                }
                ResetHeroStanceIfAlive();
                _skillTurnCoroutine = null;
                yield break;
            }

            _isCombatAnimating = true;
            float remain = Mathf.Max(0f, totalDur - chargeDur);
            if (remain > 0f)
            {
                yield return new WaitForSeconds(remain);
            }

            ResetHeroStanceIfAlive();
            yield return FinishHeroActionAndAdvanceTurnRoutine();
            _isCombatAnimating = false;
            _skillTurnCoroutine = null;
        }

        public TrongKichSkillEffect TriggerTrongKichSkillPresentation()
        {
            float totalDur = trongKichEffectDuration > 0f ? trongKichEffectDuration : TrongKichSkillEffect.DefaultDurationSeconds;
            float chargeDur = Mathf.Clamp(trongKichChargeSeconds, 0f, totalDur * 0.75f);

            Animator animator = ResolveHeroAnimator();
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.Play(HeroSkill2StateName, 0, 0f);
                animator.Update(0f);
            }

            Vector3 heroHomePos = heroRoot != null ? heroRoot.position : Vector3.zero;
            Vector3 heroEffectPos = ResolveHeroEffectWorldPosition(0.35f);
            Vector3 bossHitPos = ResolveBossHitWorldPosition(heroHomePos, 0.40f);

            return TrongKichSkillEffect.Spawn(
                heroEffectPos,
                bossHitPos,
                trongKichAuraSprite,
                trongKichSwordGlowSprite,
                trongKichHeavySlashSprite,
                trongKichImpactFlashSprite,
                totalDur,
                chargeDur,
                trongKichEffectScale,
                Camera.main);
        }

        /// <summary>
        /// Cong khien cua skill phong thu (Prompt 66 — Ho The) vao heroShield hien co va dat lai hen gio luot cho toan bo khien.
        /// </summary>
        public void ApplyHeroShieldSkill(int shieldAmount, int durationTurns)
        {
            if (IsBoardLocked || shieldAmount <= 0)
            {
                return;
            }

            int shieldBefore = heroShield;
            heroShield += shieldAmount;
            heroShieldRemainingTurns = Mathf.Max(1, durationTurns);
            _heroShieldGrantedTurn = turnCount;
            Debug.Log($"[Match3Board] SKILL shield +{shieldAmount} ({shieldBefore} -> {heroShield}), remainingTurns={heroShieldRemainingTurns} (castTurn={turnCount})");
            RefreshHud();
        }

        /// <summary>
        /// Thuc thi skill tao khien chu dong cua hero (Prompt 66 — Ho The):
        /// - Pha A (0.0s .. ~0.7s): mua anh sang vang do xuong quanh hero + animation Skill3-1.
        /// - Pha B (~0.7s .. ~1.2s): hero dap manh kiem xuong dat (Skill3-3 + song xung kich) + kich hoat khien ngay luc dap -> chuyen luot.
        /// </summary>
        public void ExecuteActiveHeroShieldSkill(string skillId, int shieldAmount, int durationTurns)
        {
            if (string.Equals(skillId, HoTheSkillId, System.StringComparison.OrdinalIgnoreCase))
            {
                if (Application.isPlaying && isActiveAndEnabled)
                {
                    Select(NoSelection);
                    _isCombatAnimating = true;
                    if (_skillTurnCoroutine != null)
                    {
                        StopCoroutine(_skillTurnCoroutine);
                    }
                    _skillTurnCoroutine = StartCoroutine(ExecuteHoTheSkillRoutine(shieldAmount, durationTurns));
                    return;
                }

                TriggerHoTheSkillPresentation();
                ApplyHeroShieldSkill(shieldAmount, durationTurns);
                EndHeroTurnAfterSkill();
                return;
            }

            ApplyHeroShieldSkill(shieldAmount, durationTurns);
            EndHeroTurnAfterSkill();
        }

        private IEnumerator ExecuteHoTheSkillRoutine(int shieldAmount, int durationTurns)
        {
            float totalDur = hoTheEffectDuration > 0f ? hoTheEffectDuration : HoTheSkillEffect.DefaultDurationSeconds;
            float rainDur = Mathf.Clamp(hoTheRainSeconds, 0f, totalDur * 0.78f);

            TriggerHoTheSkillPresentation();

            if (rainDur > 0f)
            {
                yield return new WaitForSeconds(rainDur);
            }

            Animator animator = ResolveHeroAnimator();
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.Play(HeroSkill3SlamStateName, 0, 0f);
                animator.Update(0f);
            }

            _isCombatAnimating = false;
            ApplyHeroShieldSkill(shieldAmount, durationTurns);
            _isCombatAnimating = true;

            float remain = Mathf.Max(0f, totalDur - rainDur);
            if (remain > 0f)
            {
                yield return new WaitForSeconds(remain);
            }

            ResetHeroStanceIfAlive();
            yield return FinishHeroActionAndAdvanceTurnRoutine();
            _isCombatAnimating = false;
            _skillTurnCoroutine = null;
        }

        public HoTheSkillEffect TriggerHoTheSkillPresentation()
        {
            float totalDur = hoTheEffectDuration > 0f ? hoTheEffectDuration : HoTheSkillEffect.DefaultDurationSeconds;
            float rainDur = Mathf.Clamp(hoTheRainSeconds, 0f, totalDur * 0.78f);

            Animator animator = ResolveHeroAnimator();
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.Play(HeroSkill3StateName, 0, 0f);
                animator.Update(0f);
            }

            Vector3 heroEffectPos = ResolveHeroEffectWorldPosition(0.35f);
            Vector3 heroGroundPos = ResolveHeroGroundWorldPosition(0.35f);

            return HoTheSkillEffect.Spawn(
                heroEffectPos,
                heroGroundPos,
                hoTheLightRainSprite,
                hoTheLightMotesSprite,
                hoTheGroundCrackSprite,
                hoTheShockwaveSprite,
                totalDur,
                rainDur,
                hoTheEffectScale,
                Camera.main);
        }

        private Vector3 ResolveHeroGroundWorldPosition(float towardsCameraOffset)
        {
            if (heroRoot == null)
            {
                return Vector3.zero;
            }

            Vector3 ground = heroRoot.position;
            Camera cam = Camera.main;
            Vector3 toCam = cam != null
                ? (cam.transform.position - ground).normalized
                : Vector3.forward;
            return ground + toCam * towardsCameraOffset;
        }

        private Vector3 ResolveHeroEffectWorldPosition(float towardsCameraOffset)
        {
            if (heroRoot == null)
            {
                return Vector3.zero;
            }

            Renderer heroRenderer = heroRoot.GetComponentInChildren<Renderer>();
            Vector3 center = heroRenderer != null
                ? heroRenderer.bounds.center
                : heroRoot.position + Vector3.up * 0.85f;
            Camera cam = Camera.main;
            Vector3 toCam = cam != null
                ? (cam.transform.position - center).normalized
                : Vector3.forward;
            return center + toCam * towardsCameraOffset;
        }

        private void ResetHeroStanceIfAlive()
        {
            if (heroCurrentHp <= 0)
            {
                return;
            }

            Animator animator = ResolveHeroAnimator();
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.Play(HeroStanceStateName, 0, 0f);
                animator.Update(0f);
            }
        }

        /// <summary>
        /// Phát animation Skill1 của hero và spawn hiệu ứng KiemVuSkillEffect tại boss.
        /// Prompt 86: hieu ung nay nay dung cho Don Quyet Dinh (o 3), khong con la Kiem Vu.
        /// </summary>
        public KiemVuSkillEffect TriggerHeroSkillPresentation(string skillId)
        {
            if (!string.Equals(skillId, DonQuyetDinhSkillId, System.StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            float duration = kiemVuEffectDuration > 0f ? kiemVuEffectDuration : KiemVuSkillEffect.DefaultDurationSeconds;
            Animator animator = ResolveHeroAnimator();
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.Play(HeroSkill1StateName, 0, 0f);
                animator.Update(0f);
            }

            Vector3 heroHomePos = heroRoot != null ? heroRoot.position : Vector3.zero;
            Vector3 hitPos = ResolveBossHitWorldPosition(heroHomePos, 0.40f);
            KiemVuSkillEffect fx = KiemVuSkillEffect.Spawn(
                hitPos,
                kiemVuSwordRainSprite,
                kiemVuVortexSprite,
                kiemVuPillarSprite,
                duration,
                kiemVuEffectScale,
                Camera.main);

            if (Application.isPlaying && isActiveAndEnabled)
            {
                _pendingSkillEffectWaitSeconds = duration;
                if (_heroSkillStanceCoroutine != null)
                {
                    StopCoroutine(_heroSkillStanceCoroutine);
                }
                _heroSkillStanceCoroutine = StartCoroutine(RestoreHeroStanceAfterSkillRoutine(duration));
            }

            return fx;
        }

        private Animator ResolveHeroAnimator()
        {
            if (heroRoot == null)
            {
                return null;
            }

            Animator anim = heroRoot.GetComponent<Animator>();
            if (anim == null)
            {
                anim = heroRoot.GetComponentInChildren<Animator>();
            }
            return anim;
        }

        private IEnumerator RestoreHeroStanceAfterSkillRoutine(float delaySeconds)
        {
            if (delaySeconds > 0f)
            {
                yield return new WaitForSeconds(delaySeconds);
            }

            if (heroCurrentHp > 0)
            {
                Animator animator = ResolveHeroAnimator();
                if (animator != null && animator.runtimeAnimatorController != null)
                {
                    animator.Play(HeroStanceStateName, 0, 0f);
                    animator.Update(0f);
                }
            }

            _heroSkillStanceCoroutine = null;
        }

        /// <summary>
        /// Ket thuc luot hero sau khi dung skill (skill la 1 lan di cua hero — Prompt 43 Quyet dinh (6)):
        /// goi dung logic chuyen luot da co (bonus turn neu con, neu khong thi boss danh tra).
        /// </summary>
        public void EndHeroTurnAfterSkill()
        {
            if (IsBoardLocked)
            {
                _pendingSkillEffectWaitSeconds = 0f;
                return;
            }

            Select(NoSelection);
            if (ShouldAnimateBossTurn() || (Application.isPlaying && isActiveAndEnabled && _pendingSkillEffectWaitSeconds > 0f))
            {
                _isCombatAnimating = true;
                _skillTurnCoroutine = StartCoroutine(EndSkillTurnRoutine());
                return;
            }

            _pendingSkillEffectWaitSeconds = 0f;
            FinishHeroActionAndAdvanceTurn();
        }

        private bool ShouldAnimateBossTurn()
        {
            return Application.isPlaying && isActiveAndEnabled && bossTurnDelaySeconds > 0f;
        }

        private IEnumerator EndSkillTurnRoutine()
        {
            if (_pendingSkillEffectWaitSeconds > 0f)
            {
                float wait = _pendingSkillEffectWaitSeconds;
                _pendingSkillEffectWaitSeconds = 0f;
                yield return new WaitForSeconds(wait);
                if (heroCurrentHp > 0)
                {
                    Animator animator = ResolveHeroAnimator();
                    if (animator != null && animator.runtimeAnimatorController != null)
                    {
                        animator.Play(HeroStanceStateName, 0, 0f);
                        animator.Update(0f);
                    }
                }
            }

            yield return FinishHeroActionAndAdvanceTurnRoutine();
            _isCombatAnimating = false;
            _skillTurnCoroutine = null;
        }

        private IEnumerator FinishHeroActionAndAdvanceTurnRoutine()
        {
            if (bossCurrentHp <= 0)
            {
                _showBossStunLabelThisHeroTurn = false;
                bossStunRemainingTurns = 0;
                RefreshBossStunLabel();
                HandleHeroWin();
                yield break;
            }

            // Nếu vừa kết thúc lượt thưởng do choáng trước đó, tắt nhãn choáng cũ trước khi xét lượt mới.
            _showBossStunLabelThisHeroTurn = false;

            // Bonus turn (Thao chot 2026-12-04 08:18 + 10:25): chi tu match >3 vien (lan doi dau hay cascade), khong tu kich hoat dac biet.
            if (bonusTurns > 0)
            {
                RefreshBossStunLabel();
                ApplyHeroBonusTurn();
                EnsurePlayableBoardAndRefresh();
                yield break;
            }

            // Boss đang bị choáng (Skill 3 Đòn Quyết Định — Prompt 86): bỏ qua lượt boss, chuyển lượt tiếp cho hero qua ApplyHeroBonusTurn.
            if (bossStunRemainingTurns > 0)
            {
                bossStunRemainingTurns = Mathf.Max(0, bossStunRemainingTurns - 1);
                _showBossStunLabelThisHeroTurn = true;
                bonusTurns++;
                ApplyHeroBonusTurn();
                RefreshBossStunLabel();
                EnsurePlayableBoardAndRefresh();
                yield break;
            }

            RefreshBossStunLabel();

            if (ShouldAnimateBossTurn())
            {
                yield return ExecuteBossTurnRoutine();
            }
            else
            {
                ExecuteBossTurn();
            }

            EnsurePlayableBoardAndRefresh();
        }

        private void FinishHeroActionAndAdvanceTurn()
        {
            if (bossCurrentHp <= 0)
            {
                _showBossStunLabelThisHeroTurn = false;
                bossStunRemainingTurns = 0;
                RefreshBossStunLabel();
                HandleHeroWin();
                return;
            }

            _showBossStunLabelThisHeroTurn = false;

            // Bonus turn (Thao chot 2026-12-04 08:18 + 10:25): chi tu match >3 vien (lan doi dau hay cascade), khong tu kich hoat dac biet.
            if (bonusTurns > 0)
            {
                RefreshBossStunLabel();
                ApplyHeroBonusTurn();
            }
            else if (bossStunRemainingTurns > 0)
            {
                // Boss đang bị choáng (Skill 3 Đòn Quyết Định — Prompt 86): bỏ qua lượt boss, hero đi tiếp qua ApplyHeroBonusTurn.
                bossStunRemainingTurns = Mathf.Max(0, bossStunRemainingTurns - 1);
                _showBossStunLabelThisHeroTurn = true;
                bonusTurns++;
                ApplyHeroBonusTurn();
                RefreshBossStunLabel();
            }
            else
            {
                RefreshBossStunLabel();
                ExecuteBossTurn();
            }

            EnsurePlayableBoardAndRefresh();
        }

        private void HandleHeroWin()
        {
            bossCurrentHp = 0;
            _boardLocked = true;
            _isShowingTimeoutBanner = false;
            SetTurnTimerVisible(false);
            Select(NoSelection);
            if (winPanel != null)
            {
                winPanel.SetActive(true);
            }

            RefreshAllGemViews();
            RefreshHud();
        }

        private void ApplyHeroBonusTurn()
        {
            bonusTurns--;
            turnCount++;
            currentTurnOwner = TurnOwner.Hero;
            isHeroTurn = true;
            ResetHeroTurnTimer();
            OnTurnStarted();
        }

        private void EnsurePlayableBoardAndRefresh()
        {
            if (!_boardLocked && !HasAnyValidBoardAction(_grid, _specials))
            {
                // Khong con nuoc di -> sinh lai ban moi (khong match san, khong co vien dac biet) de khong ket van.
                _grid = GenerateBoardWithoutMatches(BoardSize, BoardSize);
                _specials = new SpecialKind[BoardSize, BoardSize];
            }

            RefreshAllGemViews();
            RefreshHud();
        }

        private void ExecuteBossTurn()
        {
            const int maxBossBonusLoop = 32;
            for (int iter = 0; iter < maxBossBonusLoop; iter++)
            {
                BeginBossTurnHeader();

                if (!TrySelectNextBossSwap(out Vector2Int from, out Vector2Int to, out bool isDirectSpecial))
                {
                    break;
                }

                SetGemFocus(from.x, from.y);
                ClearGemFocus();

                if (isDirectSpecial)
                {
                    StepResolutionResult directResult = ResolveDirectSpecialDrag(_grid, _specials, from, to);
                    if (directResult.ClearedCells != null && directResult.ClearedCells.Count > 0)
                    {
                        ApplyStepResultEffects(directResult, passIndex: 0);
                        CollapseAndRefillMask(directResult.ClearedCells);
                        RefreshAllGemViews();
                        RunCascadeLoop(NoSelection, NoSelection, startPassIndex: 1);
                    }
                }
                else
                {
                    SwapBoardCells(_grid, _specials, from, to);
                    SwapGemViewObjects(from, to);
                    RunCascadeLoop(from, to, startPassIndex: 0);
                }

                RefreshAllGemViews();
                RefreshHud();

                if (heroCurrentHp <= 0 || _boardLocked)
                {
                    return;
                }

                if (bonusTurns > 0)
                {
                    bonusTurns--;
                    continue;
                }

                break;
            }

            AdvanceFromBossToNextHeroTurn();
        }

        private bool TrySelectNextBossSwap(out Vector2Int from, out Vector2Int to, out bool isDirectSpecial)
        {
            int heroEffectiveDef = heroConfig.defense + tempDefenseBonus;
            if (!TryChooseBossMove(_grid, stageConfig.boss.attack, heroEffectiveDef, stageConfig.boss.pen, out from, out to, out _, out _))
            {
                if (TryChooseBossSpecialFallback(_specials, out from, out to))
                {
                    isDirectSpecial = true;
                    return true;
                }

                // Board khong con nuoc hop le -> tao lai ban moi giong luot hero.
                _grid = GenerateBoardWithoutMatches(BoardSize, BoardSize);
                _specials = new SpecialKind[BoardSize, BoardSize];
                RefreshAllGemViews();
                if (!TryChooseBossMove(_grid, stageConfig.boss.attack, heroEffectiveDef, stageConfig.boss.pen, out from, out to, out _, out _))
                {
                    isDirectSpecial = false;
                    return false;
                }
            }

            // Giu dung uu tien A+A+A va ket hop vien dac biet giong TrySwap cua hero.
            SwapBoardCells(_grid, _specials, from, to);
            bool formsTripleA = TryFindTripleALine(_specials, out _, out _);
            SwapBoardCells(_grid, _specials, from, to);

            if (!formsTripleA)
            {
                bool aSpecial = _specials[from.x, from.y] != SpecialKind.None;
                bool bSpecial = _specials[to.x, to.y] != SpecialKind.None;
                if ((aSpecial && bSpecial) || (_specials[from.x, from.y] == SpecialKind.B && !bSpecial))
                {
                    isDirectSpecial = true;
                    return true;
                }

                if (_specials[to.x, to.y] == SpecialKind.B && !aSpecial)
                {
                    Vector2Int tmp = from;
                    from = to;
                    to = tmp;
                    isDirectSpecial = true;
                    return true;
                }
            }

            isDirectSpecial = false;
            return true;
        }

        /// <summary>
        /// Pha 1 cua luot boss (Prompt 49/50): chuyen chu luot sang Boss va cap nhat UI ngay lap tuc.
        /// </summary>
        public void BeginBossTurnHeader()
        {
            // Luot cua boss (Thao chot 2026-12-04 08:18): turnCount dem ca luot hero + luot boss.
            turnCount++;
            currentTurnOwner = TurnOwner.Boss;
            isHeroTurn = false;
            SetTurnTimerVisible(false);
            // Luot boss chia het cho 5 (vd. sau bonus turn) -> Isaiah kich hoat truoc khi boss di.
            OnTurnStarted();
            RefreshHud();
        }

        /// <summary>
        /// Ap sat thuong ATK ma boss match duoc trong luot boss (thay phan don co dinh cu).
        /// </summary>
        private void ApplyPendingBossAttackDamage(int totalDamage)
        {
            if (totalDamage <= 0)
            {
                return;
            }

            int before = heroCurrentHp;
            int shieldBefore = heroShield;
            int hpDamage = AbsorbWithShield(totalDamage, heroShield, out heroShield);
            if (heroShield <= 0)
            {
                heroShieldRemainingTurns = 0;
                _heroShieldGrantedTurn = -1;
            }
            heroCurrentHp = Mathf.Max(0, heroCurrentHp - hpDamage);
            Debug.Log($"[Match3Board] BOSS ATTACK SLASH (turn {turnCount}): damage {totalDamage}, shield {shieldBefore} -> {heroShield}, hero HP {before} -> {heroCurrentHp}");

            if (heroCurrentHp <= 0)
            {
                heroCurrentHp = 0;
                _boardLocked = true;
                _isShowingTimeoutBanner = false;
                SetTurnTimerVisible(false);
                Select(NoSelection);
                ClearGemFocus();
                if (losePanel != null)
                {
                    losePanel.SetActive(true);
                }
            }

            RefreshHud();
        }

        /// <summary>
        /// Pha cuoi cua luot boss (Prompt 49/50): neu hero con song, tang turnCount va tra quyen lai cho Hero.
        /// </summary>
        public void AdvanceFromBossToNextHeroTurn()
        {
            if (heroCurrentHp <= 0 || _boardLocked)
            {
                return;
            }

            // Hero con song -> chuyen sang luot hero tiep theo (reset đồng hồ 10 giây mới).
            turnCount++;
            currentTurnOwner = TurnOwner.Hero;
            isHeroTurn = true;
            ResetHeroTurnTimer();
            OnTurnStarted();
            RefreshHud();
        }

        private IEnumerator ExecuteBossTurnRoutine()
        {
            const int maxBossBonusLoop = 32;
            float delay = Mathf.Max(0.1f, bossTurnDelaySeconds);
            float preFocusWait = delay * 0.45f;
            float focusHoldWait = delay * 0.55f;

            for (int iter = 0; iter < maxBossBonusLoop; iter++)
            {
                BeginBossTurnHeader();

                if (!TrySelectNextBossSwap(out Vector2Int from, out Vector2Int to, out bool isDirectSpecial))
                {
                    break;
                }

                if (preFocusWait > 0f)
                {
                    yield return new WaitForSeconds(preFocusWait);
                }

                SetGemFocus(from.x, from.y);
                if (focusHoldWait > 0f)
                {
                    yield return new WaitForSeconds(focusHoldWait);
                }
                ClearGemFocus();

                yield return AnimateGemSwapRoutine(from, to, 0.18f);

                _deferAtkDamageForBossAttack = true;
                _pendingBossAtkDamage = 0;

                if (isDirectSpecial)
                {
                    RefreshAllGemViews();
                    StepResolutionResult directResult = ResolveDirectSpecialDrag(_grid, _specials, from, to);
                    if (directResult.ClearedCells != null && directResult.ClearedCells.Count > 0)
                    {
                        // Chụp số lượng gem nổ trước collapse -> đợi rơi + chốt chặn vị trí -> mới áp hiệu ứng (Luật Prompt 89).
                        ExplosionGemCounts explosionCounts = CaptureExplosionGemCounts(directResult, _grid);
                        CollapseAndRefillMask(directResult.ClearedCells);
                        List<ActiveGemFall> falls = PrepareColumnFallViews(directResult.ClearedCells);
                        yield return AnimateFallsRoutine(falls);
                        yield return WaitUntilAllGemsSettledRoutine();
                        ApplyStepResultEffects(directResult, passIndex: 0, explosionCounts);
                        RefreshHud();
                        RefreshAllGemViews();
                        yield return RunCascadeLoopRoutine(NoSelection, NoSelection, startPassIndex: 1);
                    }
                }
                else
                {
                    SwapBoardCells(_grid, _specials, from, to);
                    SwapGemViewObjects(from, to);
                    yield return RunCascadeLoopRoutine(from, to, startPassIndex: 0);
                }

                int pendingBossAtk = _pendingBossAtkDamage;
                _deferAtkDamageForBossAttack = false;
                _pendingBossAtkDamage = 0;

                if (pendingBossAtk > 0)
                {
                    yield return PlayBossLungeAttackRoutine(pendingBossAtk);
                }

                RefreshAllGemViews();
                RefreshHud();

                if (heroCurrentHp <= 0 || _boardLocked)
                {
                    yield break;
                }

                if (bonusTurns > 0)
                {
                    bonusTurns--;
                    yield return new WaitForSeconds(0.25f);
                    continue;
                }

                break;
            }

            AdvanceFromBossToNextHeroTurn();
        }

        private IEnumerator AnimateGemSwapRoutine(Vector2Int a, Vector2Int b, float duration)
        {
            if (_gemImages == null || !InBounds(a) || !InBounds(b))
            {
                yield break;
            }

            Image imgA = _gemImages[a.x, a.y];
            Image imgB = _gemImages[b.x, b.y];
            if (imgA == null || imgB == null || duration <= 0f)
            {
                yield break;
            }

            Vector2 posA = CellCenter(a.x, a.y);
            Vector2 posB = CellCenter(b.x, b.y);
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float alpha = Mathf.Clamp01(t / duration);
                imgA.rectTransform.anchoredPosition = Vector2.Lerp(posA, posB, alpha);
                imgB.rectTransform.anchoredPosition = Vector2.Lerp(posB, posA, alpha);
                yield return null;
            }

            imgA.rectTransform.anchoredPosition = posB;
            imgB.rectTransform.anchoredPosition = posA;
        }

        private IEnumerator PlayBossLungeAttackRoutine(int pendingBossAtkDamage)
        {
            if (pendingBossAtkDamage <= 0)
            {
                yield break;
            }

            const float lungeOutDuration = 0.16f;
            const float lungeReturnDuration = 0.16f;

            if (bossRoot != null)
            {
                Vector3 bossHomePos = bossRoot.position;
                float dirToHero = heroRoot != null && !Mathf.Approximately(heroRoot.position.x, bossHomePos.x)
                    ? Mathf.Sign(heroRoot.position.x - bossHomePos.x)
                    : 1f;
                Vector3 bossLungePos = bossHomePos + new Vector3(dirToHero * 0.55f, 0f, 0f);

                float t = 0f;
                while (t < lungeOutDuration)
                {
                    t += Time.deltaTime;
                    bossRoot.position = Vector3.Lerp(bossHomePos, bossLungePos, Mathf.Clamp01(t / lungeOutDuration));
                    yield return null;
                }
                bossRoot.position = bossLungePos;

                ApplyPendingBossAttackDamage(pendingBossAtkDamage);

                Vector3 heroHomePos = heroRoot != null ? heroRoot.position : Vector3.zero;
                bool hasHero = heroRoot != null;
                Vector3 heroKnockPos = heroHomePos + new Vector3(dirToHero * 0.12f, 0f, 0f);

                t = 0f;
                while (t < lungeReturnDuration)
                {
                    t += Time.deltaTime;
                    float alpha = Mathf.Clamp01(t / lungeReturnDuration);
                    bossRoot.position = Vector3.Lerp(bossLungePos, bossHomePos, alpha);
                    if (hasHero)
                    {
                        float hitCurve = Mathf.Sin(alpha * Mathf.PI);
                        heroRoot.position = Vector3.Lerp(heroHomePos, heroKnockPos, hitCurve);
                    }
                    yield return null;
                }

                bossRoot.position = bossHomePos;
                if (hasHero)
                {
                    heroRoot.position = heroHomePos;
                }
            }
            else if (bossPlaceholderRect != null)
            {
                Vector2 homeAnchored = bossPlaceholderRect.anchoredPosition;
                Vector2 lungeAnchored = homeAnchored + new Vector2(-45f, 0f);

                float t = 0f;
                while (t < lungeOutDuration)
                {
                    t += Time.deltaTime;
                    bossPlaceholderRect.anchoredPosition = Vector2.Lerp(homeAnchored, lungeAnchored, Mathf.Clamp01(t / lungeOutDuration));
                    yield return null;
                }
                bossPlaceholderRect.anchoredPosition = lungeAnchored;

                ApplyPendingBossAttackDamage(pendingBossAtkDamage);

                Vector3 heroHomePos = heroRoot != null ? heroRoot.position : Vector3.zero;
                bool hasHero = heroRoot != null;
                Vector3 heroKnockPos = heroHomePos + new Vector3(0.12f, 0f, 0f);

                t = 0f;
                while (t < lungeReturnDuration)
                {
                    t += Time.deltaTime;
                    float alpha = Mathf.Clamp01(t / lungeReturnDuration);
                    bossPlaceholderRect.anchoredPosition = Vector2.Lerp(lungeAnchored, homeAnchored, alpha);
                    if (hasHero)
                    {
                        float hitCurve = Mathf.Sin(alpha * Mathf.PI);
                        heroRoot.position = Vector3.Lerp(heroHomePos, heroKnockPos, hitCurve);
                    }
                    yield return null;
                }

                bossPlaceholderRect.anchoredPosition = homeAnchored;
                if (hasHero)
                {
                    heroRoot.position = heroHomePos;
                }
            }
            else
            {
                ApplyPendingBossAttackDamage(pendingBossAtkDamage);
            }
        }

        // ===================================================================================
        // Hero phu Isaiah (Prompt 45): Skill 1 tu kich hoat moi 5 luot — hoi HP + khien cho hero chinh
        // ===================================================================================

        /// <summary>
        /// Goi ngay sau moi lan turnCount tang (dau luot moi). Luot chia het cho 5 -> Isaiah tu kich hoat Skill 1:
        /// khong bam, khong ton luot, khong ton tai nguyen. Moi luot chi kich hoat toi da 1 lan.
        /// </summary>
        private void OnTurnStarted()
        {
            if (_boardLocked)
            {
                return;
            }

            TickHeroShieldTurnOnTurnStarted();
            TickHeroAtkBuffOnTurnStarted();

            if (!_hasActiveSupportHero || supportHeroConfig == null)
            {
                return;
            }

            if (!ShouldAutoCastSupportSkill(turnCount) || lastSupportCastTurn == turnCount)
            {
                return;
            }

            lastSupportCastTurn = turnCount;
            int heal = IsaiahSkillHeal(supportHeroConfig.hp);
            int shield = IsaiahSkillShield(supportHeroConfig.hp);
            int hpBefore = heroCurrentHp;
            int shieldBefore = heroShield;
            heroCurrentHp = Mathf.Min(heroCurrentHp + heal, heroConfig.hp);
            heroShield += shield;
            Debug.Log($"[Match3Board] Turn {turnCount}: {supportHeroConfig.displayName} Skill 1 AUTO -> heal +{heal} (hero HP {hpBefore} -> {heroCurrentHp}), shield +{shield} ({shieldBefore} -> {heroShield})");

            if (supportHero != null)
            {
                supportHero.PlaySkillCast();
            }
        }

        /// <summary>
        /// Dem nguoc hen gio khien Ho The (Prompt 66) moi khi bat dau 1 luot moi (ca luot hero + luot boss).
        /// Luot dau tien ngay sau khi tung Ho The (turnCount == _heroShieldGrantedTurn + 1) la luot hieu luc thu 1;
        /// sau du 3 luot hieu luc thi heroShieldRemainingTurns ve 0 va toan bo heroShield bien mat (ve 0).
        /// </summary>
        private void TickHeroShieldTurnOnTurnStarted()
        {
            if (heroShield <= 0)
            {
                heroShieldRemainingTurns = 0;
                _heroShieldGrantedTurn = -1;
                return;
            }

            if (heroShieldRemainingTurns <= 0)
            {
                return;
            }

            if (_heroShieldGrantedTurn >= 0 && turnCount <= _heroShieldGrantedTurn + 1)
            {
                return;
            }

            heroShieldRemainingTurns = Mathf.Max(0, heroShieldRemainingTurns - 1);
            if (heroShieldRemainingTurns <= 0)
            {
                int expiredShield = heroShield;
                heroShield = 0;
                _heroShieldGrantedTurn = -1;
                Debug.Log($"[Match3Board] Turn {turnCount}: Hero shield EXPIRED ({expiredShield} -> 0)");
                RefreshHud();
            }
        }

        /// <summary>Isaiah Skill 1 kich hoat o luot 5, 10, 15... (khong kich hoat o luot 0 / am).</summary>
        public static bool ShouldAutoCastSupportSkill(int turn)
        {
            return turn > 0 && turn % SupportSkillIntervalTurns == 0;
        }

        /// <summary>Hoi HP cho hero chinh = 5% Max HP cua Isaiah (Thao chot 2026-12-04 22:10).</summary>
        public static int IsaiahSkillHeal(int isaiahMaxHp)
        {
            return Mathf.RoundToInt(isaiahMaxHp * 0.05f);
        }

        /// <summary>Khien cho hero chinh = 7% Max HP cua Isaiah (Thao chot 2026-12-04 22:10).</summary>
        public static int IsaiahSkillShield(int isaiahMaxHp)
        {
            return Mathf.RoundToInt(isaiahMaxHp * 0.07f);
        }

        /// <summary>
        /// Khien chan sat thuong truoc: absorbed = min(khien, dmg). Tra ve phan sat thuong con lai tru vao HP,
        /// remainingShield = khien - absorbed.
        /// </summary>
        public static int AbsorbWithShield(int damage, int shield, out int remainingShield)
        {
            int dmg = Mathf.Max(0, damage);
            int current = Mathf.Max(0, shield);
            int absorbed = Mathf.Min(current, dmg);
            remainingShield = current - absorbed;
            return dmg - absorbed;
        }

        // ===================================================================================
        // Hieu ung theo loai gem (giu luat Prompt 40/41 + sat thuong no/ket hop 1 nhom ATK)
        // ===================================================================================

        private struct ExplosionGemCounts
        {
            public int Atk;
            public int Def;
            public int Rage;
            public int Mana;
            public int Heal;
        }

        private static ExplosionGemCounts CaptureExplosionGemCounts(StepResolutionResult step, GemType[,] grid)
        {
            ExplosionGemCounts counts = default;
            if (grid == null || step.ExplosionClearedCells == null || step.ExplosionClearedCells.Count == 0)
            {
                return counts;
            }

            foreach (Vector2Int cell in step.ExplosionClearedCells)
            {
                switch (grid[cell.x, cell.y])
                {
                    case GemType.Attack: counts.Atk++; break;
                    case GemType.Defense: counts.Def++; break;
                    case GemType.Rage: counts.Rage++; break;
                    case GemType.Mana: counts.Mana++; break;
                    case GemType.Heal: counts.Heal++; break;
                }
            }

            return counts;
        }

        private void ApplyStepResultEffects(StepResolutionResult step, int passIndex)
        {
            ApplyStepResultEffects(step, passIndex, CaptureExplosionGemCounts(step, _grid));
        }

        private void ApplyStepResultEffects(StepResolutionResult step, int passIndex, ExplosionGemCounts explosionCounts)
        {
            if (step.BonusTurnsAdded > 0)
            {
                bonusTurns += step.BonusTurnsAdded;
                Debug.Log($"[Match3Board] pass {passIndex}: +{step.BonusTurnsAdded} bonus turn (pending={bonusTurns})");
            }

            if (step.NormalGroupClears != null)
            {
                for (int i = 0; i < step.NormalGroupClears.Count; i++)
                {
                    NormalGroupClear entry = step.NormalGroupClears[i];
                    ApplyGemCountEffect(entry.Type, entry.ClearedCount, passIndex, isExplosionGroup: false);
                }
            }

            if (step.ExplosionClearedCells != null && step.ExplosionClearedCells.Count > 0)
            {
                // Thao chot 2026-12-04 07:58 + Prompt 42 Viec 1(e): trong 1 lan kich hoat no/ket hop (ke ca no day chuyen),
                // tat ca gem ATK bi xoa cong don thanh 1 nhom -> CalculateAtkDamage + roll trung/crit 1 lan.
                if (explosionCounts.Atk > 0) ApplyGemCountEffect(GemType.Attack, explosionCounts.Atk, passIndex, isExplosionGroup: true);
                if (explosionCounts.Def > 0) ApplyGemCountEffect(GemType.Defense, explosionCounts.Def, passIndex, isExplosionGroup: true);
                if (explosionCounts.Rage > 0) ApplyGemCountEffect(GemType.Rage, explosionCounts.Rage, passIndex, isExplosionGroup: true);
                if (explosionCounts.Mana > 0) ApplyGemCountEffect(GemType.Mana, explosionCounts.Mana, passIndex, isExplosionGroup: true);
                if (explosionCounts.Heal > 0) ApplyGemCountEffect(GemType.Heal, explosionCounts.Heal, passIndex, isExplosionGroup: true);

                if (step.ConvertedToACount > 0 || step.Explosion3x3Count > 0 || step.ChainLayers > 0)
                {
                    Debug.Log($"[Match3Board] pass {passIndex}: special explosion cleared={step.ExplosionClearedCells.Count}, convertedToA={step.ConvertedToACount}, blast3x3Count={step.Explosion3x3Count}, chainLayers={step.ChainLayers}");
                }
            }
        }

        private void ApplyGroupEffect(List<Vector2Int> group, int cascadePass)
        {
            if (group == null || group.Count == 0)
            {
                return;
            }

            GemType type = _grid[group[0].x, group[0].y];
            int n = group.Count;
            if (n > MinMatchLength)
            {
                bonusTurns++;
            }

            ApplyGemCountEffect(type, n, cascadePass, isExplosionGroup: false);
        }

        private void ApplyGemCountEffect(GemType type, int n, int cascadePass, bool isExplosionGroup)
        {
            if (n <= 0)
            {
                return;
            }

            bool isBossTurn = currentTurnOwner == TurnOwner.Boss;
            string tag = isExplosionGroup ? "EXPLOSION" : "MATCH";
            if (isBossTurn)
            {
                ApplyBossGemCountEffect(type, n, cascadePass, tag);
                return;
            }

            switch (type)
            {
                case GemType.Attack:
                {
                    int before = bossCurrentHp;
                    int effectiveBossDef = stageConfig.boss.defense + bossTempDefenseBonus;
                    int total = CalculateAtkDamage(n, EffectiveHeroAttack, effectiveBossDef, heroConfig.pen);
                    bool hit = RollHit(heroConfig.accuracy, stageConfig.boss.dodge, Random.value);
                    bool crit = false;
                    if (!hit)
                    {
                        total = 0;
                    }
                    else if (RollCrit(heroConfig.critRate, Random.value))
                    {
                        crit = true;
                        total = ApplyCrit(total, heroConfig.critDamage);
                    }

                    if (_deferAtkDamageForHeroAttack)
                    {
                        _pendingHeroAtkDamage += total;
                        if (crit)
                        {
                            _pendingHeroAtkCrit = true;
                        }
                        Debug.Log($"[Match3Board] pass {cascadePass} ({tag}): ATK x{n} (hit={hit}, crit={crit}, effAtk={EffectiveHeroAttack}) -> deferred damage {total} (pending={_pendingHeroAtkDamage})");
                    }
                    else
                    {
                        if (total > 0)
                        {
                            _syncTurnHadHeroAtkDamage = true;
                        }
                        bossCurrentHp = Mathf.Max(0, bossCurrentHp - total);
                        Debug.Log($"[Match3Board] pass {cascadePass} ({tag}): ATK x{n} (hit={hit}, crit={crit}, effAtk={EffectiveHeroAttack}) -> damage {total} (moi nhat ~{total / 3f:0.##}), boss HP {before} -> {bossCurrentHp}");
                    }
                    break;
                }
                case GemType.Defense:
                {
                    int before = tempDefenseBonus;
                    tempDefenseBonus += n * defPerGem;
                    Debug.Log($"[Match3Board] pass {cascadePass} ({tag}): DEF x{n} -> Def tam thoi {before} -> {tempDefenseBonus}");
                    break;
                }
                case GemType.Rage:
                {
                    int before = heroRage;
                    heroRage = Mathf.Min(heroRage + n * ragePerGem, rageMax);
                    Debug.Log($"[Match3Board] pass {cascadePass} ({tag}): RAGE x{n} -> No {before} -> {heroRage}");
                    break;
                }
                case GemType.Mana:
                {
                    int before = heroMana;
                    heroMana = Mathf.Min(heroMana + n * manaPerGem, manaMax);
                    Debug.Log($"[Match3Board] pass {cascadePass} ({tag}): MANA x{n} -> Mana {before} -> {heroMana}");
                    break;
                }
                case GemType.Heal:
                {
                    int before = heroCurrentHp;
                    heroCurrentHp = Mathf.Min(heroCurrentHp + n * hpPerGem, heroConfig.hp);
                    Debug.Log($"[Match3Board] pass {cascadePass} ({tag}): HEAL x{n} -> hero HP {before} -> {heroCurrentHp}");
                    break;
                }
            }
        }

        private void ApplyBossGemCountEffect(GemType type, int n, int cascadePass, string tag)
        {
            switch (type)
            {
                case GemType.Attack:
                {
                    int effectiveHeroDef = heroConfig.defense + tempDefenseBonus;
                    int total = CalculateAtkDamage(n, stageConfig.boss.attack, effectiveHeroDef, stageConfig.boss.pen);
                    bool hit = RollHit(stageConfig.boss.accuracy, heroConfig.dodge, Random.value);
                    bool crit = false;
                    if (!hit)
                    {
                        total = 0;
                    }
                    else if (RollCrit(stageConfig.boss.critRate, Random.value))
                    {
                        crit = true;
                        total = ApplyCrit(total, stageConfig.boss.critDamage);
                    }

                    if (_deferAtkDamageForBossAttack)
                    {
                        _pendingBossAtkDamage += total;
                        Debug.Log($"[Match3Board] BOSS pass {cascadePass} ({tag}): ATK x{n} (hit={hit}, crit={crit}) -> deferred damage {total} (pending={_pendingBossAtkDamage})");
                    }
                    else
                    {
                        Debug.Log($"[Match3Board] BOSS pass {cascadePass} ({tag}): ATK x{n} (hit={hit}, crit={crit}) -> damage {total} (moi nhat ~{total / 3f:0.##})");
                        ApplyPendingBossAttackDamage(total);
                    }
                    break;
                }
                case GemType.Defense:
                {
                    int before = bossTempDefenseBonus;
                    bossTempDefenseBonus += n * defPerGem;
                    Debug.Log($"[Match3Board] BOSS pass {cascadePass} ({tag}): DEF x{n} -> Boss Def tam thoi {before} -> {bossTempDefenseBonus}");
                    break;
                }
                case GemType.Rage:
                {
                    int before = bossRage;
                    bossRage = Mathf.Min(bossRage + n * ragePerGem, rageMax);
                    Debug.Log($"[Match3Board] BOSS pass {cascadePass} ({tag}): RAGE x{n} -> Boss No {before} -> {bossRage}");
                    break;
                }
                case GemType.Mana:
                {
                    int before = bossMana;
                    bossMana = Mathf.Min(bossMana + n * manaPerGem, manaMax);
                    Debug.Log($"[Match3Board] BOSS pass {cascadePass} ({tag}): MANA x{n} -> Boss Mana {before} -> {bossMana}");
                    break;
                }
                case GemType.Heal:
                {
                    int before = bossCurrentHp;
                    bossCurrentHp = Mathf.Min(bossCurrentHp + n * hpPerGem, stageConfig.boss.hp);
                    Debug.Log($"[Match3Board] BOSS pass {cascadePass} ({tag}): HEAL x{n} -> boss HP {before} -> {bossCurrentHp}");
                    break;
                }
            }
        }

        private void ClearCollapseAndRefill(List<List<Vector2Int>> groups)
        {
            HashSet<Vector2Int> mask = new HashSet<Vector2Int>();
            for (int g = 0; g < groups.Count; g++)
            {
                for (int i = 0; i < groups[g].Count; i++)
                {
                    mask.Add(groups[g][i]);
                }
            }

            CollapseAndRefillMask(mask);
        }

        private void CollapseAndRefillMask(HashSet<Vector2Int> clearedCells)
        {
            CollapseAndRefillMaskWithMoves(clearedCells);
        }

        private List<GemFallMove> CollapseAndRefillMaskWithMoves(HashSet<Vector2Int> clearedCells)
        {
            int rows = _grid.GetLength(0);
            int cols = _grid.GetLength(1);
            bool[,] cleared = BuildClearedMask(rows, cols, clearedCells);
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (cleared[r, c])
                    {
                        _specials[r, c] = SpecialKind.None;
                    }
                }
            }

            // Moi cot: vien phia tren (ke ca trang thai SpecialKind A/B neu co) roi xuong lap cho trong;
            // vien moi random sinh tu hang tren cung LUON la SpecialKind.None.
            for (int c = 0; c < cols; c++)
            {
                int writeRow = rows - 1;
                for (int r = rows - 1; r >= 0; r--)
                {
                    if (!cleared[r, c])
                    {
                        _grid[writeRow, c] = _grid[r, c];
                        _specials[writeRow, c] = _specials[r, c];
                        writeRow--;
                    }
                }

                for (int r = writeRow; r >= 0; r--)
                {
                    _grid[r, c] = RandomGem();
                    _specials[r, c] = SpecialKind.None;
                }
            }

            return ComputeColumnCollapseMoves(cleared);
        }

        private static bool[,] BuildClearedMask(int rows, int cols, HashSet<Vector2Int> clearedCells)
        {
            bool[,] cleared = new bool[rows, cols];
            if (clearedCells != null)
            {
                foreach (Vector2Int p in clearedCells)
                {
                    if (p.x >= 0 && p.x < rows && p.y >= 0 && p.y < cols)
                    {
                        cleared[p.x, p.y] = true;
                    }
                }
            }
            return cleared;
        }

        /// <summary>
        /// Tinh danh sach chuyen dong roi theo dung tung cot tu mat na o bi xoa.
        /// Cot khong co o bi xoa khong phat sinh chuyen dong nao.
        /// </summary>
        public static List<GemFallMove> ComputeColumnCollapseMoves(bool[,] cleared)
        {
            List<GemFallMove> moves = new List<GemFallMove>();
            if (cleared == null)
            {
                return moves;
            }

            int rows = cleared.GetLength(0);
            int cols = cleared.GetLength(1);
            for (int c = 0; c < cols; c++)
            {
                int clearedCount = 0;
                for (int r = 0; r < rows; r++)
                {
                    if (cleared[r, c]) clearedCount++;
                }

                if (clearedCount == 0)
                {
                    continue;
                }

                int writeRow = rows - 1;
                for (int r = rows - 1; r >= 0; r--)
                {
                    if (!cleared[r, c])
                    {
                        if (writeRow != r)
                        {
                            moves.Add(new GemFallMove
                            {
                                Col = c,
                                FromRow = r,
                                ToRow = writeRow,
                                IsNew = false
                            });
                        }
                        writeRow--;
                    }
                }

                for (int r = writeRow; r >= 0; r--)
                {
                    moves.Add(new GemFallMove
                    {
                        Col = c,
                        FromRow = r - clearedCount,
                        ToRow = r,
                        IsNew = true
                    });
                }
            }

            return moves;
        }

        // ===================================================================================
        // Static logic — hinh hoc no + tao/kich hoat/ket hop gem dac biet (test EditMode duoc)
        // ===================================================================================

        /// <summary>
        /// Vung no 3x3 cua vien A (Thao chot 2026-12-04 08:18): hang [row-1..row+1], cot [col-1..col+1], kep trong [0, BoardSize).
        /// </summary>
        public static HashSet<Vector2Int> ExplosionCells3x3(int row, int col)
        {
            return CollectClippedRect(row - 1, row + 1, col - 1, col + 1);
        }

        /// <summary>
        /// Vung no 4x4 cua A+A (Thao chot 2026-12-04 08:28): tam la o vien A bi keo toi (targetRow, targetCol).
        /// Quy uoc xac dinh (vi 4 la so chan): o target nam o vi tri (1,1) tinh tu goc tren-trai (0-index) cua khoi 4x4,
        /// tuc la hang [targetRow-1..targetRow+2], cot [targetCol-1..targetCol+2], kep trong [0, BoardSize).
        /// </summary>
        public static HashSet<Vector2Int> ExplosionCells4x4(int targetRow, int targetCol)
        {
            return CollectClippedRect(targetRow - 1, targetRow + 2, targetCol - 1, targetCol + 2);
        }

        /// <summary>
        /// Vung no 5x5 cua A+A+A (Thao chot 2026-12-04 08:29): tam la o vien A giua hang/doc (midRow, midCol):
        /// hang [midRow-2..midRow+2], cot [midCol-2..midCol+2], kep trong [0, BoardSize).
        /// </summary>
        public static HashSet<Vector2Int> ExplosionCells5x5(int midRow, int midCol)
        {
            return CollectClippedRect(midRow - 2, midRow + 2, midCol - 2, midCol + 2);
        }

        /// <summary>
        /// No ca san cua B+B (Thao chot 2026-12-04 08:25): tat ca 49 o (0..6, 0..6).
        /// </summary>
        public static HashSet<Vector2Int> AllBoardCells()
        {
            return CollectClippedRect(0, BoardSize - 1, 0, BoardSize - 1);
        }

        /// <summary>
        /// Dem so vien dac biet (SpecialKind.A hoac SpecialKind.B) trong 1 nhom match.
        /// </summary>
        public static int CountSpecialsInGroup(SpecialKind[,] specials, List<Vector2Int> group)
        {
            if (specials == null || group == null)
            {
                return 0;
            }

            int count = 0;
            for (int i = 0; i < group.Count; i++)
            {
                Vector2Int p = group[i];
                if (specials[p.x, p.y] != SpecialKind.None)
                {
                    count++;
                }
            }

            return count;
        }

        private static HashSet<Vector2Int> CollectClippedRect(int rMin, int rMax, int cMin, int cMax)
        {
            HashSet<Vector2Int> cells = new HashSet<Vector2Int>();
            int r0 = Mathf.Max(0, rMin);
            int r1 = Mathf.Min(BoardSize - 1, rMax);
            int c0 = Mathf.Max(0, cMin);
            int c1 = Mathf.Min(BoardSize - 1, cMax);
            for (int r = r0; r <= r1; r++)
            {
                for (int c = c0; c <= c1; c++)
                {
                    cells.Add(new Vector2Int(r, c));
                }
            }

            return cells;
        }

        /// <summary>
        /// Tim hang ngang hoac cot doc co >= 3 vien SpecialKind.A lien tiep (loai gem bat ky — Thao chot 2026-12-04 08:29).
        /// Tra ve 3 o vien A dau tien tim thay va o giua de no 5x5.
        /// </summary>
        public static bool TryFindTripleALine(SpecialKind[,] specials, out List<Vector2Int> tripleCells, out Vector2Int midCell)
        {
            tripleCells = null;
            midCell = NoSelection;
            if (specials == null)
            {
                return false;
            }

            int rows = specials.GetLength(0);
            int cols = specials.GetLength(1);

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c <= cols - 3; c++)
                {
                    if (specials[r, c] == SpecialKind.A &&
                        specials[r, c + 1] == SpecialKind.A &&
                        specials[r, c + 2] == SpecialKind.A)
                    {
                        tripleCells = new List<Vector2Int>
                        {
                            new Vector2Int(r, c),
                            new Vector2Int(r, c + 1),
                            new Vector2Int(r, c + 2)
                        };
                        midCell = new Vector2Int(r, c + 1);
                        return true;
                    }
                }
            }

            for (int c = 0; c < cols; c++)
            {
                for (int r = 0; r <= rows - 3; r++)
                {
                    if (specials[r, c] == SpecialKind.A &&
                        specials[r + 1, c] == SpecialKind.A &&
                        specials[r + 2, c] == SpecialKind.A)
                    {
                        tripleCells = new List<Vector2Int>
                        {
                            new Vector2Int(r, c),
                            new Vector2Int(r + 1, c),
                            new Vector2Int(r + 2, c)
                        };
                        midCell = new Vector2Int(r + 1, c);
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Xu ly keo truc tiep vien dac biet: A+A (4x4), B+B (ca san), B+A / A+B (bien tat ca vien thuong cung loai A thanh A roi no 3x3),
        /// hoac B + vien thuong (clear het vien thuong cung loai, KHONG clear vien dac biet cung loai).
        /// Thuc hien luon no day chuyen theo tung lop (BFS) va tieu thu cac vien dac biet da no.
        /// </summary>
        public static StepResolutionResult ResolveDirectSpecialDrag(
            GemType[,] grid,
            SpecialKind[,] specials,
            Vector2Int from,
            Vector2Int to)
        {
            StepResolutionResult res = new StepResolutionResult
            {
                ClearedCells = new HashSet<Vector2Int>(),
                NormalGroupClears = new List<NormalGroupClear>(),
                ExplosionClearedCells = new HashSet<Vector2Int>()
            };

            if (grid == null || specials == null || from == to)
            {
                return res;
            }

            SpecialKind kindFrom = specials[from.x, from.y];
            SpecialKind kindTo = specials[to.x, to.y];
            HashSet<Vector2Int> initialTriggered = new HashSet<Vector2Int>();
            HashSet<Vector2Int> initialBlast = new HashSet<Vector2Int>();

            // 1) A + A -> no 4x4 tai o target 'to' (Thao chot 2026-12-04 08:28)
            if (kindFrom == SpecialKind.A && kindTo == SpecialKind.A)
            {
                initialTriggered.Add(from);
                initialTriggered.Add(to);
                initialBlast.Add(from);
                initialBlast.UnionWith(ExplosionCells4x4(to.x, to.y));
            }
            // 2) B + B -> no ca san 49 o (Thao chot 2026-12-04 08:25)
            else if (kindFrom == SpecialKind.B && kindTo == SpecialKind.B)
            {
                initialTriggered.Add(from);
                initialTriggered.Add(to);
                initialBlast.UnionWith(AllBoardCells());
            }
            // 3) B + vien dac biet A (hoac A + B) -> bien tat ca vien THUONG cung loai voi vien A thanh vien A, roi no 3x3 tat ca cac vien A do (Thao chot 2026-12-04 08:25 + 08:27)
            else if ((kindFrom == SpecialKind.B && kindTo == SpecialKind.A) ||
                     (kindFrom == SpecialKind.A && kindTo == SpecialKind.B))
            {
                Vector2Int bCell = kindFrom == SpecialKind.B ? from : to;
                Vector2Int aCell = kindFrom == SpecialKind.A ? from : to;
                GemType targetType = grid[aCell.x, aCell.y];

                List<Vector2Int> explodingAs = new List<Vector2Int> { aCell };
                int rows = grid.GetLength(0);
                int cols = grid.GetLength(1);
                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        if (grid[r, c] == targetType && specials[r, c] == SpecialKind.None)
                        {
                            specials[r, c] = SpecialKind.A;
                            explodingAs.Add(new Vector2Int(r, c));
                            res.ConvertedToACount++;
                        }
                    }
                }

                initialTriggered.Add(bCell);
                initialBlast.Add(bCell);
                for (int i = 0; i < explodingAs.Count; i++)
                {
                    Vector2Int ac = explodingAs[i];
                    initialTriggered.Add(ac);
                    initialBlast.UnionWith(ExplosionCells3x3(ac.x, ac.y));
                    res.Explosion3x3Count++;
                }
            }
            // 4) B + vien THUONG loai X -> chi clear het vien THUONG loai X tren board; vien dac biet cung loai KHONG bi clear (Thao chot 2026-12-04 08:18 + 08:27)
            else if (kindFrom == SpecialKind.B && kindTo == SpecialKind.None)
            {
                GemType targetType = grid[to.x, to.y];
                initialTriggered.Add(from);
                initialBlast.Add(from);
                int rows = grid.GetLength(0);
                int cols = grid.GetLength(1);
                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        if (grid[r, c] == targetType && specials[r, c] == SpecialKind.None)
                        {
                            initialBlast.Add(new Vector2Int(r, c));
                        }
                    }
                }
            }
            else
            {
                return res;
            }

            res.ChainLayers = RunChainExplosionBfs(grid, specials, initialBlast, initialTriggered, protectedNewSpecials: null, ref res.Explosion3x3Count);
            res.ExplosionClearedCells.UnionWith(initialBlast);
            res.ClearedCells.UnionWith(initialBlast);
            return res;
        }

        /// <summary>
        /// Xu ly 1 luot quet match tren luoi (dung cho ca lan doi dau va tung luot cascade):
        /// - Uu tien kiem tra A+A+A (3 vien A thanh 1 hang/doc -> no 5x5).
        /// - Nhom match khong co vien dac biet: match 3/4 xoa het; match 5 tao vien A + xoa 4; match 6+ tao vien B + xoa N-1.
        /// - Nhom match co vien dac biet: khong tao vien moi; 1 vien A -> no 3x3; 2 vien A -> no 4x4 tai vien A dau tien; 3+ vien A -> 5x5; vien B -> clear loai thuong cua B.
        /// - Chay no day chuyen BFS cho moi vung no.
        /// </summary>
        public static StepResolutionResult ResolveBoardPass(
            GemType[,] grid,
            SpecialKind[,] specials,
            Vector2Int swapA,
            Vector2Int swapB,
            bool isInitialSwap)
        {
            StepResolutionResult res = new StepResolutionResult
            {
                ClearedCells = new HashSet<Vector2Int>(),
                NormalGroupClears = new List<NormalGroupClear>(),
                ExplosionClearedCells = new HashSet<Vector2Int>()
            };

            HashSet<Vector2Int> initialTriggered = new HashSet<Vector2Int>();
            HashSet<Vector2Int> explosionSeed = new HashSet<Vector2Int>();
            HashSet<Vector2Int> newlySpawnedSpecials = new HashSet<Vector2Int>();
            HashSet<Vector2Int> normalClearedCells = new HashSet<Vector2Int>();

            // Uu tien A+A+A (3 vien A xep 1 hang ngang hoac cot doc, loai gem bat ky -> no 5x5 tai o giua).
            if (TryFindTripleALine(specials, out List<Vector2Int> tripleCells, out Vector2Int midCell))
            {
                for (int i = 0; i < tripleCells.Count; i++)
                {
                    initialTriggered.Add(tripleCells[i]);
                }
                explosionSeed.UnionWith(ExplosionCells5x5(midCell.x, midCell.y));
            }

            List<List<Vector2Int>> groups = FindMatchGroups(grid);
            for (int g = 0; g < groups.Count; g++)
            {
                List<Vector2Int> group = groups[g];
                int n = group.Count;
                GemType matchType = grid[group[0].x, group[0].y];

                // Bonus turn: moi nhom match >3 vien cung mau (lan doi dau hay cascade) deu +1 bonus turn (Prompt 41).
                if (n > MinMatchLength)
                {
                    res.BonusTurnsAdded++;
                }

                int specialCount = CountSpecialsInGroup(specials, group);
                if (specialCount == 0)
                {
                    if (n == MatchLengthForSpecialA || n >= MatchLengthForSpecialB)
                    {
                        SpecialKind newKind = n >= MatchLengthForSpecialB ? SpecialKind.B : SpecialKind.A;
                        Vector2Int spawnCell = ChooseSpecialSpawnCell(group, swapA, swapB, isInitialSwap);
                        specials[spawnCell.x, spawnCell.y] = newKind;
                        newlySpawnedSpecials.Add(spawnCell);

                        int clearedInGroup = 0;
                        for (int i = 0; i < group.Count; i++)
                        {
                            if (group[i] == spawnCell) continue;
                            normalClearedCells.Add(group[i]);
                            clearedInGroup++;
                        }
                        res.NormalGroupClears.Add(new NormalGroupClear(matchType, clearedInGroup));
                    }
                    else
                    {
                        for (int i = 0; i < group.Count; i++)
                        {
                            normalClearedCells.Add(group[i]);
                        }
                        res.NormalGroupClears.Add(new NormalGroupClear(matchType, n));
                    }
                }
                else
                {
                    // Nhom co chua vien dac biet -> KHONG tao vien moi; kich hoat vien dac biet trong nhom.
                    List<Vector2Int> sortedGroup = new List<Vector2Int>(group);
                    sortedGroup.Sort(CompareRowThenCol);

                    List<Vector2Int> aInGroup = new List<Vector2Int>();
                    List<Vector2Int> bInGroup = new List<Vector2Int>();
                    for (int i = 0; i < sortedGroup.Count; i++)
                    {
                        Vector2Int cell = sortedGroup[i];
                        explosionSeed.Add(cell); // Cac vien cua nhom nam ngoai vung no cung bi xoa
                        if (initialTriggered.Contains(cell)) continue;

                        if (specials[cell.x, cell.y] == SpecialKind.A) aInGroup.Add(cell);
                        else if (specials[cell.x, cell.y] == SpecialKind.B) bInGroup.Add(cell);
                    }

                    if (aInGroup.Count >= 3)
                    {
                        Vector2Int center = aInGroup[aInGroup.Count / 2];
                        for (int i = 0; i < aInGroup.Count; i++) initialTriggered.Add(aInGroup[i]);
                        explosionSeed.UnionWith(ExplosionCells5x5(center.x, center.y));
                    }
                    else if (aInGroup.Count == 2)
                    {
                        // Nhom match co dung 2 vien A (+ vien thuong cung loai) -> chon no 4x4 tai o vien A dau tien (theo hang roi cot).
                        initialTriggered.Add(aInGroup[0]);
                        initialTriggered.Add(aInGroup[1]);
                        explosionSeed.UnionWith(ExplosionCells4x4(aInGroup[0].x, aInGroup[0].y));
                    }
                    else if (aInGroup.Count == 1)
                    {
                        initialTriggered.Add(aInGroup[0]);
                        explosionSeed.UnionWith(ExplosionCells3x3(aInGroup[0].x, aInGroup[0].y));
                        res.Explosion3x3Count++;
                    }

                    for (int i = 0; i < bInGroup.Count; i++)
                    {
                        Vector2Int bCell = bInGroup[i];
                        initialTriggered.Add(bCell);
                        CollectNormalCellsOfType(grid, specials, grid[bCell.x, bCell.y], explosionSeed);
                    }
                }
            }

            if (explosionSeed.Count > 0)
            {
                // Bao ve vien dac biet VUA sinh ra trong cung pass nay khoi bi xoa hoac no ngay.
                foreach (Vector2Int spawned in newlySpawnedSpecials)
                {
                    explosionSeed.Remove(spawned);
                }

                res.ChainLayers = RunChainExplosionBfs(grid, specials, explosionSeed, initialTriggered, newlySpawnedSpecials, ref res.Explosion3x3Count);

                foreach (Vector2Int p in explosionSeed)
                {
                    if (!normalClearedCells.Contains(p) && !newlySpawnedSpecials.Contains(p))
                    {
                        res.ExplosionClearedCells.Add(p);
                    }
                }
            }

            res.ClearedCells.UnionWith(normalClearedCells);
            res.ClearedCells.UnionWith(res.ExplosionClearedCells);
            return res;
        }

        private static int RunChainExplosionBfs(
            GemType[,] grid,
            SpecialKind[,] specials,
            HashSet<Vector2Int> blastCells,
            HashSet<Vector2Int> triggeredSpecials,
            HashSet<Vector2Int> protectedNewSpecials,
            ref int explosion3x3Count)
        {
            Queue<Vector2Int> queue = new Queue<Vector2Int>();
            foreach (Vector2Int p in blastCells)
            {
                if (protectedNewSpecials != null && protectedNewSpecials.Contains(p))
                {
                    continue;
                }

                if (specials[p.x, p.y] != SpecialKind.None && !triggeredSpecials.Contains(p))
                {
                    triggeredSpecials.Add(p);
                    queue.Enqueue(p);
                }
            }

            int layers = 0;
            while (queue.Count > 0)
            {
                int layerSize = queue.Count;
                layers++;
                for (int i = 0; i < layerSize; i++)
                {
                    Vector2Int sp = queue.Dequeue();
                    SpecialKind kind = specials[sp.x, sp.y];
                    HashSet<Vector2Int> nextHit = new HashSet<Vector2Int>();

                    if (kind == SpecialKind.A)
                    {
                        nextHit = ExplosionCells3x3(sp.x, sp.y);
                        explosion3x3Count++;
                    }
                    else if (kind == SpecialKind.B)
                    {
                        CollectNormalCellsOfType(grid, specials, grid[sp.x, sp.y], nextHit);
                    }

                    foreach (Vector2Int np in nextHit)
                    {
                        if (protectedNewSpecials != null && protectedNewSpecials.Contains(np))
                        {
                            continue;
                        }

                        blastCells.Add(np);
                        if (specials[np.x, np.y] != SpecialKind.None && !triggeredSpecials.Contains(np))
                        {
                            triggeredSpecials.Add(np);
                            queue.Enqueue(np);
                        }
                    }
                }
            }

            // Tieu thu tat ca vien dac biet da no (moi vien chi no toi da 1 lan).
            foreach (Vector2Int sp in triggeredSpecials)
            {
                specials[sp.x, sp.y] = SpecialKind.None;
            }

            return layers;
        }

        private static void CollectNormalCellsOfType(
            GemType[,] grid,
            SpecialKind[,] specials,
            GemType targetType,
            HashSet<Vector2Int> destination)
        {
            int rows = grid.GetLength(0);
            int cols = grid.GetLength(1);
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (grid[r, c] == targetType && specials[r, c] == SpecialKind.None)
                    {
                        destination.Add(new Vector2Int(r, c));
                    }
                }
            }
        }

        private static Vector2Int ChooseSpecialSpawnCell(
            List<Vector2Int> group,
            Vector2Int swapA,
            Vector2Int swapB,
            bool isInitialSwap)
        {
            if (isInitialSwap)
            {
                for (int i = 0; i < group.Count; i++)
                {
                    if (group[i] == swapB) return swapB;
                }
                for (int i = 0; i < group.Count; i++)
                {
                    if (group[i] == swapA) return swapA;
                }
            }

            List<Vector2Int> sorted = new List<Vector2Int>(group);
            sorted.Sort(CompareRowThenCol);
            return sorted[sorted.Count / 2];
        }

        private static int CompareRowThenCol(Vector2Int a, Vector2Int b)
        {
            int cmp = a.x.CompareTo(b.x);
            return cmp != 0 ? cmp : a.y.CompareTo(b.y);
        }

        /// <summary>
        /// He so sat thuong ATK theo so vien an trong 1 lan (Thao chot 2026-12-04):
        /// 1 vien 0.5, 2 vien 0.8, N vien (N>=3) = 1.0 + (N-3) x 0.1.
        /// </summary>
        public static float AtkDamageMultiplier(int gemCount)
        {
            if (gemCount <= 0)
            {
                return 0f;
            }

            if (gemCount == 1)
            {
                return 0.5f;
            }

            if (gemCount == 2)
            {
                return 0.8f;
            }

            return 1.0f + (gemCount - 3) * 0.1f;
        }

        /// <summary>
        /// Tong sat thuong ATK = max(1, he so x Atk hero - Def boss x (1 - pen/100)).
        /// Def chi tru 1 lan truoc khi chia 3 nhat; toi thieu 1 HP (Thao chot 2026-12-04).
        /// </summary>
        public static int CalculateAtkDamage(int gemCount, int heroAtk, int bossDef, int heroPen)
        {
            float effectiveDef = bossDef * (1f - heroPen / 100f);
            float total = AtkDamageMultiplier(gemCount) * heroAtk - effectiveDef;
            return Mathf.Max(1, Mathf.RoundToInt(total));
        }

        /// <summary>
        /// Sat thuong boss danh hero (Thao chot 2026-12-04 07:47):
        /// max(1, Atk boss - Def hero hieu qua x (1 - pen boss / 100)); Def hieu qua = heroDef + tempDef.
        /// Hien tai stageConfig.boss.pen = 0 (D07) nen Def hero khong bi giam.
        /// </summary>
        public static int CalculateBossDamage(int bossAtk, int heroDef, int tempDef, int bossPen)
        {
            int effectiveDef = Mathf.RoundToInt((heroDef + tempDef) * (1f - bossPen / 100f));
            return Mathf.Max(1, bossAtk - effectiveDef);
        }

        /// <summary>
        /// Ty le trung = Chinh xac - Ne boss (Thao chot 2026-12-04 08:19). Truot thi don ATK = 0 nhung gem van mat.
        /// </summary>
        public static bool RollHit(float accuracy, float bossDodge, float roll01)
        {
            return roll01 * 100f < accuracy - bossDodge;
        }

        /// <summary>
        /// Roll chi mang 1 lan / nhom ATK (Thao chot 2026-12-04 08:19): chi mang khi roll01 * 100 &lt; critRate.
        /// </summary>
        public static bool RollCrit(float critRate, float roll01)
        {
            return roll01 * 100f < critRate;
        }

        /// <summary>
        /// Nhan sat thuong chi mang theo % critDamage (Thao chot 2026-12-04 08:19: 200% = x2).
        /// </summary>
        public static int ApplyCrit(int damage, float critDamagePercent)
        {
            return Mathf.RoundToInt(damage * critDamagePercent / 100f);
        }

        /// <summary>
        /// Hero ne don boss khi roll01 * 100 &lt; heroDodge (Thao chot 2026-12-04 08:19).
        /// </summary>
        public static bool RollDodge(float heroDodge, float roll01)
        {
            return roll01 * 100f < heroDodge;
        }

        /// <summary>
        /// Tim tat ca o thuoc match 3+ vien cung loai lien tiep theo hang NGANG hoac DOC.
        /// grid[hang, cot]; ket qua Vector2Int(x = hang, y = cot), khong trung lap.
        /// </summary>
        public static List<Vector2Int> FindMatches(GemType[,] grid)
        {
            List<Vector2Int> result = new List<Vector2Int>();
            if (grid == null)
            {
                return result;
            }

            bool[,] matched = BuildMatchMask(grid);
            int rows = grid.GetLength(0);
            int cols = grid.GetLength(1);
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (matched[r, c])
                    {
                        result.Add(new Vector2Int(r, c));
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// Gom cac o match thanh nhom: cac o match cung loai ke nhau (4 huong) la 1 nhom
        /// (vd hinh L/T cung loai tinh la 1 nhom). Moi nhom ap hieu ung rieng.
        /// </summary>
        public static List<List<Vector2Int>> FindMatchGroups(GemType[,] grid)
        {
            List<List<Vector2Int>> groups = new List<List<Vector2Int>>();
            if (grid == null)
            {
                return groups;
            }

            bool[,] matched = BuildMatchMask(grid);
            int rows = grid.GetLength(0);
            int cols = grid.GetLength(1);
            bool[,] visited = new bool[rows, cols];
            Stack<Vector2Int> stack = new Stack<Vector2Int>();

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (!matched[r, c] || visited[r, c])
                    {
                        continue;
                    }

                    GemType type = grid[r, c];
                    List<Vector2Int> group = new List<Vector2Int>();
                    visited[r, c] = true;
                    stack.Push(new Vector2Int(r, c));

                    while (stack.Count > 0)
                    {
                        Vector2Int cur = stack.Pop();
                        group.Add(cur);
                        TryVisit(cur.x - 1, cur.y);
                        TryVisit(cur.x + 1, cur.y);
                        TryVisit(cur.x, cur.y - 1);
                        TryVisit(cur.x, cur.y + 1);
                    }

                    groups.Add(group);

                    void TryVisit(int nr, int nc)
                    {
                        if (nr < 0 || nr >= rows || nc < 0 || nc >= cols)
                        {
                            return;
                        }

                        if (visited[nr, nc] || !matched[nr, nc] || grid[nr, nc] != type)
                        {
                            return;
                        }

                        visited[nr, nc] = true;
                        stack.Push(new Vector2Int(nr, nc));
                    }
                }
            }

            return groups;
        }

        /// <summary>Con it nhat 1 nuoc doi 2 vien ke nhau tao match khong.</summary>
        public static bool HasAnyValidMove(GemType[,] grid)
        {
            int rows = grid.GetLength(0);
            int cols = grid.GetLength(1);
            GemType[,] work = (GemType[,])grid.Clone();
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (c + 1 < cols && SwapCreatesMatch(work, new Vector2Int(r, c), new Vector2Int(r, c + 1)))
                    {
                        return true;
                    }

                    if (r + 1 < rows && SwapCreatesMatch(work, new Vector2Int(r, c), new Vector2Int(r + 1, c)))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool HasAnyValidBoardAction(GemType[,] grid, SpecialKind[,] specials)
        {
            if (specials != null)
            {
                int rows = specials.GetLength(0);
                int cols = specials.GetLength(1);
                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        if (specials[r, c] == SpecialKind.B)
                        {
                            return true;
                        }

                        if (specials[r, c] != SpecialKind.None)
                        {
                            if (c + 1 < cols && specials[r, c + 1] != SpecialKind.None) return true;
                            if (r + 1 < rows && specials[r + 1, c] != SpecialKind.None) return true;
                        }
                    }
                }
            }

            return HasAnyValidMove(grid);
        }

        private static bool SwapCreatesMatch(GemType[,] work, Vector2Int a, Vector2Int b)
        {
            SwapCells(work, a, b);
            bool hasMatch = FindMatches(work).Count > 0;
            SwapCells(work, a, b);
            return hasMatch;
        }

        /// <summary>
        /// Boss AI chon nuoc doi hop le (Prompt 50):
        /// (1) Uu tien nuoc gay nhieu sat thuong ATK nhat cho hero (dung CalculateAtkDamage + AtkDamageMultiplier);
        /// (2) Neu khong co nuoc gay sat thuong, chon nuoc match duoc nhieu vien nhat;
        /// (3) Hoa thi chon ngau nhien.
        /// </summary>
        public static bool TryChooseBossMove(
            GemType[,] grid,
            int bossAtk,
            int heroEffectiveDef,
            int bossPen,
            out Vector2Int from,
            out Vector2Int to,
            out int estimatedAtkDamage,
            out int matchedGemCount,
            System.Random rng = null)
        {
            from = NoSelection;
            to = NoSelection;
            estimatedAtkDamage = 0;
            matchedGemCount = 0;
            if (grid == null)
            {
                return false;
            }

            int rows = grid.GetLength(0);
            int cols = grid.GetLength(1);
            GemType[,] work = (GemType[,])grid.Clone();
            List<BossMoveCandidate> candidates = new List<BossMoveCandidate>();

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (c + 1 < cols)
                    {
                        EvaluateBossMoveCandidate(work, new Vector2Int(r, c), new Vector2Int(r, c + 1), bossAtk, heroEffectiveDef, bossPen, candidates);
                    }

                    if (r + 1 < rows)
                    {
                        EvaluateBossMoveCandidate(work, new Vector2Int(r, c), new Vector2Int(r + 1, c), bossAtk, heroEffectiveDef, bossPen, candidates);
                    }
                }
            }

            if (candidates.Count == 0)
            {
                return false;
            }

            int maxAtk = 0;
            int maxGems = 0;
            for (int i = 0; i < candidates.Count; i++)
            {
                if (candidates[i].EstimatedAtkDamage > maxAtk)
                {
                    maxAtk = candidates[i].EstimatedAtkDamage;
                }

                if (candidates[i].MatchedGemCount > maxGems)
                {
                    maxGems = candidates[i].MatchedGemCount;
                }
            }

            List<BossMoveCandidate> best = new List<BossMoveCandidate>();
            if (maxAtk > 0)
            {
                for (int i = 0; i < candidates.Count; i++)
                {
                    if (candidates[i].EstimatedAtkDamage == maxAtk)
                    {
                        best.Add(candidates[i]);
                    }
                }
            }
            else
            {
                for (int i = 0; i < candidates.Count; i++)
                {
                    if (candidates[i].MatchedGemCount == maxGems)
                    {
                        best.Add(candidates[i]);
                    }
                }
            }

            int pick = rng != null ? rng.Next(best.Count) : UnityEngine.Random.Range(0, best.Count);
            BossMoveCandidate chosen = best[pick];
            from = chosen.From;
            to = chosen.To;
            estimatedAtkDamage = chosen.EstimatedAtkDamage;
            matchedGemCount = chosen.MatchedGemCount;
            return true;
        }

        private static void EvaluateBossMoveCandidate(
            GemType[,] work,
            Vector2Int a,
            Vector2Int b,
            int bossAtk,
            int heroEffectiveDef,
            int bossPen,
            List<BossMoveCandidate> candidates)
        {
            if (!SwapCreatesMatch(work, a, b))
            {
                return;
            }

            SwapCells(work, a, b);
            List<List<Vector2Int>> groups = FindMatchGroups(work);
            List<Vector2Int> matchedCells = FindMatches(work);
            int atkDamage = 0;
            for (int g = 0; g < groups.Count; g++)
            {
                List<Vector2Int> grp = groups[g];
                if (grp.Count > 0 && work[grp[0].x, grp[0].y] == GemType.Attack)
                {
                    atkDamage += CalculateAtkDamage(grp.Count, bossAtk, heroEffectiveDef, bossPen);
                }
            }
            SwapCells(work, a, b);

            candidates.Add(new BossMoveCandidate
            {
                From = a,
                To = b,
                EstimatedAtkDamage = atkDamage,
                MatchedGemCount = matchedCells.Count
            });
        }

        private static bool TryChooseBossSpecialFallback(SpecialKind[,] specials, out Vector2Int from, out Vector2Int to)
        {
            from = NoSelection;
            to = NoSelection;
            if (specials == null)
            {
                return false;
            }

            int rows = specials.GetLength(0);
            int cols = specials.GetLength(1);
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (specials[r, c] == SpecialKind.B)
                    {
                        from = new Vector2Int(r, c);
                        to = c + 1 < cols ? new Vector2Int(r, c + 1)
                            : (r + 1 < rows ? new Vector2Int(r + 1, c) : new Vector2Int(r, Mathf.Max(0, c - 1)));
                        return from != to;
                    }

                    if (specials[r, c] != SpecialKind.None)
                    {
                        if (c + 1 < cols && specials[r, c + 1] != SpecialKind.None)
                        {
                            from = new Vector2Int(r, c);
                            to = new Vector2Int(r, c + 1);
                            return true;
                        }

                        if (r + 1 < rows && specials[r + 1, c] != SpecialKind.None)
                        {
                            from = new Vector2Int(r, c);
                            to = new Vector2Int(r + 1, c);
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        private static bool[,] BuildMatchMask(GemType[,] grid)
        {
            int rows = grid.GetLength(0);
            int cols = grid.GetLength(1);
            bool[,] matched = new bool[rows, cols];

            // Ngang
            for (int r = 0; r < rows; r++)
            {
                int runStart = 0;
                for (int c = 1; c <= cols; c++)
                {
                    bool runEnds = c == cols || grid[r, c] != grid[r, runStart];
                    if (!runEnds)
                    {
                        continue;
                    }

                    if (c - runStart >= MinMatchLength)
                    {
                        for (int k = runStart; k < c; k++)
                        {
                            matched[r, k] = true;
                        }
                    }

                    runStart = c;
                }
            }

            // Doc
            for (int c = 0; c < cols; c++)
            {
                int runStart = 0;
                for (int r = 1; r <= rows; r++)
                {
                    bool runEnds = r == rows || grid[r, c] != grid[runStart, c];
                    if (!runEnds)
                    {
                        continue;
                    }

                    if (r - runStart >= MinMatchLength)
                    {
                        for (int k = runStart; k < r; k++)
                        {
                            matched[k, c] = true;
                        }
                    }

                    runStart = r;
                }
            }

            return matched;
        }

        private static void SwapCells(GemType[,] grid, Vector2Int a, Vector2Int b)
        {
            GemType tmp = grid[a.x, a.y];
            grid[a.x, a.y] = grid[b.x, b.y];
            grid[b.x, b.y] = tmp;
        }

        private static void SwapBoardCells(GemType[,] grid, SpecialKind[,] specials, Vector2Int a, Vector2Int b)
        {
            SwapCells(grid, a, b);
            if (specials != null)
            {
                SpecialKind tmp = specials[a.x, a.y];
                specials[a.x, a.y] = specials[b.x, b.y];
                specials[b.x, b.y] = tmp;
            }
        }

        private static bool AreAdjacent(Vector2Int a, Vector2Int b)
        {
            return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y) == 1;
        }

        private static bool InBounds(Vector2Int cell)
        {
            return cell.x >= 0 && cell.x < BoardSize && cell.y >= 0 && cell.y < BoardSize;
        }

        private static GemType RandomGem()
        {
            return (GemType)Random.Range(0, GemTypeCount);
        }

        /// <summary>Sinh ban ngau nhien khong co match san; o nao tao match thi random lai.</summary>
        private static GemType[,] GenerateBoardWithoutMatches(int rows, int cols)
        {
            GemType[,] grid = new GemType[rows, cols];
            for (int attempt = 0; attempt < MaxBoardGenerateAttempts; attempt++)
            {
                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        grid[r, c] = RandomGem();
                        int guard = 0;
                        while (CreatesMatchAt(grid, r, c) && guard < GemTypeCount * 4)
                        {
                            grid[r, c] = RandomGem();
                            guard++;
                        }
                    }
                }

                if (FindMatches(grid).Count == 0 && HasAnyValidMove(grid))
                {
                    return grid;
                }
            }

            Debug.LogWarning("[Match3BoardController] Could not generate a match-free board with a valid move; using last attempt.");
            return grid;
        }

        private static bool CreatesMatchAt(GemType[,] grid, int r, int c)
        {
            GemType t = grid[r, c];
            bool horizontal = c >= 2 && grid[r, c - 1] == t && grid[r, c - 2] == t;
            bool vertical = r >= 2 && grid[r - 1, c] == t && grid[r - 2, c] == t;
            return horizontal || vertical;
        }

        // ===================================================================================
        // Views + HUD
        // ===================================================================================

        private static Vector2 CellCenter(int row, int col)
        {
            // BoardFrame: anchor/pivot tren-trai, y xuong; luoi lui vao trong khung GridInset (Prompt 44).
            return new Vector2(GridInset + col * CellSize + CellSize * 0.5f, -(GridInset + row * CellSize + CellSize * 0.5f));
        }

        private void SpawnGemViews()
        {
            if (boardArea.GetComponent<RectMask2D>() == null)
            {
                RectMask2D mask = boardArea.gameObject.AddComponent<RectMask2D>();
                mask.padding = Vector4.zero;
            }

            _gemImages = new Image[BoardSize, BoardSize];
            for (int r = 0; r < BoardSize; r++)
            {
                for (int c = 0; c < BoardSize; c++)
                {
                    GameObject go = new GameObject($"Gem_{r}_{c}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(EventTrigger));
                    RectTransform rt = go.GetComponent<RectTransform>();
                    rt.SetParent(boardArea, false);
                    rt.anchorMin = new Vector2(0f, 1f);
                    rt.anchorMax = new Vector2(0f, 1f);
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.sizeDelta = new Vector2(GemDiameter, GemDiameter);
                    rt.anchoredPosition = CellCenter(r, c);

                    Image img = go.GetComponent<Image>();
                    img.raycastTarget = true;
                    img.preserveAspect = true;

                    Button btn = go.GetComponent<Button>();
                    btn.transition = Selectable.Transition.None;
                    btn.targetGraphic = img;
                    Navigation nav = btn.navigation;
                    nav.mode = Navigation.Mode.None;
                    btn.navigation = nav;
                    Image capturedImg = img;
                    btn.onClick.AddListener(() => OnGemImageClicked(capturedImg));

                    // Dung EventTrigger co san cua Unity UI (nhu goi y Viec 1(a) Prompt 40) cho keo tha gem dac biet B / A+A.
                    EventTrigger trigger = go.GetComponent<EventTrigger>();
                    EventTrigger.Entry downEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
                    downEntry.callback.AddListener(_ => OnGemImagePointerDown(capturedImg));
                    trigger.triggers.Add(downEntry);

                    EventTrigger.Entry upEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
                    upEntry.callback.AddListener(_ => OnGemImagePointerUp(capturedImg));
                    trigger.triggers.Add(upEntry);

                    EventTrigger.Entry dragEntry = new EventTrigger.Entry { eventID = EventTriggerType.Drag };
                    dragEntry.callback.AddListener(_ => OnGemImageDrag(capturedImg));
                    trigger.triggers.Add(dragEntry);

                    EventTrigger.Entry endDragEntry = new EventTrigger.Entry { eventID = EventTriggerType.EndDrag };
                    endDragEntry.callback.AddListener(ev => OnGemImageDragReleased(capturedImg, ev as PointerEventData));
                    trigger.triggers.Add(endDragEntry);

                    _gemImages[r, c] = img;
                }
            }

            // Vien chon + glow + 4 mui ten focus (Prompt 49 — sinh runtime lam con cua boardArea, khong luu vao scene).
            GameObject glowGo = new GameObject("Gem_FocusGlow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform glowRt = glowGo.GetComponent<RectTransform>();
            glowRt.SetParent(boardArea, false);
            glowRt.anchorMin = new Vector2(0f, 1f);
            glowRt.anchorMax = new Vector2(0f, 1f);
            glowRt.pivot = new Vector2(0.5f, 0.5f);
            float glowSize = GemDiameter * FocusGemScale;
            glowRt.sizeDelta = new Vector2(glowSize, glowSize);
            _focusGlow = glowGo.GetComponent<Image>();
            _focusGlow.sprite = CreateSoftCircleGlowSprite(GemDiameter, FocusGlowColor);
            _focusGlow.raycastTarget = false;
            glowGo.SetActive(false);

            GameObject ringGo = new GameObject("Gem_SelectionRing", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform ringRt = ringGo.GetComponent<RectTransform>();
            ringRt.SetParent(boardArea, false);
            ringRt.anchorMin = new Vector2(0f, 1f);
            ringRt.anchorMax = new Vector2(0f, 1f);
            ringRt.pivot = new Vector2(0.5f, 0.5f);
            float ringSize = SelectionRingSize * FocusGemScale;
            ringRt.sizeDelta = new Vector2(ringSize, ringSize);
            _selectionRing = ringGo.GetComponent<Image>();
            _selectionRing.sprite = CreateRingSprite(SelectionRingSize, FocusRingStrokePx, FocusRingColor);
            _selectionRing.raycastTarget = false;
            ringGo.SetActive(false);

            Sprite arrowSprite = CreateArrowSprite(FocusArrowSize, FocusArrowColor);
            string[] arrowNames = { "Gem_FocusArrow_Up", "Gem_FocusArrow_Down", "Gem_FocusArrow_Left", "Gem_FocusArrow_Right" };
            float[] arrowAngles = { 0f, 180f, 90f, -90f };
            _focusArrows = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                GameObject arrowGo = new GameObject(arrowNames[i], typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                RectTransform arrowRt = arrowGo.GetComponent<RectTransform>();
                arrowRt.SetParent(boardArea, false);
                arrowRt.anchorMin = new Vector2(0f, 1f);
                arrowRt.anchorMax = new Vector2(0f, 1f);
                arrowRt.pivot = new Vector2(0.5f, 0.5f);
                arrowRt.sizeDelta = new Vector2(FocusArrowSize, FocusArrowSize);
                arrowRt.localRotation = Quaternion.Euler(0f, 0f, arrowAngles[i]);
                Image arrowImg = arrowGo.GetComponent<Image>();
                arrowImg.sprite = arrowSprite;
                arrowImg.preserveAspect = true;
                arrowImg.raycastTarget = false;
                arrowGo.SetActive(false);
                _focusArrows[i] = arrowImg;
            }
        }

        private void SwapGemViewObjects(Vector2Int a, Vector2Int b)
        {
            if (_gemImages == null)
            {
                return;
            }

            Image imgA = _gemImages[a.x, a.y];
            Image imgB = _gemImages[b.x, b.y];
            _gemImages[a.x, a.y] = imgB;
            _gemImages[b.x, b.y] = imgA;

            if (imgB != null)
            {
                imgB.rectTransform.anchoredPosition = CellCenter(a.x, a.y);
                imgB.gameObject.name = $"Gem_{a.x}_{a.y}";
            }

            if (imgA != null)
            {
                imgA.rectTransform.anchoredPosition = CellCenter(b.x, b.y);
                imgA.gameObject.name = $"Gem_{b.x}_{b.y}";
            }
        }

        /// <summary>
        /// Cap nhat mang _gemImages theo du lieu sau CollapseAndRefillMask:
        /// vien con song di chuyen dung cot tu r_old -> r_new; vien bi xoa duoc tai dung cho vien moi sinh phia tren board;
        /// cot khong bi xoa giu nguyen hoan toan cac GameObject (chi dong bo sprite neu co vien dac biet moi tao tai cho).
        /// </summary>
        public List<ActiveGemFall> PrepareColumnFallViews(HashSet<Vector2Int> clearedCells)
        {
            ClearGemFocus();
            List<ActiveGemFall> falls = new List<ActiveGemFall>();
            if (_gemImages == null)
            {
                return falls;
            }

            bool[,] cleared = BuildClearedMask(BoardSize, BoardSize, clearedCells);
            List<Image> recycled = new List<Image>();

            for (int c = 0; c < BoardSize; c++)
            {
                recycled.Clear();
                for (int r = 0; r < BoardSize; r++)
                {
                    if (cleared[r, c])
                    {
                        recycled.Add(_gemImages[r, c]);
                    }
                }

                if (recycled.Count == 0)
                {
                    for (int r = 0; r < BoardSize; r++)
                    {
                        SpecialKind sp = _specials != null ? _specials[r, c] : SpecialKind.None;
                        _gemImages[r, c].sprite = GetGemSprite(_grid[r, c], sp);
                    }
                    continue;
                }

                int writeRow = BoardSize - 1;
                for (int r = BoardSize - 1; r >= 0; r--)
                {
                    if (cleared[r, c])
                    {
                        continue;
                    }

                    Image survivor = _gemImages[r, c];
                    _gemImages[writeRow, c] = survivor;
                    SpecialKind sp = _specials != null ? _specials[writeRow, c] : SpecialKind.None;
                    survivor.sprite = GetGemSprite(_grid[writeRow, c], sp);
                    survivor.gameObject.name = $"Gem_{writeRow}_{c}";

                    if (writeRow != r)
                    {
                        Vector2 startPos = CellCenter(r, c);
                        Vector2 endPos = CellCenter(writeRow, c);
                        survivor.rectTransform.anchoredPosition = startPos;
                        falls.Add(new ActiveGemFall
                        {
                            Rect = survivor.rectTransform,
                            StartPos = startPos,
                            EndPos = endPos,
                            Duration = GetFallDurationForCells(writeRow - r, isNewGem: false)
                        });
                    }
                    writeRow--;
                }

                int newCount = recycled.Count;
                for (int r = 0; r < newCount; r++)
                {
                    Image reused = recycled[r];
                    _gemImages[r, c] = reused;
                    SpecialKind sp = _specials != null ? _specials[r, c] : SpecialKind.None;
                    reused.sprite = GetGemSprite(_grid[r, c], sp);
                    reused.gameObject.name = $"Gem_{r}_{c}";

                    int startRow = r - newCount;
                    Vector2 startPos = CellCenter(startRow, c);
                    Vector2 endPos = CellCenter(r, c);
                    reused.rectTransform.anchoredPosition = startPos;
                    falls.Add(new ActiveGemFall
                    {
                        Rect = reused.rectTransform,
                        StartPos = startPos,
                        EndPos = endPos,
                        Duration = GetFallDurationForCells(r - startRow, isNewGem: true)
                    });
                }
            }

            return falls;
        }

        public float GetFallDurationForCells(int cellsFallen, bool isNewGem = false)
        {
            if (cellsFallen <= 0 || fallSecondsPerCell <= 0f)
            {
                return 0f;
            }

            float minBase = Mathf.Max(0f, fallMinDuration);
            float minimumDuration = Mathf.Max(minBase, isNewGem ? NewGemFallMinDuration : 0f);
            float maximumDuration = Mathf.Max(minimumDuration, fallMaxDuration);
            return Mathf.Clamp(cellsFallen * fallSecondsPerCell, minimumDuration, maximumDuration);
        }

        private bool ShouldAnimateFalls()
        {
            return Application.isPlaying && isActiveAndEnabled && GetFallDurationForCells(1) > 0f;
        }

        private IEnumerator AnimateFallsRoutine(List<ActiveGemFall> activeFalls)
        {
            if (activeFalls == null || activeFalls.Count == 0)
            {
                _isAnimatingGemFalls = false;
                yield break;
            }

            float maxDuration = 0f;
            for (int i = 0; i < activeFalls.Count; i++)
            {
                if (activeFalls[i].Duration > maxDuration)
                {
                    maxDuration = activeFalls[i].Duration;
                }
            }

            if (maxDuration <= 0f)
            {
                ApplyFallProgress(activeFalls, float.MaxValue);
                _isAnimatingGemFalls = false;
                yield break;
            }

            _isAnimatingGemFalls = true;
            float elapsed = 0f;
            while (elapsed < maxDuration)
            {
                elapsed += Time.deltaTime;
                ApplyFallProgress(activeFalls, elapsed);
                yield return null;
            }

            ApplyFallProgress(activeFalls, maxDuration);
            _isAnimatingGemFalls = false;
        }

        /// <summary>
        /// Chốt chặn vị trí sau khi rơi (Luật Prompt 89):
        /// trả true nếu mọi gem view đang hiển thị trên board đã ở đúng tọa độ đích CellCenter(r, c) trong sai số tolerance (mặc định 0.01).
        /// </summary>
        public bool AllGemsSettled(float tolerance = GemSettlePositionTolerance)
        {
            if (_gemImages == null)
            {
                return true;
            }

            float clampedTol = Mathf.Max(0f, tolerance);
            float tolSq = clampedTol * clampedTol;
            for (int r = 0; r < BoardSize; r++)
            {
                for (int c = 0; c < BoardSize; c++)
                {
                    Image img = _gemImages[r, c];
                    if (img == null)
                    {
                        continue;
                    }

                    Vector2 target = CellCenter(r, c);
                    Vector2 delta = img.rectTransform.anchoredPosition - target;
                    if (delta.sqrMagnitude > tolSq)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// Đợi đến khi tất cả gem về đúng vị trí đích (AllGemsSettled) trước khi cho phép bước xử lý tiếp theo chạy.
        /// Nếu quá 5 frame vẫn còn gem lệch vị trí -> đặt thẳng về đích + ghi cảnh báo để không bao giờ kẹt game.
        /// </summary>
        private IEnumerator WaitUntilAllGemsSettledRoutine()
        {
            if (AllGemsSettled(GemSettlePositionTolerance))
            {
                yield break;
            }

            _isAnimatingGemFalls = true;
            int waitedFrames = 0;
            while (!AllGemsSettled(GemSettlePositionTolerance) && waitedFrames < MaxGemSettleWaitFrames)
            {
                waitedFrames++;
                yield return null;
            }

            if (!AllGemsSettled(GemSettlePositionTolerance))
            {
                SnapAllGemPositionsToGridTargets();
                Debug.LogWarning($"[Match3Board] WaitUntilAllGemsSettledRoutine: còn gem chưa về đúng vị trí sau {MaxGemSettleWaitFrames} frame — đã ép đặt về vị trí đích.");
            }
            _isAnimatingGemFalls = false;
        }

        private void SnapAllGemPositionsToGridTargets()
        {
            if (_gemImages == null)
            {
                return;
            }

            for (int r = 0; r < BoardSize; r++)
            {
                for (int c = 0; c < BoardSize; c++)
                {
                    Image img = _gemImages[r, c];
                    if (img != null)
                    {
                        img.rectTransform.anchoredPosition = CellCenter(r, c);
                    }
                }
            }
        }

        /// <summary>Noi suy vi tri tung vien gem dang roi theo thoi gian da troi qua (dung chung cho runtime va test).</summary>
        public static void ApplyFallProgress(List<ActiveGemFall> activeFalls, float elapsed)
        {
            if (activeFalls == null)
            {
                return;
            }

            for (int i = 0; i < activeFalls.Count; i++)
            {
                ActiveGemFall fall = activeFalls[i];
                if (fall.Rect == null)
                {
                    continue;
                }

                float t = fall.Duration > 0f ? Mathf.Clamp01(elapsed / fall.Duration) : 1f;
                fall.Rect.anchoredPosition = Vector2.Lerp(fall.StartPos, fall.EndPos, t);
            }
        }

        /// <summary>
        /// Tinh toa do X muc tieu ma hero dung lai truoc mat boss dua tren attackStopDistance.
        /// </summary>
        public static float ComputeHeroAttackStopX(float homeX, float bossX, float stopDistance)
        {
            float distToBoss = Mathf.Abs(bossX - homeX);
            if (distToBoss <= stopDistance)
            {
                return homeX;
            }

            float dir = Mathf.Sign(bossX - homeX);
            return bossX - dir * stopDistance;
        }

        public float ResolveBossWorldXAtHeroZ(float heroZ)
        {
            if (bossRoot != null)
            {
                return bossRoot.position.x;
            }

            if (bossPlaceholderRect != null)
            {
                Canvas canvas = bossPlaceholderRect.GetComponentInParent<Canvas>();
                Camera uiCam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                    ? (canvas.worldCamera != null ? canvas.worldCamera : Camera.main)
                    : null;
                Vector3 bossWorldPos = bossPlaceholderRect.TransformPoint(bossPlaceholderRect.rect.center);
                if (canvas != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    Camera mainCam = Camera.main;
                    if (mainCam != null)
                    {
                        float planeDist = Mathf.Abs(heroZ - mainCam.transform.position.z);
                        Vector3 screenPt = RectTransformUtility.WorldToScreenPoint(null, bossWorldPos);
                        return mainCam.ScreenToWorldPoint(new Vector3(screenPt.x, screenPt.y, planeDist)).x;
                    }
                }
                else if (uiCam != null)
                {
                    float planeDist = Mathf.Abs(heroZ - uiCam.transform.position.z);
                    Vector3 screenPt = RectTransformUtility.WorldToScreenPoint(uiCam, bossWorldPos);
                    return uiCam.ScreenToWorldPoint(new Vector3(screenPt.x, screenPt.y, planeDist)).x;
                }

                return bossWorldPos.x;
            }

            return heroRoot != null ? heroRoot.position.x - 2f : -1.6f;
        }

        private static float ResolveAnimatorClipLength(Animator animator, string clipName)
        {
            if (animator == null || animator.runtimeAnimatorController == null)
            {
                return 0f;
            }

            AnimationClip[] clips = animator.runtimeAnimatorController.animationClips;
            for (int i = 0; i < clips.Length; i++)
            {
                if (clips[i] != null && clips[i].name == clipName)
                {
                    return clips[i].length;
                }
            }

            return 0f;
        }

        /// <summary>
        /// Chia tong sat thuong ATK thanh 3 nhat chem: moi nhat RoundToInt(tong / 3),
        /// nhat cuoi nhan phan du de tong 3 nhat bang dung tong ban dau (vd 75 -> 25/25/25, 100 -> 33/33/34).
        /// </summary>
        public static int[] SplitAtkDamageIntoThreeSlashes(int totalDamage)
        {
            if (totalDamage <= 0)
            {
                return new[] { 0, 0, 0 };
            }

            int basePerSlash = Mathf.RoundToInt(totalDamage / 3f);
            int lastSlash = totalDamage - basePerSlash * 2;
            return new[] { basePerSlash, basePerSlash, lastSlash };
        }

        private void ApplyPendingHeroAttackDamage(int slashDamage, int slashIndex = 0, int slashTotal = 1)
        {
            if (slashDamage <= 0)
            {
                return;
            }

            int before = bossCurrentHp;
            bossCurrentHp = Mathf.Max(0, bossCurrentHp - slashDamage);
            string slashTag = slashIndex > 0 ? $" {slashIndex}/{slashTotal}" : string.Empty;
            Debug.Log($"[Match3Board] HERO ATTACK SLASH{slashTag} -> damage {slashDamage}, boss HP {before} -> {bossCurrentHp}");
            RefreshHud();
        }

        /// <summary>
        /// Sat thuong don danh thuong cua Isaiah (1 nhat duy nhat, Prompt 54):
        /// max(1, Atk Isaiah - Def boss x (1 - pen Isaiah / 100)).
        /// Chi so Isaiah hien la so TAM tu Hero_Isaiah.asset (Atk 100, pen 0 — cho Thao chot so that).
        /// </summary>
        public static int CalculateIsaiahNormalAttackDamage(int isaiahAtk, int bossDef, int isaiahPen)
        {
            float effectiveDef = bossDef * (1f - isaiahPen / 100f);
            return Mathf.Max(1, Mathf.RoundToInt(isaiahAtk - effectiveDef));
        }

        public int ResolveIsaiahNormalAttackDamage()
        {
            if (!_hasActiveSupportHero || supportHeroConfig == null || stageConfig == null || stageConfig.boss == null)
            {
                return 0;
            }

            int effectiveBossDef = stageConfig.boss.defense + bossTempDefenseBonus;
            return CalculateIsaiahNormalAttackDamage(supportHeroConfig.attack, effectiveBossDef, supportHeroConfig.pen);
        }

        private void ApplyIsaiahNormalAttackDamage(int damage)
        {
            if (damage <= 0)
            {
                return;
            }

            int before = bossCurrentHp;
            bossCurrentHp = Mathf.Max(0, bossCurrentHp - damage);
            Debug.Log($"[Match3Board] ISAIAH NORMAL ATTACK -> damage {damage}, boss HP {before} -> {bossCurrentHp}");
            RefreshHud();
        }

        private IEnumerator PlayHeroAttackRoutine(int pendingAtkDamage, bool isCrit = false)
        {
            if (pendingAtkDamage <= 0)
            {
                yield break;
            }

            int isaiahDamage = ResolveIsaiahNormalAttackDamage();
            if (heroRoot == null)
            {
                ApplyPendingHeroAttackDamage(pendingAtkDamage);
                ApplyIsaiahNormalAttackDamage(isaiahDamage);
                yield break;
            }

            bool isaiahDone = true;
            if (_hasActiveSupportHero && supportHero != null && supportHero.IsSpawned && isaiahDamage > 0)
            {
                isaiahDone = false;
                _isaiahAttackCoroutine = StartCoroutine(PlayIsaiahAttackRoutine(isaiahDamage, () => isaiahDone = true));
            }
            else if (_hasActiveSupportHero && isaiahDamage > 0)
            {
                ApplyIsaiahNormalAttackDamage(isaiahDamage);
            }

            yield return PlayMainHeroAttackRoutine(pendingAtkDamage, isCrit);

            while (!isaiahDone)
            {
                yield return null;
            }

            _isaiahAttackCoroutine = null;
        }

        private IEnumerator PlayMainHeroAttackRoutine(int pendingAtkDamage, bool isCrit = false)
        {
            Animator animator = heroRoot.GetComponent<Animator>();
            Vector3 homePos = heroRoot.position;
            float bossX = ResolveBossWorldXAtHeroZ(homePos.z);
            float stopX = ComputeHeroAttackStopX(homePos.x, bossX, Mathf.Max(0.1f, attackStopDistance));
            float speed = Mathf.Max(0.01f, runSpeed);

            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.Play(HeroRunStateName, 0, 0f);
                animator.Update(0f);
            }

            while (!Mathf.Approximately(heroRoot.position.x, stopX))
            {
                Vector3 pos = heroRoot.position;
                float nextX = Mathf.MoveTowards(pos.x, stopX, speed * Time.deltaTime);
                heroRoot.position = new Vector3(nextX, pos.y, pos.z);
                if (Mathf.Approximately(nextX, stopX))
                {
                    break;
                }

                yield return null;
            }

            int[] slashDamages = SplitAtkDamageIntoThreeSlashes(pendingAtkDamage);
            for (int slashIndex = 0; slashIndex < HeroAttackStateNames.Length; slashIndex++)
            {
                float attackDuration = NormalAttackSlashEffect.DefaultDurationSeconds;
                if (animator != null && animator.runtimeAnimatorController != null)
                {
                    animator.Play(HeroAttackStateNames[slashIndex], 0, 0f);
                    animator.Update(0f);
                    float resolved = ResolveAnimatorClipLength(animator, HeroAttackClipNames[slashIndex]);
                    if (resolved > 0f)
                    {
                        attackDuration = resolved;
                    }
                }

                float hitDelay = attackDuration * 0.45f;
                if (hitDelay > 0f)
                {
                    yield return new WaitForSeconds(hitDelay);
                }

                ApplyPendingHeroAttackDamage(slashDamages[slashIndex], slashIndex + 1, HeroAttackStateNames.Length);
                SpawnHeroNormalAttackEffect(
                    homePos,
                    isCrit ? attackDuration : NormalAttackSlashEffect.DefaultDurationSeconds,
                    isCrit,
                    slashIndex + 1);

                float remaining = Mathf.Max(0f, attackDuration - hitDelay);
                if (remaining > 0f)
                {
                    yield return new WaitForSeconds(remaining);
                }
            }

            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.Play(HeroRunStateName, 0, 0f);
                animator.Update(0f);
            }

            while (!Mathf.Approximately(heroRoot.position.x, homePos.x))
            {
                Vector3 pos = heroRoot.position;
                float nextX = Mathf.MoveTowards(pos.x, homePos.x, speed * Time.deltaTime);
                heroRoot.position = new Vector3(nextX, pos.y, pos.z);
                if (Mathf.Approximately(nextX, homePos.x))
                {
                    break;
                }

                yield return null;
            }

            heroRoot.position = homePos;
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.Play(HeroStanceStateName, 0, 0f);
                animator.Update(0f);
            }
        }

        private IEnumerator PlayIsaiahAttackRoutine(int isaiahDamage, System.Action onComplete)
        {
            try
            {
                if (supportHero == null || isaiahDamage <= 0)
                {
                    yield break;
                }

                Vector3 homePos = supportHero.transform.position;

                // Isaiah is a ranged cleric: stands in place, extends hand (Attack1), and fires a holy projectile.
                supportHero.PlayNormalAttack();
                float resolved = supportHero.ResolveNormalAttackClipLength();
                float attackDuration = resolved > 0f ? resolved : NormalAttackSlashEffect.DefaultDurationSeconds;
                float castReleaseDelay = attackDuration * 0.35f;
                if (castReleaseDelay > 0f)
                {
                    yield return new WaitForSeconds(castReleaseDelay);
                }

                Vector3 origin = supportHero.GetAttackProjectileOrigin();
                Vector3 targetPos = ResolveIsaiahBossHitWorldPosition(homePos);
                float flightDuration = Mathf.Max(0.05f, isaiahProjectileFlightSeconds);
                float effectDuration = Mathf.Clamp(attackDuration, 0.5f, 1.2f);
                bool impacted = false;

                IsaiahAttackProjectile projectile = IsaiahAttackProjectile.Spawn(
                    origin,
                    targetPos,
                    isaiahAttackHitStarSprite,
                    isaiahAttackHitLightSprite,
                    isaiahAttackHitWaveSprite,
                    () =>
                    {
                        if (impacted)
                        {
                            return;
                        }

                        impacted = true;
                        ApplyIsaiahNormalAttackDamage(isaiahDamage);
                        SpawnIsaiahNormalAttackEffect(homePos, effectDuration);
                    },
                    flightDuration,
                    IsaiahAttackProjectile.DefaultWorldScale,
                    IsaiahAttackProjectile.DefaultArcHeight,
                    Camera.main);

                if (projectile != null)
                {
                    float waitElapsed = 0f;
                    float maxWait = flightDuration + 0.5f;
                    while (!impacted && projectile != null && !projectile.IsFinished && waitElapsed < maxWait)
                    {
                        waitElapsed += Time.deltaTime;
                        yield return null;
                    }
                }
                else if (flightDuration > 0f)
                {
                    yield return new WaitForSeconds(flightDuration);
                }

                if (!impacted)
                {
                    impacted = true;
                    ApplyIsaiahNormalAttackDamage(isaiahDamage);
                    SpawnIsaiahNormalAttackEffect(homePos, effectDuration);
                }

                float elapsedAfterCast = castReleaseDelay + flightDuration;
                float remaining = Mathf.Max(0f, attackDuration - elapsedAfterCast);
                if (remaining > 0f)
                {
                    yield return new WaitForSeconds(remaining);
                }

                supportHero.PlayBattleStance();
            }
            finally
            {
                onComplete?.Invoke();
            }
        }

        private void SpawnActiveBoss()
        {
            if (bossRoot == null)
            {
                return;
            }

            BossConfig boss = stageConfig != null ? stageConfig.boss : null;
            if (boss == null || boss.prefab == null)
            {
                return;
            }

            for (int i = bossRoot.childCount - 1; i >= 0; i--)
            {
                Transform existing = bossRoot.GetChild(i);
                existing.SetParent(null, false);
                Destroy(existing.gameObject);
            }

            GameObject spawned = GameRoot.Instance != null && GameRoot.Instance.BossFactory != null
                ? GameRoot.Instance.BossFactory.Create(boss.bossId, bossRoot, new[] { boss })
                : Instantiate(boss.prefab, bossRoot);

            if (spawned == null)
            {
                return;
            }

            _currentBossModel = spawned;
            spawned.transform.localPosition = Vector3.zero;
            spawned.transform.localRotation = Quaternion.identity;
            spawned.transform.localScale = Vector3.one;

            Renderer[] renderers = spawned.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length > 0)
            {
                Bounds bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                {
                    bounds.Encapsulate(renderers[i].bounds);
                }

                float worldDeltaY = bossRoot.position.y - bounds.min.y;
                float scaleY = Mathf.Max(0.001f, bossRoot.lossyScale.y);
                Vector3 localPos = spawned.transform.localPosition;
                localPos.y += worldDeltaY / scaleY;
                spawned.transform.localPosition = localPos;
            }

            if (bossAnimatorController != null)
            {
                Animator bossAnim = spawned.GetComponentInChildren<Animator>(true) ?? spawned.AddComponent<Animator>();
                bossAnim.runtimeAnimatorController = bossAnimatorController;
            }
        }

        private Vector3 ResolveBossHitWorldPosition(Vector3 attackerHomePos, float towardsCameraOffset)
        {
            if (bossRoot != null)
            {
                Renderer bossRenderer = bossRoot.GetComponentInChildren<Renderer>();
                Vector3 center = bossRenderer != null
                    ? bossRenderer.bounds.center
                    : bossRoot.position + Vector3.up * 0.9f;
                Camera cam = Camera.main;
                Vector3 toCam = cam != null
                    ? (cam.transform.position - center).normalized
                    : Vector3.forward;
                return center + toCam * towardsCameraOffset;
            }

            if (bossPlaceholderRect != null)
            {
                return NormalAttackSlashEffect.ResolveRectTransformWorldPosition(
                    bossPlaceholderRect,
                    attackerHomePos.z,
                    Camera.main,
                    towardsCameraOffset);
            }

            return new Vector3(ResolveBossWorldXAtHeroZ(attackerHomePos.z), attackerHomePos.y + 0.9f, attackerHomePos.z + towardsCameraOffset);
        }

        private Vector3 ResolveIsaiahBossHitWorldPosition(Vector3 isaiahHomePos)
        {
            return ResolveBossHitWorldPosition(isaiahHomePos, 0.40f);
        }

        private void SpawnIsaiahNormalAttackEffect(Vector3 isaiahHomePos, float effectDuration)
        {
            Vector3 hitPos = ResolveIsaiahBossHitWorldPosition(isaiahHomePos);
            Vector3 attackDir = hitPos - (supportHero != null ? supportHero.transform.position : isaiahHomePos);
            attackDir.y = 0f;
            attackDir.z = 0f;

            NormalAttackSlashEffect.Spawn(
                hitPos,
                attackDir,
                isaiahAttackHitStarSprite,
                isaiahAttackHitLightSprite,
                isaiahAttackHitWaveSprite,
                effectDuration,
                isaiahAttackEffectScale,
                Camera.main,
                NormalAttackSlashEffect.IsaiahMainColor,
                NormalAttackSlashEffect.IsaiahTrailColor,
                NormalAttackSlashEffect.IsaiahWindColor,
                sortingOrderOffset: 5,
                effectTag: "Isaiah");
        }

        private void SpawnHeroNormalAttackEffect(Vector3 heroHomePos, float attackDuration, bool isCrit = false, int hitIndex = 1)
        {
            Vector3 hitPos = ResolveBossHitWorldPosition(heroHomePos, 0.35f);

            Vector3 attackDir = heroRoot != null ? hitPos - heroRoot.position : Vector3.left;
            attackDir.y = 0f;
            attackDir.z = 0f;

            NormalAttackSlashEffect.Spawn(
                hitPos,
                attackDir,
                normalAttackSlashMainSprite,
                normalAttackSlashTrailSprite,
                normalAttackSlashWindSprite,
                attackDuration,
                normalAttackEffectScale,
                Camera.main,
                isCrit: isCrit,
                hitIndex: hitIndex);
        }

        private void RefreshAllGemViews()
        {
            if (_gemImages == null)
            {
                return;
            }

            for (int r = 0; r < BoardSize; r++)
            {
                for (int c = 0; c < BoardSize; c++)
                {
                    Image img = _gemImages[r, c];
                    if (img == null)
                    {
                        continue;
                    }

                    SpecialKind sp = _specials != null ? _specials[r, c] : SpecialKind.None;
                    img.sprite = GetGemSprite(_grid[r, c], sp);
                    img.rectTransform.anchoredPosition = CellCenter(r, c);
                    img.rectTransform.localScale = Vector3.one;
                    img.gameObject.name = $"Gem_{r}_{c}";
                }
            }

            if (_focusedCell != NoSelection && InBounds(_focusedCell))
            {
                SetGemFocus(_focusedCell.x, _focusedCell.y);
            }
        }

        /// <summary>
        /// Tra ve sprite anh that tuong ung voi (GemType, SpecialKind) — khong composite, khong overlay procedural (Prompt 46).
        /// </summary>
        public Sprite GetGemSprite(GemType type, SpecialKind special)
        {
            int idx = (int)type;
            if (special == SpecialKind.B)
            {
                return (_gemSpritesB != null && idx >= 0 && idx < _gemSpritesB.Length && _gemSpritesB[idx] != null)
                    ? _gemSpritesB[idx]
                    : gemSpriteB;
            }

            if (special == SpecialKind.A)
            {
                if (_gemSpritesA != null && idx >= 0 && idx < _gemSpritesA.Length && _gemSpritesA[idx] != null)
                {
                    return _gemSpritesA[idx];
                }

                return (gemSpritesA != null && idx >= 0 && idx < gemSpritesA.Length) ? gemSpritesA[idx] : null;
            }

            if (_gemSprites != null && idx >= 0 && idx < _gemSprites.Length && _gemSprites[idx] != null)
            {
                return _gemSprites[idx];
            }

            return (gemSprites != null && idx >= 0 && idx < gemSprites.Length) ? gemSprites[idx] : null;
        }

        public void RefreshBossName()
        {
            if (bossNameText != null && stageConfig != null && stageConfig.boss != null)
            {
                bossNameText.text = stageConfig.boss.displayName;
            }
        }

        private void RefreshHud()
        {
            RefreshBossName();
            int bossMax = stageConfig.boss.hp;
            if (bossHpValueText != null)
            {
                bossHpValueText.text = Match3ArenaController.FormatStatBar(bossCurrentHp, bossMax);
            }
            SetAnchorBarFill(bossHpFillImage, bossMax > 0 ? (float)bossCurrentHp / bossMax : 0f);

            Match3ArenaController.SetSegmentedBarFill(bossManaSegments, bossMana, manaMax);

            if (bossRageValueText != null)
            {
                bossRageValueText.text = bossRage.ToString();
            }
            SetAnchorBarFill(bossRageFillImage, rageMax > 0 ? (float)bossRage / rageMax : 0f);

            int heroMax = heroConfig.hp;
            if (heroShield > 0)
            {
                // Co khien (Prompt 45): thanh HP hero trang, day, so khien o giua.
                if (heroHpValueText != null)
                {
                    heroHpValueText.text = heroShield.ToString();
                    heroHpValueText.color = HeroShieldTextColor;
                }

                SetAnchorBarFill(heroHpFillImage, 1f);
                if (heroHpFillImage != null)
                {
                    heroHpFillImage.color = HeroShieldBarColor;
                }
            }
            else
            {
                if (heroHpValueText != null)
                {
                    heroHpValueText.text = Match3ArenaController.FormatStatBar(heroCurrentHp, heroMax);
                    heroHpValueText.color = _heroHpTextBaseColor;
                }

                SetAnchorBarFill(heroHpFillImage, heroMax > 0 ? (float)heroCurrentHp / heroMax : 0f);
                if (heroHpFillImage != null)
                {
                    heroHpFillImage.color = _heroHpFillBaseColor;
                }
            }

            // 5 doan Mana, moi doan = manaMax / 5 (= 50) — cung cach tinh voi Match3ArenaController.
            Match3ArenaController.SetSegmentedBarFill(heroManaSegments, heroMana, manaMax);

            if (heroRageValueText != null)
            {
                heroRageValueText.text = heroRage.ToString();
            }
            SetAnchorBarFill(heroRageFillImage, rageMax > 0 ? (float)heroRage / rageMax : 0f);

            if (turnCountText != null)
            {
                // Thao chot 2026-12-04 08:18: turnCount dem ca luot hero + luot boss (khac Prompt 40 chi dem luot nguoi choi).
                turnCountText.text = FormatTurnText(turnCount, currentTurnOwner);
            }
        }

        public static string FormatTurnText(int turn)
        {
            return FormatTurnText(turn, TurnOwner.Hero);
        }

        public static string FormatTurnText(int turn, TurnOwner owner)
        {
            return owner == TurnOwner.Boss
                ? "Lượt " + turn + " • Lượt của boss"
                : "Lượt " + turn + " • Lượt của bạn";
        }

        // Cung cach fill voi Match3ArenaController (anchorMax.x = ti le, an Image khi = 0).
        private static void SetAnchorBarFill(Image fillImage, float normalized)
        {
            if (fillImage == null)
            {
                return;
            }

            float clamped = Mathf.Clamp01(normalized);
            RectTransform rt = fillImage.rectTransform;
            rt.anchorMax = new Vector2(clamped, rt.anchorMax.y);
            fillImage.enabled = clamped > 0f;
        }

        // ===================================================================================
        // Gem art that (Prompt 46) + vong chon procedural O140px
        // ===================================================================================

        private void BuildGemSprites()
        {
            _gemSprites = new Sprite[GemTypeCount];
            _gemSpritesA = new Sprite[GemTypeCount];
            _gemSpritesB = new Sprite[GemTypeCount];

            if (gemSprites == null || gemSprites.Length < GemTypeCount ||
                gemSpritesA == null || gemSpritesA.Length < GemTypeCount ||
                gemSpriteB == null)
            {
                Debug.LogError("[Match3BoardController] Real gem sprites (gemSprites/gemSpritesA/gemSpriteB) are not fully assigned.", this);
            }

            for (int i = 0; i < GemTypeCount; i++)
            {
                _gemSprites[i] = (gemSprites != null && i < gemSprites.Length) ? gemSprites[i] : null;
                _gemSpritesA[i] = (gemSpritesA != null && i < gemSpritesA.Length) ? gemSpritesA[i] : null;
                _gemSpritesB[i] = gemSpriteB;

                if (_gemSprites[i] == null || _gemSpritesA[i] == null)
                {
                    Debug.LogError($"[Match3BoardController] Missing real gem sprite for {(GemType)i}.", this);
                }
            }
        }

        private Sprite CreateRingSprite(int size, float strokePx, Color ringColor)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];
            float cx = size * 0.5f;
            float cy = size * 0.5f;
            float outerR = size * 0.5f - 1.5f;
            float innerR = outerR - strokePx;

            for (int y = 0; y < size; y++)
            {
                float dy = (y + 0.5f) - cy;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float aOuter = Mathf.Clamp01(0.75f - (r - outerR));
                    float aInner = Mathf.Clamp01(0.75f - (innerR - r));
                    float alpha = aOuter * aInner;
                    if (alpha > 0.005f)
                    {
                        Color c = ringColor;
                        c.a *= alpha;
                        pixels[y * size + x] = c;
                    }
                    else
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                    }
                }
            }

            tex.SetPixels32(pixels);
            return RegisterTexture(tex);
        }

        private Sprite CreateSoftCircleGlowSprite(int size, Color glowColor)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];
            float cx = size * 0.5f;
            float cy = size * 0.5f;
            float radius = size * 0.5f - 1f;

            for (int y = 0; y < size; y++)
            {
                float dy = (y + 0.5f) - cy;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float norm = radius > 0f ? dist / radius : 1f;
                    float falloff = Mathf.Clamp01(1f - norm);
                    float alpha = falloff * falloff;
                    if (alpha > 0.005f)
                    {
                        Color c = glowColor;
                        c.a *= alpha;
                        pixels[y * size + x] = c;
                    }
                    else
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                    }
                }
            }

            tex.SetPixels32(pixels);
            return RegisterTexture(tex);
        }

        private Sprite CreateArrowSprite(int size, Color arrowColor)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];
            float minY = size * 0.18f;
            float maxY = size * 0.86f;
            float halfSpan = size * 0.38f;
            float cx = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                float fy = y + 0.5f;
                for (int x = 0; x < size; x++)
                {
                    float fx = x + 0.5f;
                    float alpha = 0f;
                    if (fy >= minY && fy <= maxY)
                    {
                        float t = Mathf.Clamp01((maxY - fy) / (maxY - minY));
                        float allowedHalfWidth = halfSpan * t;
                        float dx = Mathf.Abs(fx - cx);
                        alpha = Mathf.Clamp01(1.2f - (dx - allowedHalfWidth));
                        if (fy - minY < 1f)
                        {
                            alpha = Mathf.Min(alpha, Mathf.Clamp01(fy - minY));
                        }
                    }

                    if (alpha > 0.005f)
                    {
                        Color c = arrowColor;
                        c.a *= alpha;
                        pixels[y * size + x] = c;
                    }
                    else
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                    }
                }
            }

            tex.SetPixels32(pixels);
            return RegisterTexture(tex);
        }

        private Sprite RegisterTexture(Texture2D tex)
        {
            tex.hideFlags = HideFlags.DontSave;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.Apply(false, false);

            Sprite sprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            sprite.hideFlags = HideFlags.DontSave;

            _runtimeTextures.Add(tex);
            _runtimeSprites.Add(sprite);
            return sprite;
        }

        private void ReleaseRuntimeSprites()
        {
            for (int i = 0; i < _runtimeSprites.Count; i++)
            {
                if (_runtimeSprites[i] != null)
                {
                    Destroy(_runtimeSprites[i]);
                }
            }
            _runtimeSprites.Clear();

            for (int i = 0; i < _runtimeTextures.Count; i++)
            {
                if (_runtimeTextures[i] != null)
                {
                    Destroy(_runtimeTextures[i]);
                }
            }
            _runtimeTextures.Clear();
        }
    }
}
