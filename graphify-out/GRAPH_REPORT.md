# Graph Report - RPGWaifuPluzze  (2026-12-09)

## Corpus Check
- 73 files · ~126,892 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 1631 file(s) not represented in the graph (top: .meta 1347, .asset 119, .fbx 37)
- WARNING: 1631 of 2594 files seen (63%) have no supported extractor and are missing from this graph entirely. It may look complete while representing only part of the codebase.

## Summary
- 1896 nodes · 4646 edges · 105 communities (49 shown, 56 thin omitted)
- Extraction: 98% EXTRACTED · 2% INFERRED · 0% AMBIGUOUS · INFERRED: 77 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `1462a346`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- BagGridController.RefreshHeroStatsUI
- HeroCostumeController
- com.unity.render-pipelines.core
- KiemVuSkillEffect
- com.unity.modules.physics@1.0.0
- GameObject
- Transform
- Vector2Int
- GameRoot
- Match3SupportHeroController
- manifest.json
- ItemUpgradePopupController
- BattleController
- com.unity.ext.nunit
- BagGridController
- dependencies
- HoTheSkillEffect
- NormalAttackSlashEffect
- TrongKichSkillEffect
- TransformTunerTab
- PlayerSaveData
- Match3SkillController
- com.unity.burst
- HeroController
- Color32
- com.unity.modules.imageconversion
- ReadmeEditor
- Image
- Vector2Int
- BagItemPlaceholderData
- HeroRuntimeStatsUtility.CalculateHeroStats
- ItemUpgradePopupController.Refresh
- com.unity.modules.terrain@1.0.0
- IsaiahCostumeAssembler.SwapCostume
- com.unity.modules.ui@1.0.0
- com.unity.test-framework@1.4.6
- ItemUpgradeCalculator
- ItemUpgradePopupController.OnConfirmClicked
- com.unity.modules.assetbundle
- com.unity.modules.audio@1.0.0
- com.unity.modules.subsystems@1.0.0
- Match3BoardController
- dependencies
- com.unity.modules.imageconversion
- RPGWaifuPluzze.Unity
- ItemUpgradePopupPlayModeTests
- HeroController.RefreshHeroFromConfig
- com.unity.collab-proxy
- ScriptableObject
- Vector3
- RectTransform
- BagEquipSlot
- dependencies
- CharacterPositionConfigStore
- DevOverlayController
- HeroController.ConfigureHeroCardVisuals
- MonoBehaviour
- com.unity.ide.vscode
- com.unity.ide.rider@3.0.38
- com.unity.ide.visualstudio@2.0.26
- com.unity.ide.vscode@1.2.5
- com.unity.modules.accessibility@1.0.0
- com.unity.modules.adaptiveperformance@1.0.0
- com.unity.modules.ai@1.0.0
- com.unity.modules.androidjni@1.0.0
- com.unity.modules.animation@1.0.0
- com.unity.modules.assetbundle@1.0.0
- com.unity.modules.cloth@1.0.0
- com.unity.modules.director@1.0.0
- com.unity.modules.imageconversion@1.0.0
- com.unity.modules.imgui@1.0.0
- com.unity.modules.jsonserialize@1.0.0
- com.unity.modules.physics@1.0.0
- com.unity.modules.physicscore2d@1.0.0
- com.unity.modules.screencapture@1.0.0
- com.unity.modules.terrain@1.0.0
- com.unity.modules.tilemap@1.0.0
- com.unity.modules.ui@1.0.0
- com.unity.modules.uielements@1.0.0
- com.unity.modules.umbra@1.0.0
- com.unity.modules.unitywebrequestaudio@1.0.0
- com.unity.modules.unitywebrequestwww@1.0.0
- com.unity.modules.vehicles@1.0.0
- com.unity.modules.video@1.0.0
- com.unity.modules.xr@1.0.0
- com.unity.multiplayer.center@1.0.1
- com.unity.render-pipelines.core@17.5.0
- com.unity.render-pipelines.universal@17.5.0
- com.unity.render-pipelines.universal-config@17.5.0
- com.unity.timeline@1.8.12
- com.unity.ugui@2.5.0
- com.unity.visualscripting@1.9.12
- VisualTunerTab

## God Nodes (most connected - your core abstractions)
1. `Match3BoardController` - 256 edges
2. `HeroController` - 223 edges
3. `BagGridController` - 114 edges
4. `ItemUpgradePopupController` - 65 edges
5. `NormalAttackSlashEffect` - 62 edges
6. `HeroCostumeController` - 60 edges
7. `RPGWaifuPluzze.Unity` - 49 edges
8. `TrongKichSkillEffect` - 36 edges
9. `HoTheSkillEffect` - 35 edges
10. `BattleController` - 34 edges

## Surprising Connections (you probably didn't know these)
- `Match3SkillController` --references--> `Match3BoardController`  [EXTRACTED]
  Assets/_Game/Scripts/Unity/Features/Battle/Match3SkillController.cs → Assets/_Game/Scripts/Unity/Features/Battle/Match3BoardController.cs
- `Match3SupportHeroController` --references--> `CostumeConfig`  [EXTRACTED]
  Assets/_Game/Scripts/Unity/Features/Battle/Match3SupportHeroController.cs → Assets/_Game/Scripts/Unity/Common/CostumeConfig.cs
- `ItemUpgradePopupController` --references--> `ItemUpgradePreview`  [EXTRACTED]
  Assets/_Game/Scripts/Unity/Features/Bag/ItemUpgradePopupController.cs → Assets/_Game/Scripts/Core/Systems/ItemUpgradeCalculator.cs
- `ItemUpgradePopupPlayModeTests` --references--> `ItemUpgradePopupController`  [EXTRACTED]
  Assets/_Game/Tests/PlayMode/ItemUpgradePopupPlayModeTests.cs → Assets/_Game/Scripts/Unity/Features/Bag/ItemUpgradePopupController.cs
- `ItemUpgradePopupPlayModeTests` --references--> `BagGridController`  [EXTRACTED]
  Assets/_Game/Tests/PlayMode/ItemUpgradePopupPlayModeTests.cs → Assets/_Game/Scripts/Unity/Features/Bag/BagGridController.cs

## Import Cycles
- None detected.

## Communities (105 total, 56 thin omitted)

### Community 1 - "HeroCostumeController"
Cohesion: 0.08
Nodes (15): HeroCostumeController, ActionButton, ActionButtonLabel, ActiveCostumeCount, ActiveHeroId, BackButton, CostumeCardButtons, CostumeDescText (+7 more)

### Community 2 - "com.unity.render-pipelines.core"
Cohesion: 0.06
Nodes (34): depth, source, version, dependencies, depth, source, version, dependencies (+26 more)

### Community 4 - "KiemVuSkillEffect"
Cohesion: 0.13
Nodes (10): KiemVuSkillEffect, ActiveEffectCount, Duration, Elapsed, IsFinished, LayerCount, ParticleSystemCount, ResolvedPillarColor (+2 more)

### Community 5 - "com.unity.modules.physics@1.0.0"
Cohesion: 0.12
Nodes (16): dependencies, depth, source, version, dependencies, depth, source, version (+8 more)

### Community 6 - "GameObject"
Cohesion: 0.23
Nodes (6): IHeroAssembler, CostumeCount, RebelClauseCostumeAssembler, CostumeCount, CostumeConfig, HeroPresentationEntry

### Community 8 - "Vector2Int"
Cohesion: 0.13
Nodes (7): GemType, Attack, Defense, Heal, Mana, Rage, BossMoveCandidate

### Community 9 - "GameRoot"
Cohesion: 0.15
Nodes (8): GameRoot, AutoSaveRunner, BossFactory, HeroFactory, Instance, SaveData, SaveService, SelectedHeroId

### Community 10 - "Match3SupportHeroController"
Cohesion: 0.16
Nodes (4): Match3SupportHeroController, BodyAnimator, IsSpawned, WeaponAInstance

### Community 11 - "manifest.json"
Cohesion: 0.14
Nodes (13): com.unity.modules.audio@1.0.0, com.unity.modules.physics2d@1.0.0, com.unity.modules.unityanalytics@1.0.0, com.unity.modules.unitywebrequesttexture@1.0.0, com.unity.modules.vectorgraphics@1.0.0, com.unity.modules.wind@1.0.0, com.unity.modules.audio, com.unity.modules.physics2d (+5 more)

### Community 12 - "ItemUpgradePopupController"
Cohesion: 0.08
Nodes (21): ItemUpgradePopupController, CloseButton, ConfirmButton, ConfirmButtonLabel, CurrentItemId, GoldCostText, IsOpen, IsStarUpTab (+13 more)

### Community 14 - "com.unity.ext.nunit"
Cohesion: 0.15
Nodes (13): dependencies, depth, source, version, dependencies, depth, source, url (+5 more)

### Community 15 - "BagGridController"
Cohesion: 0.07
Nodes (24): BagGridController, CurrentCategory, CurrentHeroModel, CurrentHeroStats, CurrentVisibleCount, FooterCountText, GridContent, IsHeroZoomed (+16 more)

### Community 16 - "dependencies"
Cohesion: 0.08
Nodes (25): dependencies, depth, source, version, dependencies, depth, source, version (+17 more)

### Community 17 - "HoTheSkillEffect"
Cohesion: 0.13
Nodes (12): HoTheSkillEffect, ActiveEffectCount, Duration, Elapsed, IsFinished, LayerCount, ParticleSystemCount, RainSeconds (+4 more)

### Community 18 - "NormalAttackSlashEffect"
Cohesion: 0.08
Nodes (20): NormalAttackSlashEffect, ActiveEffectCount, ActiveHitConfig, ActiveVisualEffect, Duration, EffectTag, Elapsed, FacingSign (+12 more)

### Community 19 - "TrongKichSkillEffect"
Cohesion: 0.12
Nodes (13): TrongKichSkillEffect, ActiveEffectCount, ChargeSeconds, Duration, Elapsed, IsFinished, LayerCount, ParticleSystemCount (+5 more)

### Community 20 - "TransformTunerTab"
Cohesion: 0.16
Nodes (6): TransformTunerTab, LastStatusMessage, SelectedIndex, SelectedLabel, SelectedTarget, TargetName

### Community 21 - "PlayerSaveData"
Cohesion: 0.05
Nodes (22): DefaultPlayerData, ISaveService, CostumesData, HeroCostumeSaveData, HeroesData, HeroSaveData, InventoryData, PlayerData (+14 more)

### Community 22 - "Match3SkillController"
Cohesion: 0.05
Nodes (21): SkillConfig, IsaiahAttackProjectile, ActiveProjectileCount, Elapsed, FlightDuration, HasImpacted, IsFinished, LayerCount (+13 more)

### Community 23 - "com.unity.burst"
Cohesion: 0.15
Nodes (13): dependencies, depth, source, url, version, dependencies, depth, source (+5 more)

### Community 24 - "HeroController"
Cohesion: 0.02
Nodes (78): HeroController, ActiveHeroCardIds, ActiveTabIndex, BackButton, BreakthroughActionButton, BreakthroughGoldCostText, BreakthroughGoToStarTabButton, BreakthroughMaterialQtyTexts (+70 more)

### Community 25 - "Color32"
Cohesion: 0.33
Nodes (5): GameConstants, Colors, PlayerPrefsKeys, ResourcePaths, Scenes

### Community 26 - "com.unity.modules.imageconversion"
Cohesion: 0.12
Nodes (16): dependencies, depth, source, version, dependencies, depth, source, version (+8 more)

### Community 28 - "ReadmeEditor"
Cohesion: 0.12
Nodes (8): ReadmeEditor, BodyStyle, ButtonStyle, HeadingStyle, LinkStyle, TitleStyle, Readme, Section

### Community 29 - "Image"
Cohesion: 0.08
Nodes (17): BagProceduralGraphic, GraphicKind, ChevronDown, NoticeBag, RotateArc360, RoundedPanel, StageEdgeFade, StatAccuracy (+9 more)

### Community 30 - "Vector2Int"
Cohesion: 0.13
Nodes (8): GemFallMove, DropCells, NormalGroupClear, StepResolutionResult, SpecialKind, A, B, None

### Community 32 - "HeroRuntimeStatsUtility.CalculateHeroStats"
Cohesion: 0.15
Nodes (6): ComputedHeroStats, GearStatBonus, HeroBaseStats, HeroStatCalculator, ItemConfig, ItemDatabase

### Community 35 - "com.unity.modules.terrain@1.0.0"
Cohesion: 0.12
Nodes (17): depth, source, version, dependencies, depth, source, version, dependencies (+9 more)

### Community 36 - "IsaiahCostumeAssembler.SwapCostume"
Cohesion: 0.20
Nodes (3): HeroFactory, IsaiahCostumeAssembler, CostumeCount

### Community 37 - "com.unity.modules.ui@1.0.0"
Cohesion: 0.09
Nodes (23): dependencies, depth, source, version, dependencies, depth, source, version (+15 more)

### Community 38 - "com.unity.test-framework@1.4.6"
Cohesion: 0.08
Nodes (26): dependencies, dependencies, depth, source, url, version, dependencies, depth (+18 more)

### Community 41 - "ItemUpgradeCalculator"
Cohesion: 0.26
Nodes (3): ItemStatPreviewLine, ItemUpgradeCalculator, ItemUpgradePreview

### Community 42 - "ItemUpgradePopupController.OnConfirmClicked"
Cohesion: 0.20
Nodes (3): InventoryItemData, ItemUpgradeCost, ItemUpgradeMaterialRequirement

### Community 43 - "com.unity.modules.assetbundle"
Cohesion: 0.07
Nodes (30): dependencies, depth, source, version, dependencies, dependencies, depth, source (+22 more)

### Community 47 - "com.unity.modules.audio@1.0.0"
Cohesion: 0.08
Nodes (30): dependencies, depth, source, version, dependencies, depth, source, version (+22 more)

### Community 48 - "com.unity.modules.subsystems@1.0.0"
Cohesion: 0.08
Nodes (27): dependencies, depth, source, version, dependencies, depth, source, version (+19 more)

### Community 49 - "Match3BoardController"
Cohesion: 0.04
Nodes (45): Match3BoardController, ActiveFocusArrowCount, AtkBuffBadgeText, BonusTurns, BossCurrentHp, BossMana, BossRage, BossStunRemainingTurns (+37 more)

### Community 50 - "dependencies"
Cohesion: 0.12
Nodes (17): dependencies, depth, source, version, dependencies, depth, source, version (+9 more)

### Community 51 - "com.unity.modules.imageconversion"
Cohesion: 0.07
Nodes (28): dependencies, depth, source, version, dependencies, depth, source, version (+20 more)

### Community 52 - "RPGWaifuPluzze.Unity"
Cohesion: 0.06
Nodes (10): HeroIds, HeroUpgradeMode, MaxLevelReached, NeedStarForBreakthrough, NormalUpgrade, ReadyForBreakthrough, ItemUpgradeCalculatorTests, RPGWaifuPluzze.Unity (+2 more)

### Community 54 - "HeroController.RefreshHeroFromConfig"
Cohesion: 0.14
Nodes (3): BreakthroughCost, HeroStarProgression, StarUpgradeCost

### Community 57 - "com.unity.collab-proxy"
Cohesion: 0.33
Nodes (6): dependencies, depth, source, url, version, com.unity.collab-proxy

### Community 59 - "ScriptableObject"
Cohesion: 0.40
Nodes (4): BossFactory, BossConfig, HeroConfig, StageConfig

### Community 64 - "BagEquipSlot"
Cohesion: 0.09
Nodes (21): BagEquipSlot, Amulet, Belt, Boots, Chest, Gloves, Helm, None (+13 more)

### Community 65 - "dependencies"
Cohesion: 0.14
Nodes (14): dependencies, com.unity.collab-proxy@2.13.6, com.unity.modules.particlesystem@1.0.0, com.unity.modules.terrainphysics@1.0.0, com.unity.modules.unitywebrequest@1.0.0, com.unity.modules.unitywebrequestassetbundle@1.0.0, com.unity.test-framework@1.7.0, com.unity.visualeffectgraph@17.5.0 (+6 more)

### Community 67 - "CharacterPositionConfigStore"
Cohesion: 0.19
Nodes (6): CharacterPositionConfigStore, CachedTransformDefault, PersistentFilePath, ProjectFilePath, CharacterPositionEntry, CharacterPositionsFile

### Community 70 - "DevOverlayController"
Cohesion: 0.21
Nodes (5): DevOverlayController, IsOpen, TransformTab, WindowRect, ZoomScale

### Community 76 - "MonoBehaviour"
Cohesion: 0.07
Nodes (9): Bootstrap, RebelClauseTestUI, MainHallHeaderController, MainHallHeroRotate, DegreesPerPixel, HeroRoot, MainHallNavLabelOutline, MainHallRoundedPanel (+1 more)

### Community 77 - "com.unity.ide.vscode"
Cohesion: 0.33
Nodes (6): dependencies, depth, source, url, version, com.unity.ide.vscode

## Knowledge Gaps
- **325 isolated node(s):** `Attack`, `Defense`, `Rage`, `Mana`, `Heal` (+320 more)
  These have ≤1 connection - possible missing edges. (Counts symbols only; 605 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **56 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `Match3BoardController` connect `Match3BoardController` to `Match3BoardController.ExecuteActiveHeroSkill`, `GameObject`, `Transform`, `Vector2Int`, `Match3SupportHeroController`, `BattleController`, `Match3SkillController`, `Color32`, `Image`, `Vector2Int`, `HeroRuntimeStatsUtility.CalculateHeroStats`, `Match3BoardController.RefreshHud`, `Color`, `Sprite`, `IEnumerator`, `RPGWaifuPluzze.Unity`, `Vector3`, `RectTransform`, `HeroController.Start`, `TransformTunerTab.Refresh`, `Match3BoardController.RefreshAllGemViews`, `MonoBehaviour`?**
  _High betweenness centrality (0.201) - this node is a cross-community bridge._
- **What connects `Attack`, `Defense`, `Rage` to the rest of the system?**
  _325 weakly-connected nodes found - possible missing edges._
- **Should `HeroCostumeController` be split into smaller, more focused modules?**
  _Cohesion score 0.07777777777777778 - nodes in this community are weakly interconnected._
- **Why does `HeroController` connect `HeroController` to `GameObject`, `Transform`, `BattleController`, `BagGridController`, `PlayerSaveData`, `Match3SkillController`, `HeroController.RefreshFormationUI`, `Image`, `Vector2Int`, `HeroRuntimeStatsUtility.CalculateHeroStats`, `ItemUpgradePopupController.Refresh`, `Color`, `ItemUpgradePopupController.OnConfirmClicked`, `Sprite`, `RPGWaifuPluzze.Unity`, `HeroController.RefreshHeroFromConfig`, `Vector3`, `RectTransform`, `HeroController.Start`, `CharacterPositionConfigStore`, `DevOverlayController`, `TransformTunerTab.Refresh`, `HeroController.ConfigureHeroCardVisuals`, `MonoBehaviour`?**
  _High betweenness centrality (0.153) - this node is a cross-community bridge._
- **Should `com.unity.render-pipelines.core` be split into smaller, more focused modules?**
  _Cohesion score 0.06417112299465241 - nodes in this community are weakly interconnected._
- **Why does `BagGridController` connect `BagGridController` to `BagGridController.RefreshHeroStatsUI`, `GameObject`, `Transform`, `ItemUpgradePopupController`, `PlayerSaveData`, `Match3SkillController`, `Color32`, `Image`, `Vector2Int`, `BagItemPlaceholderData`, `HeroRuntimeStatsUtility.CalculateHeroStats`, `Match3BoardController.RefreshHud`, `Color`, `ItemUpgradePopupController.OnConfirmClicked`, `Sprite`, `RPGWaifuPluzze.Unity`, `ItemUpgradePopupPlayModeTests`, `BagGridController.Awake`, `Vector3`, `RectTransform`, `MonoBehaviour`, `BagGridController.RebuildGrid`?**
  _High betweenness centrality (0.071) - this node is a cross-community bridge._
- **Should `KiemVuSkillEffect` be split into smaller, more focused modules?**
  _Cohesion score 0.1349206349206349 - nodes in this community are weakly interconnected._