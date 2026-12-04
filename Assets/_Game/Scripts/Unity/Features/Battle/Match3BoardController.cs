using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Loai gem tren ban Match-3 (Thao chot 2026-12-04: 5 loai, moi loai 1 hieu ung khi an).
    /// </summary>
    public enum GemType
    {
        Attack = 0,  // Do        — gay sat thuong theo % Atk
        Defense = 1, // Vang      — +Def tam thoi
        Rage = 2,    // Tim       — +No
        Mana = 3,    // Xanh duong — +Mana
        Heal = 4     // Xanh la   — hoi HP
    }

    /// <summary>
    /// Chủ lượt hiện tại (Thao chốt 2026-12-04 08:18: Hero turn 1, Boss turn 2, xoay vòng).
    /// </summary>
    public enum TurnOwner
    {
        Hero = 0,
        Boss = 1
    }

    /// <summary>
    /// Logic ban Match-3 7x7 (Prompt 40 + Prompt 41): doi vien, tim match ngang/doc 3+, xoa + ap hieu ung theo loai gem,
    /// roi/cascade, luot xoay vong hero <-> boss, bonus turn khi match >3 vien, boss phan don, thang/thua.
    /// Gem TAM ve bang code (hinh tron procedural 5 mau), khong dung file anh.
    /// Gem sinh luc chay lam con cua BoardFrame (khong luu vao scene).
    /// </summary>
    public class Match3BoardController : MonoBehaviour
    {
        // ===== Bang mapping mau <-> loai gem (Thao chot 2026-12-04 08:06). Sua mau o day (5 dong). =====
        public static readonly Color32[] GemTypeColors =
        {
            new Color32(0xE8, 0x45, 0x45, 0xFF), // GemType.Attack  — Do        #E84545
            new Color32(0xF2, 0xC9, 0x4C, 0xFF), // GemType.Defense — Vang      #F2C94C
            new Color32(0x8E, 0x44, 0xAD, 0xFF), // GemType.Rage    — Tim       #8E44AD
            new Color32(0x2E, 0x86, 0xDE, 0xFF), // GemType.Mana    — Xanh duong #2E86DE
            new Color32(0x27, 0xAE, 0x60, 0xFF), // GemType.Heal    — Xanh la   #27AE60
        };

        public const int GemTypeCount = 5;
        public const int BoardSize = 7;          // Ban 7x7 (bo cuc da chot 2026-12-02)
        private const float CellSize = 128f;     // O 128px
        private const int GemDiameter = 116;     // Gem O116 can giua o
        private const int SelectionRingSize = 124;
        private const int MinMatchLength = 3;
        private const int MaxCascadePasses = 64; // Chan vong lap vo han khi cascade
        private const int MaxBoardGenerateAttempts = 64;

        [Header("Configs")]
        public StageConfig stageConfig;
        public HeroConfig heroConfig;

        [Header("Board")]
        public RectTransform boardArea; // BoardFrame — gem sinh lam con

        [Header("Hero HUD")]
        public Image[] heroManaSegments;
        public Image heroRageFillImage;
        public TMP_Text heroRageValueText;
        public Image heroHpFillImage;
        public TMP_Text heroHpValueText;

        [Header("Boss HUD")]
        public Image bossHpFillImage;
        public TMP_Text bossHpValueText;

        [Header("Turn / Overlays")]
        public TMP_Text turnCountText;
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

        private GemType[,] _grid;
        private Image[,] _gemImages;
        private Sprite[] _gemSprites;
        private Image _selectionRing;
        private Vector2Int _selected = NoSelection;
        private bool _boardLocked;

        private int turnCount;
        private int bossCurrentHp;
        private int heroCurrentHp;
        private int heroMana;
        private int heroRage;
        private int tempDefenseBonus;
        private TurnOwner currentTurnOwner;
        private bool isHeroTurn;
        private int bonusTurns;

        private readonly List<Texture2D> _runtimeTextures = new List<Texture2D>();
        private readonly List<Sprite> _runtimeSprites = new List<Sprite>();

        private static readonly Vector2Int NoSelection = new Vector2Int(-1, -1);

        public int TurnCount => turnCount;
        public int BossCurrentHp => bossCurrentHp;
        public int HeroCurrentHp => heroCurrentHp;
        public int HeroMana => heroMana;
        public int HeroRage => heroRage;
        public int TempDefenseBonus => tempDefenseBonus;
        public bool IsBoardLocked => _boardLocked;
        public TurnOwner CurrentTurnOwner => currentTurnOwner;
        public bool IsHeroTurn => isHeroTurn;
        public int BonusTurns => bonusTurns;

        public GemType GetGem(int row, int col) => _grid[row, col];

        /// <summary>Ban sao luoi hien tai ([hang, cot]) — dung de tim nuoc di khi choi thu.</summary>
        public GemType[,] CopyGrid() => (GemType[,])_grid.Clone();

        private void Start()
        {
            if (stageConfig == null || stageConfig.boss == null || heroConfig == null || boardArea == null)
            {
                Debug.LogError("[Match3BoardController] stageConfig/boss/heroConfig/boardArea is not assigned.", this);
                enabled = false;
                return;
            }

            // Chi so tich luy trong tran deu bat dau tu gia tri ban dau (Thao chot 2026-12-04 08:06).
            turnCount = 1;
            bossCurrentHp = stageConfig.boss.hp;
            heroCurrentHp = heroConfig.hp;
            heroMana = 0;
            heroRage = 0;
            tempDefenseBonus = 0;
            currentTurnOwner = TurnOwner.Hero;
            isHeroTurn = true;
            bonusTurns = 0;
            _boardLocked = false;
            _selected = NoSelection;

            if (winPanel != null)
            {
                winPanel.SetActive(false);
            }

            if (losePanel != null)
            {
                losePanel.SetActive(false);
            }

            BuildGemSprites();
            _grid = GenerateBoardWithoutMatches(BoardSize, BoardSize);
            SpawnGemViews();
            RefreshAllGemViews();
            RefreshHud();
        }

        private void OnDestroy()
        {
            ReleaseRuntimeSprites();
        }

        // ===================================================================================
        // Input
        // ===================================================================================

        private void OnGemClicked(int row, int col)
        {
            if (_boardLocked || !isHeroTurn)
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
            if (_selectionRing == null)
            {
                return;
            }

            if (cell == NoSelection)
            {
                _selectionRing.gameObject.SetActive(false);
                return;
            }

            RectTransform ringRt = _selectionRing.rectTransform;
            ringRt.anchoredPosition = CellCenter(cell.x, cell.y);
            _selectionRing.gameObject.SetActive(true);
            ringRt.SetAsLastSibling();
        }

        /// <summary>
        /// Doi 2 vien ke nhau (x = hang, y = cot). Khong co match -> doi ve cho cu, khong tinh luot.
        /// Co match -> +1 luot, xoa + ap hieu ung + roi/cascade. Tra ve true neu doi hop le.
        /// </summary>
        public bool TrySwap(Vector2Int a, Vector2Int b)
        {
            if (_boardLocked || !isHeroTurn || !InBounds(a) || !InBounds(b) || !AreAdjacent(a, b))
            {
                return false;
            }

            SwapCells(_grid, a, b);
            if (FindMatches(_grid).Count == 0)
            {
                SwapCells(_grid, a, b);
                RefreshAllGemViews();
                return false;
            }

            List<List<Vector2Int>> groups = FindMatchGroups(_grid);

            int pass = 0;
            while (groups.Count > 0 && pass < MaxCascadePasses)
            {
                for (int i = 0; i < groups.Count; i++)
                {
                    ApplyGroupEffect(groups[i], pass);
                }

                ClearCollapseAndRefill(groups);
                groups = FindMatchGroups(_grid);
                pass++;
            }

            if (bossCurrentHp <= 0)
            {
                bossCurrentHp = 0;
                _boardLocked = true;
                Select(NoSelection);
                if (winPanel != null)
                {
                    winPanel.SetActive(true);
                }

                RefreshAllGemViews();
                RefreshHud();
                return true;
            }

            // Bonus turn (Thao chot 2026-12-04 08:18 + 10:25): match >3 vien (lan doi dau hay cascade) -> +1 turn di ngay truoc luot doi thu.
            if (bonusTurns > 0)
            {
                bonusTurns--;
                turnCount++;
                currentTurnOwner = TurnOwner.Hero;
                isHeroTurn = true;
            }
            else
            {
                ExecuteBossTurn();
            }

            if (!_boardLocked && !HasAnyValidMove(_grid))
            {
                // Khong con nuoc di -> sinh lai ban moi (khong match san) de khong ket van.
                _grid = GenerateBoardWithoutMatches(BoardSize, BoardSize);
            }

            RefreshAllGemViews();
            RefreshHud();
            return true;
        }

        private void ExecuteBossTurn()
        {
            // Luot cua boss (Thao chot 2026-12-04 08:18): turnCount dem ca luot hero + luot boss.
            turnCount++;
            currentTurnOwner = TurnOwner.Boss;
            isHeroTurn = false;
            if (turnCountText != null)
            {
                turnCountText.text = FormatTurnText(turnCount, currentTurnOwner);
            }

            bool dodged = RollDodge(heroConfig.dodge, Random.value);
            if (dodged)
            {
                Debug.Log($"[Match3Board] Boss turn {turnCount}: hero DODGED (dodge={heroConfig.dodge}%)");
            }
            else
            {
                int before = heroCurrentHp;
                int bossDamage = CalculateBossDamage(stageConfig.boss.attack, heroConfig.defense, tempDefenseBonus, stageConfig.boss.pen);
                heroCurrentHp = Mathf.Max(0, heroCurrentHp - bossDamage);
                Debug.Log($"[Match3Board] Boss turn {turnCount}: boss atk={stageConfig.boss.attack}, pen={stageConfig.boss.pen}, heroDef={heroConfig.defense}+{tempDefenseBonus} -> damage {bossDamage}, hero HP {before} -> {heroCurrentHp}");
            }

            if (heroCurrentHp <= 0)
            {
                heroCurrentHp = 0;
                _boardLocked = true;
                Select(NoSelection);
                if (losePanel != null)
                {
                    losePanel.SetActive(true);
                }
                return;
            }

            // Hero con song -> chuyen sang luot hero tiep theo.
            turnCount++;
            currentTurnOwner = TurnOwner.Hero;
            isHeroTurn = true;
        }

        // ===================================================================================
        // Hieu ung theo loai gem (tinh theo vien, moi nhom match tinh rieng)
        // ===================================================================================

        private void ApplyGroupEffect(List<Vector2Int> group, int cascadePass)
        {
            if (group == null || group.Count == 0)
            {
                return;
            }

            GemType type = _grid[group[0].x, group[0].y];
            int n = group.Count;

            // Thao chot 2026-12-04 08:18 + 10:25: moi nhom match >3 vien cung mau (lan doi dau hay cascade) deu +1 bonus turn, cong don.
            if (n > MinMatchLength)
            {
                bonusTurns++;
                Debug.Log($"[Match3Board] pass {cascadePass}: match {n} ({type}) -> +1 bonus turn (pending={bonusTurns})");
            }

            switch (type)
            {
                case GemType.Attack:
                {
                    int before = bossCurrentHp;
                    // Thu tu tinh cho 1 nhom ATK (Thao chot 2026-12-04 08:19):
                    // (1) total = CalculateAtkDamage(N, heroAtk, bossDef, heroPen) — Def tru 1 lan truoc khi chia 3 nhat.
                    // (2) roll trung 1 lan/nhom: truot -> sat thuong nhom = 0 (gem van mat).
                    // (3) trung + roll crit 1 lan/nhom: chi mang -> total = ApplyCrit(total, heroConfig.critDamage).
                    // (4) ap total vao HP boss (chia 3 nhat chem chi la hien thi, chua co animation).
                    int total = CalculateAtkDamage(n, heroConfig.attack, stageConfig.boss.defense, heroConfig.pen);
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

                    bossCurrentHp = Mathf.Max(0, bossCurrentHp - total);
                    Debug.Log($"[Match3Board] pass {cascadePass}: ATK x{n} (hit={hit}, crit={crit}) -> damage {total} (moi nhat ~{total / 3f:0.##}), boss HP {before} -> {bossCurrentHp}");
                    break;
                }
                case GemType.Defense:
                {
                    int before = tempDefenseBonus;
                    tempDefenseBonus += n * defPerGem;
                    Debug.Log($"[Match3Board] pass {cascadePass}: DEF x{n} -> Def tam thoi {before} -> {tempDefenseBonus}");
                    break;
                }
                case GemType.Rage:
                {
                    int before = heroRage;
                    heroRage = Mathf.Min(heroRage + n * ragePerGem, rageMax);
                    Debug.Log($"[Match3Board] pass {cascadePass}: RAGE x{n} -> No {before} -> {heroRage}");
                    break;
                }
                case GemType.Mana:
                {
                    int before = heroMana;
                    heroMana = Mathf.Min(heroMana + n * manaPerGem, manaMax);
                    Debug.Log($"[Match3Board] pass {cascadePass}: MANA x{n} -> Mana {before} -> {heroMana}");
                    break;
                }
                case GemType.Heal:
                {
                    int before = heroCurrentHp;
                    heroCurrentHp = Mathf.Min(heroCurrentHp + n * hpPerGem, heroConfig.hp);
                    Debug.Log($"[Match3Board] pass {cascadePass}: HEAL x{n} -> hero HP {before} -> {heroCurrentHp}");
                    break;
                }
            }
        }

        private void ClearCollapseAndRefill(List<List<Vector2Int>> groups)
        {
            int rows = _grid.GetLength(0);
            int cols = _grid.GetLength(1);
            bool[,] cleared = new bool[rows, cols];
            for (int g = 0; g < groups.Count; g++)
            {
                for (int i = 0; i < groups[g].Count; i++)
                {
                    cleared[groups[g][i].x, groups[g][i].y] = true;
                }
            }

            // Moi cot: vien phia tren roi xuong lap cho trong, vien moi random sinh tu hang tren cung.
            for (int c = 0; c < cols; c++)
            {
                int writeRow = rows - 1;
                for (int r = rows - 1; r >= 0; r--)
                {
                    if (!cleared[r, c])
                    {
                        _grid[writeRow, c] = _grid[r, c];
                        writeRow--;
                    }
                }

                for (int r = writeRow; r >= 0; r--)
                {
                    _grid[r, c] = RandomGem();
                }
            }
        }

        // ===================================================================================
        // Static logic (test EditMode duoc, khong can scene)
        // ===================================================================================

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

        private static bool SwapCreatesMatch(GemType[,] work, Vector2Int a, Vector2Int b)
        {
            SwapCells(work, a, b);
            bool hasMatch = FindMatches(work).Count > 0;
            SwapCells(work, a, b);
            return hasMatch;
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
            // BoardFrame: anchor/pivot tren-trai, y xuong.
            return new Vector2(col * CellSize + CellSize * 0.5f, -(row * CellSize + CellSize * 0.5f));
        }

        private void SpawnGemViews()
        {
            _gemImages = new Image[BoardSize, BoardSize];
            for (int r = 0; r < BoardSize; r++)
            {
                for (int c = 0; c < BoardSize; c++)
                {
                    GameObject go = new GameObject($"Gem_{r}_{c}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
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
                    int capturedRow = r;
                    int capturedCol = c;
                    btn.onClick.AddListener(() => OnGemClicked(capturedRow, capturedCol));

                    _gemImages[r, c] = img;
                }
            }

            // Vien chon: vong vang procedural (TAM) dat de len vien dang chon.
            GameObject ringGo = new GameObject("Gem_SelectionRing", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform ringRt = ringGo.GetComponent<RectTransform>();
            ringRt.SetParent(boardArea, false);
            ringRt.anchorMin = new Vector2(0f, 1f);
            ringRt.anchorMax = new Vector2(0f, 1f);
            ringRt.pivot = new Vector2(0.5f, 0.5f);
            ringRt.sizeDelta = new Vector2(SelectionRingSize, SelectionRingSize);
            _selectionRing = ringGo.GetComponent<Image>();
            _selectionRing.sprite = CreateRingSprite(SelectionRingSize, 7f, new Color32(0xFF, 0xD5, 0x4A, 0xFF));
            _selectionRing.raycastTarget = false;
            ringGo.SetActive(false);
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
                    _gemImages[r, c].sprite = _gemSprites[(int)_grid[r, c]];
                }
            }
        }

        private void RefreshHud()
        {
            int bossMax = stageConfig.boss.hp;
            if (bossHpValueText != null)
            {
                bossHpValueText.text = Match3ArenaController.FormatStatBar(bossCurrentHp, bossMax);
            }
            SetAnchorBarFill(bossHpFillImage, bossMax > 0 ? (float)bossCurrentHp / bossMax : 0f);

            int heroMax = heroConfig.hp;
            if (heroHpValueText != null)
            {
                heroHpValueText.text = Match3ArenaController.FormatStatBar(heroCurrentHp, heroMax);
            }
            SetAnchorBarFill(heroHpFillImage, heroMax > 0 ? (float)heroCurrentHp / heroMax : 0f);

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
        // Procedural sprites (theo mau HeroController.RegisterTexture / CreateCircleFillSprite / CreateCircleRingSprite)
        // ===================================================================================

        private void BuildGemSprites()
        {
            _gemSprites = new Sprite[GemTypeCount];
            for (int i = 0; i < GemTypeCount; i++)
            {
                _gemSprites[i] = CreateGemSprite(GemDiameter, GemTypeColors[i]);
            }
        }

        /// <summary>Gem tron TAM: shading gia 3D (tam sang lech tren-trai, vien toi) + dom sang nho.</summary>
        private Sprite CreateGemSprite(int size, Color32 baseColor32)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];
            Color baseColor = baseColor32;
            float cx = size * 0.5f;
            float cy = size * 0.5f;
            float radius = size * 0.5f - 1.5f;
            float rimPx = 5f;
            // Texture y huong len: diem sang lech tren-trai.
            float hx = cx - radius * 0.32f;
            float hy = cy + radius * 0.32f;
            float specX = cx - radius * 0.38f;
            float specY = cy + radius * 0.42f;
            float specR = radius * 0.24f;

            for (int y = 0; y < size; y++)
            {
                float py = y + 0.5f;
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f;
                    float dx = px - cx;
                    float dy = py - cy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(0.75f - (dist - radius));
                    if (alpha <= 0f)
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float hdx = px - hx;
                    float hdy = py - hy;
                    float hd = Mathf.Clamp01(Mathf.Sqrt(hdx * hdx + hdy * hdy) / (radius * 1.45f));
                    float shade = Mathf.Lerp(1.35f, 0.62f, hd);
                    Color col = new Color(
                        Mathf.Clamp01(baseColor.r * shade),
                        Mathf.Clamp01(baseColor.g * shade),
                        Mathf.Clamp01(baseColor.b * shade),
                        1f);

                    // Vien toi
                    float rimT = Mathf.Clamp01((dist - (radius - rimPx)) / rimPx);
                    col = Color.Lerp(col, new Color(baseColor.r * 0.45f, baseColor.g * 0.45f, baseColor.b * 0.45f, 1f), rimT);

                    // Dom sang (specular)
                    float sdx = px - specX;
                    float sdy = (py - specY) * 1.35f;
                    float sd = Mathf.Sqrt(sdx * sdx + sdy * sdy) / specR;
                    if (sd < 1f)
                    {
                        float s = (1f - sd) * 0.6f;
                        col = Color.Lerp(col, Color.white, s);
                    }

                    col.a = alpha;
                    pixels[y * size + x] = col;
                }
            }

            tex.SetPixels32(pixels);
            return RegisterTexture(tex);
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
