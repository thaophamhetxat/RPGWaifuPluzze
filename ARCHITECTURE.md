# Kiến Trúc & Quy Ước Dự Án

> **Dành cho Developer & AI Agent:** Đọc kỹ file này trước khi tạo mới, sửa đổi hoặc di chuyển bất kỳ file nào trong dự án.

## 1. Bối cảnh & Định hướng
* **Mô hình:** Game Offline-first, thiết kế kiến trúc mở để sẵn sàng chuyển lên Online sau này.
* **Lưu dữ liệu:** Có cơ chế **Auto-save** tự động khi trạng thái người chơi thay đổi.
* **Gameplay:** Chưa chốt cuối cùng — mọi logic gameplay sau này sẽ đặt độc lập trong `Core/Systems/Gameplay/` và `Unity/Features/Gameplay/`.

---

## 2. Cấu trúc thư mục chuẩn

```text
<RepoRoot>/
├── README.md                           # Trỏ link sang ARCHITECTURE.md
├── ARCHITECTURE.md                     # File quy ước này (AI Agent đọc đầu tiên)
└── Assets/
    ├── ThirdParty/                     # (Tùy chọn) Pack bên thứ ba chưa chỉnh sửa — hiện chưa có gì, chỉ tạo khi cần
    └── _Game/
        ├── Scripts/
        │   ├── Core/                   # Game.Core.asmdef — 100% thuần C#
        │   │   ├── Models/             # PlayerSaveData, HeroSaveData, InventoryData...
        │   │   ├── Defaults/           # DefaultPlayerData.cs (số liệu New Game / placeholder)
        │   │   ├── Interfaces/         # ISaveService, ITimeService...
        │   │   └── Systems/            # Logic nghiệp vụ (thêm Gameplay/ sau)
        │   │
        │   └── Unity/                  # Game.Unity.asmdef — reference Game.Core
        │       ├── Bootstrap/          # GameRoot.cs (DontDestroyOnLoad + Auto-init)
        │       ├── Common/             # GameConstants.cs, Extensions...
        │       ├── Services/           # LocalSaveService, AutoSaveRunner, SceneNavigator
        │       ├── Characters/         # HeroFactory, IHeroAssembler, RebelClauseAssembler, BossFactory
        │       ├── Features/           # Gom Controller + View theo từng tính năng
        │       │   ├── MainHall/
        │       │   ├── Bag/
        │       │   ├── Hero/
        │       │   └── Gameplay/       # Điền sau khi chốt gameplay
        │       └── DevTools/           # Bọc #if UNITY_EDITOR || DEVELOPMENT_BUILD
        │           ├── DevOverlayController.cs
        │           ├── TransformTunerTab.cs
        │           └── VisualTunerTab.cs
        │
        ├── Data/
        │   └── Config/                 # ScriptableObject (.asset)
        │       ├── Heroes/             # HeroConfig
        │       ├── Costumes/           # CostumeConfig
        │       ├── Bosses/             # BossConfig
        │       └── Items/              # ItemConfig, SkillConfig
        │
        ├── Prefabs/
        │   ├── Bootstrap/              # GameRoot.prefab
        │   ├── Characters/             # Base hero prefabs
        │   ├── Bosses/                 # Boss prefabs nguyên khối
        │   └── UI/                     # Popups, Panels, Widgets
        │
        ├── Art/
        │   ├── Characters3D/
        │   │   └── RebelClause/        # Giữ nguyên; hero mới thêm folder song song
        │   ├── Bosses3D/
        │   ├── Images/                 # Icons / Items / Skills / Backgrounds / UI
        │   └── UI/
        │       ├── ClassicDarkFantasyKit/  # Giữ nguyên, KHÔNG gộp, KHÔNG dời
        │       └── Fonts/
        │
        ├── Scenes/                     # Bootstrap, MainHall, Test...
        └── Tests/
            ├── EditMode/               # Unit test cho Core/
            └── PlayMode/               # Test tích hợp Factory, Scene, Save
```

---

## 3. Các quy tắc bắt buộc (Hard Rules)

### 3.1. Tách biệt tuyệt đối `Core/` và `Unity/`
* **CẤM** `using UnityEngine;` hoặc `using UnityEditor;` bên trong `Assets/_Game/Scripts/Core/`.
* Ép luật bằng Assembly Definition: `Game.Core.asmdef` không reference bất kỳ assembly nào của Unity (đặt `noEngineReferences: true`). `Game.Unity.asmdef` reference `Game.Core`.

### 3.2. `GameRoot` sống xuyên Scene & Auto-init
* Toàn bộ state sống suốt phiên chơi (Save, Inventory, Costume, Services...) nằm trong `GameRoot` (`DontDestroyOnLoad`), **KHÔNG** lưu state trong Controller của từng Scene.
* `GameRoot` phải hỗ trợ tự khởi tạo qua `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]` từ `GameRoot.prefab` để có thể bấm **Play trực tiếp ở bất kỳ Scene nào** mà không lỗi thiếu service.
* **Guard singleton:** nếu đã có `GameRoot` thì không tạo thêm (tránh trùng khi vừa có Bootstrap scene vừa auto-init).
* **Cách load prefab (chốt ở prompt C02):** `GameRoot.prefab` đang ở `Prefabs/Bootstrap/` — `Resources.Load` không tìm được prefab ngoài thư mục `Resources/`, nên chọn 1 trong 2: (a) dựng `GameRoot` hoàn toàn bằng code trong hàm auto-init (không cần prefab — đề xuất), hoặc (b) dời prefab vào `Assets/_Game/Resources/` để load được. Prefab chỉ giữ lại khi cần cấu hình service qua Inspector.

### 3.3. Một điểm tạo nhân vật duy nhất (`HeroFactory` & `BossFactory`)
* **Hero:** Mọi màn (MainHall, Hero, Costume, Scene Test) bắt buộc gọi `HeroFactory.Create(heroId, costumeId)`. Factory chịu trách nhiệm lắp đồ qua `IHeroAssembler` và reset Animator về trạng thái `Idle`. **CẤM** tự `Instantiate` hoặc tự lắp mesh/đụng Animator lẻ ở các màn.
* **Boss:** Gọi qua `BossFactory.Create(bossId)` dùng `BossConfig.asset` (Prefab nguyên khối + nạp chỉ số), không cần `Assembler`.

### 3.4. Dữ liệu Save, Auto-save & Placeholder
* **Hỗ trợ nhiều Hero từ đầu:** `PlayerSaveData` lưu dạng danh sách `List<HeroSaveData> ownedHeroes` + `string activeHeroId`, không lưu phẳng cho 1 hero.
* **Save qua Interface:** `Core/` và `Features/` chỉ làm việc qua `ISaveService`. Bản hiện tại cài đặt `LocalSaveService` (JSON local); sau này lên Online chỉ thay implementation.
* **Auto-save:** Lắng nghe sự kiện thay đổi state (dirty flag) từ `Core/` để lưu tập trung tại `AutoSaveRunner`, không gọi ghi file rải rác trong UI/Controller. Lưới an toàn: `OnApplicationPause`/`OnApplicationQuit` luôn ép lưu 1 lần (mobile hay bị kill bất ngờ).
* **Gom số placeholder:** Mọi chỉ số mặc định (HP, vàng, cấp độ, đồ ban đầu...) đặt tập trung tại `Core/Defaults/DefaultPlayerData.cs` và trả về đúng cấu trúc `PlayerSaveData`. **CẤM** hardcode số liệu mẫu trong Controller/View.

### 3.5. `DevTools` (Bảng tinh chỉnh Runtime — Phím F1)
* Toàn bộ code trong `Unity/DevTools/` **bắt buộc** bọc trong `#if UNITY_EDITOR || DEVELOPMENT_BUILD` để bị loại bỏ hoàn toàn khi build Release.
* Hỗ trợ mở bằng phím `F1` (PC/Editor) và cử chỉ dự phòng (chạm 3 ngón hoặc bấm 5 lần góc trên trái) trên Mobile.
* Các tab chỉnh sửa thông số (vị trí, scale, màu sắc...) phải có nút **Copy Config** (xuất JSON/giá trị vào clipboard) để cập nhật ngược vào Config/Code.
* `Core/` và `Features/` không được phụ thuộc vào `DevTools/`. Mọi chỗ tham chiếu tới `DevTools` (kể cả trong `GameRoot`) cũng phải bọc `#if` tương ứng, không là build Release lỗi thiếu type.

### 3.6. Tài nguyên bên thứ ba (Third-Party Assets)
* Giữ nguyên cấu trúc các pack ngoài (`ClassicDarkFantasyKit/`, `RebelClause/`). Không gộp file, không đổi tên file gốc bên trong để tránh vỡ reference.
* **Kit ở yên tại `Art/UI/ClassicDarkFantasyKit/` — KHÔNG dời sang `ThirdParty/`.** `ThirdParty/` ở gốc `Assets/` là tùy chọn, hiện chưa có gì; chỉ dùng khi có pack ngoài mới cần tách riêng.

---

## 4. Quy ước làm việc cho AI Agent
1. **Giữ toàn vẹn Unity Reference:** Khi di chuyển file/folder trong `Assets/`, phải di chuyển kèm file `.meta` tương ứng; thực hiện theo từng cụm nhỏ thay vì dời toàn bộ cùng lúc.
2. **Code theo Feature:** Tính năng mới đặt gọn trong `Unity/Features/<FeatureName>/` gồm cả Controller và View liên quan.
3. **Viết Test cho `Core/`:** Khi thêm logic tính toán hoặc xử lý dữ liệu vào `Core/`, bổ sung EditMode test tương ứng trong `Assets/_Game/Tests/EditMode/`.
4. **Kỷ luật commit (giữ nguyên từ đầu dự án):** 1 prompt 1 việc, Play-test giữa các bước; build exit 0 rồi mới commit + push `main`, message `Phase 2: <tên việc>`, `git add` chỉ file prompt đó đổi, báo hash thật, ntfy sau commit (`Prompt <tên> hoan thanh: build exit 0, commit <hash>` — tiếng Việt không dấu, 1 dòng, không `"` trong tin).
