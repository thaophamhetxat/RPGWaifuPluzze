# RPGWaifuPluzze — Match-3 Tu Tiên (game mới)

Repo: https://github.com/thaophamhetxat/RPGWaifuPluzze

Game Match-3 + tu tiên làm lại từ đầu, học từ game cũ, xây khoa học hơn:
logic thuần test được, số liệu nằm trong data, 1 tính năng 1 lần, Play-test
giữa các bước. Hero chơi được: **Rebel Clause** (3D, đại kiếm 2 tay),
đứng ở sảnh chính.

Kế hoạch chi tiết: xem `KE_HOACH.md` (quyết định đã chốt + Phase 0 chi tiết).

## Game cũ đâu?

Game cũ **tạm pending** (Prompt 186-188 chưa chạy, không hủy). Repo cũ giữ
nguyên làm bản tham chiếu — art + spec tái dùng được. Khi nào muốn quay lại
thì chạy tiếp 186 → 187 → 188.

## Yêu cầu

- Unity **6 (6000.x, cùng bản với game cũ — 6000.5)**, template **URP**,
  orientation **Portrait 1080×1920**.
- Git + **Git LFS** (`git lfs install` 1 lần trên máy trước khi add file lớn).

## Đưa khung này lên GitHub (chạy trên máy anh)

Repo đã tạo sẵn, hiện chỉ có README mặc định của GitHub. Cách đưa khung lên:

```bash
git clone https://github.com/thaophamhetxat/RPGWaifuPluzze.git
# giải nén file khung (game-moi-skeleton.zip) đè vào thư mục RPGWaifuPluzze vừa clone
cd RPGWaifuPluzze
git add .
git commit -m "Phase 0: khung repo game moi"
git push
```

(Lưu ý: repo đã có sẵn 1 README của GitHub nên đừng `git init` repo mới rồi
push đè — clone về rồi chép file vào như trên là sạch nhất.)

## Tạo Unity project

1. Unity Hub → New project → Universal 3D (URP) → đặt vào đúng thư mục repo này.
2. Chuyển orientation sang Portrait, 1080×1920.
3. Theo `KE_HOACH.md` Phase 0: bật LFS, import Rebel Clause + UI kit,
   dựng scene test `RebelClauseTest`, Build And Run lên điện thoại.

## Cấu trúc

```
Assets/_Game/
  Scripts/Core/      logic thuần C#, KHÔNG dùng UnityEngine (Board, Damage, Turn)
  Scripts/Unity/     hiển thị: BoardView, HeroView, HUD, ...
  Data/              ScriptableObject: HeroData, BossData, SkillData, GemData, StageData
  Art/Characters3D/RebelClause/   FBX + texture Rebel Clause
  Art/UI/            UI kit + icon đã vẽ
  Scenes/            MainHall, Battle, RebelClauseTest
  Tests/             EditMode tests (Unity Test Framework)
```

## Quy tắc làm việc (giữ từ game cũ)

- 1 tính năng 1 lần, Play-test giữa các bước.
- Build exit 0 mới commit; `git add` CHỈ file đổi (không `git add .` bừa,
  không Library/Temp/Logs); message `Phase N: <việc làm>`, báo hash.
- Mọi số liệu nằm trong data, không hardcode số mẫu trong code.
- Không đoán số anchor/cân bằng — đo trong game rồi mới chốt.
- Không đổi tên file FBX/texture sau khi import.
