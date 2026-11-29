# KẾ HOẠCH GAME MỚI — Match-3 Tu Tiên (làm lại khoa học hơn)

Ngày lập: 2026-11-29. Người quyết: Thao (Sư Huynh). Người viết: Tử Linh.

## 1. Quyết định đã CHỐT (2026-11-29)

| # | Quyết định | Ghi chú |
|---|-----------|---------|
| 1 | **Game cũ TẠM PENDING** | Prompt 186, 187, 188 chưa chạy, KHÔNG hủy, để sau. Game cũ giữ nguyên làm bản tham chiếu (art + spec tái dùng được). Khi nào muốn quay lại thì chạy tiếp 186 → 187 → 188 theo đúng thứ tự cũ. |
| 2 | **Rebel Clause = hero chơi được của game mới** | Không phải boss, không phải chỉ trưng. Là nhân vật chính người chơi điều khiển trong trận. |
| 3 | **Rebel Clause đứng ở sảnh chính** | Vị trí đài giữa theo sảnh chính v11 đã chốt (`sanh_chinh_mockup_v11.png`). Dạng 3D. |
| 4 | **Repo mới hoàn toàn** | Repo GitHub: **thaophamhetxat/RPGWaifuPluzze** (`https://github.com/thaophamhetxat/RPGWaifuPluzze`, public, tạo 2026-11-29 19:47). Không dùng branch của repo game cũ. Repo cũ giữ nguyên. |

## 2. Hero: Rebel Clause

- Nguồn: `kingsraid-models`, thư mục `models/heroes/Rebel Clause/`, tên nội bộ `Hero_Clause_Traitor`. File đã tải: `workspace/kingsraid_rebel_clause/Rebel_Clause/` (47 file, ~135MB) + `Rebel_Clause.zip` (27MB).
- Tạo hình: giáp đen-xanh, tinh thể tím, tóc đen, mắt xanh, **đại kiếm 2 tay, KHÔNG khiên**, áo choàng đen. Xem trước: `2D_ref/sa.png`.
- Model gốc Vari05 Body FBX 38,5MB — takes đã kiểm chứng: Idle, Attack1, Skill1, Skill2, Dead, Damage, Victory, Stun, Getup, Run, SoulWeaponSkill1.
- Kèm: tóc 01/02/03, Facial_Mesh 7,1MB, Unique01 Weapon, 2 trang phục **Cos20Advance** và **Cos21Ash** (mỗi bộ đủ Body + Weapon + Cape).
- Đổi trang phục = thay cặp Body FBX + Weapon FBX. Đổi tóc = thay Hair FBX.
- Avatar sảnh chính: khung vuông đã chốt, ảnh portrait lấy từ `2D_ref/ico.png` (hoặc crop từ `sa.png`) làm tham khảo — chưa có portrait thật thì dùng tạm.
- **Lưu ý:** hero game mới KHÁC hero game cũ (game cũ: chibi hanfu trắng-xanh). Đây là game mới, hero mới, không xung đột.
- **Còn mở:** tên hero trong game mới — giữ nguyên "Rebel Clause" hay đặt tên tu tiên mới (ví dụ tên Hán-Việt)? Chưa chốt, chưa đặt tên vội.

## 3. Phase 0 — Nền móng (làm trước, xong mới tính tiếp)

**Mục tiêu:** mở được project, thấy Rebel Clause đứng trong 1 scene test, bấm nút đổi được animation, Build And Run lên điện thoại chạy được, đo được FPS.

**Tiêu chí xong Phase 0:** scene test chạy trên Xiaomi 13 Pro, Idle chạy mượt, 4 nút Idle / Attack1 / Skill1 / Dead đều đổi được anim, không lỗi import, repo đã push lên GitHub.

### B0.1 — Tạo repo GitHub mới
- Repo đã tạo: **thaophamhetxat/RPGWaifuPluzze** — `https://github.com/thaophamhetxat/RPGWaifuPluzze` (public, branch `main`, tạo 2026-11-29 19:47, hiện chỉ có README mặc định của GitHub).
- Đưa khung repo trong thư mục này lên: clone repo về máy, chép đè file khung vào, commit + push (lệnh ở `README.md`).
- Quy tắc commit giữ như game cũ: build exit 0 mới commit, `git add` CHỈ file đổi (không `git add .` bừa, không Library/Temp/Logs), message `Phase 0: <việc làm>`, báo hash.

### B0.2 — Tạo Unity project
- Unity **6 (6000.x, cùng bản với game cũ — 6000.5)** để khỏi học lại import/pipeline.
- Template **URP** (Universal Render Pipeline, Forward Renderer): vẽ được cả sprite 2D lẫn nhân vật 3D trong cùng 1 camera — game này board 2D + nhân vật 3D, URP là lựa chọn đúng.
- Orientation **Portrait 1080×1920** (game mobile dọc, giống game cũ).
- Đặt project vào đúng thư mục repo đã clone.

### B0.3 — Git LFS (làm NGAY, trước khi add file lớn)
- `git lfs install`, rồi track: `*.fbx *.png *.jpg *.psd *.wav *.mp3 *.ttf *.otf *.mp4` (đã có sẵn trong `.gitattributes`).
- Kiểm tra: `git lfs ls-files` phải liệt kê được file lớn sau khi add. Không có LFS là repo phình ngay (bài học Prompt 56).

### B0.4 — Cấu trúc thư mục (đã tạo sẵn khung)
```
Assets/_Game/
  Scripts/Core/      logic thuần C#, KHÔNG dùng UnityEngine (Board, Damage, Turn engine)
  Scripts/Unity/     phần hiển thị: BoardView, HeroView, HUD, ...
  Data/              ScriptableObject: HeroData, BossData, SkillData, GemData, StageData
  Art/Characters3D/RebelClause/   FBX + texture Rebel Clause (đưa file đã tải vào đây)
  Art/UI/            UI kit + icon coin/gem/bolt/mail đã vẽ
  Scenes/            MainHall, Battle, RebelClauseTest
  Tests/             EditMode tests (Unity Test Framework)
```

### B0.5 — Import tài sản có sẵn
- Rebel Clause: copy toàn bộ `Rebel_Clause/` vào `Art/Characters3D/RebelClause/`, giữ nguyên tên file (đổi tên = mất reference sau này).
- Import FBX: Rig = **Generic** (giữ nguyên takes gốc, không Humanoid).
- UI kit + icon + nav bar + background: **ĐÃ CÓ SẴN trong repo** (`Art/UI/`, đưa vào 2026-11-29 19:51) — chỉ việc import vào Unity, không cần tải lại. Gồm: kit Classic Dark Fantasy (114 PNG + 98 SVG + font), 4 icon tự vẽ (coin/gem/bolt/mail), 2 border sprite, `nav_bar_cut.png`, `avatar_frame_square.png`, `bg_sanh_chinh.jpg` (bản demo đã crop watermark; bản ship cần ảnh sạch). Xem chi tiết trong `Art/UI/README.md`.

### B0.6 — Scene test `RebelClauseTest` (kiểu Kasel3DTest của game cũ)
- Dựng 1 scene riêng: Rebel Clause đứng giữa, 1 camera cố định, 1 đèn Directional + Ambient.
- Lắp nhân vật: Body làm gốc, Hair + Facial remap xương về xương Body cùng tên (Bip001), Weapon parent vào `Bip001 R Hand`.
- Animator Controller với các state: Idle, Attack1, Skill1, Dead (mở rộng sau).
- UI 4 nút: Idle / Attack1 / Skill1 / Dead — bấm là đổi anim, để kiểm tra takes chạy đúng.
- Chưa đụng trận thật, chưa đụng sảnh chính — scene test riêng.

### B0.7 — Build lên điện thoại + đo
- Build And Run lên Xiaomi 13 Pro, chạy scene test.
- Đo: FPS lúc Idle, dung lượng build, thời gian load. FBX 38MB + texture — nếu nặng thì giảm texture xuống 2K, tính sau.
- Ghi kết quả vào checklist báo cáo Phase 0.

### Checklist báo cáo Phase 0
- [ ] Repo GitHub mới đã tạo + push khung
- [ ] Unity 6 + URP, portrait 1080×1920
- [ ] Git LFS bật, file lớn đã vào LFS
- [ ] Rebel Clause import xong, Rig Generic, takes đủ
- [ ] Scene `RebelClauseTest` chạy, 4 nút đổi được anim
- [ ] Build And Run lên điện thoại chạy được, FPS ghi lại
- [ ] Hash commit Phase 0: ___________

## 4. Các phase sau (tóm tắt — chi tiết viết khi tới)

**Phase 1 — Vòng lặp cốt lõi (quan trọng nhất).** Engine Match-3 viết bằng C# thuần trong `Scripts/Core/` (lưới, tìm match, rơi, cascade) + test EditMode. Board UI 2D, gem tái dùng từ game cũ (đã chuẩn hóa 256×256). Đánh được 1 trận đơn giản: match → Rebel Clause đánh (Attack1) → boss phản đòn. Chưa cần sảnh, chưa cần hệ thống — chỉ cần vòng lặp đã vui.

**Phase 2 — Sảnh chính.** Dựng theo v11 đã chốt: header trong suốt, 3 pill tối (Vàng / Linh thạch / Thể lực), nút Cài đặt + Thư nền tối, thanh nav dưới. Rebel Clause 3D đứng đài giữa (thay chữ "Tạ" placeholder). Avatar khung vuông + tên/Lv/Lực chiến.

**Phase 3 — Hệ thống chơi.** Skill (tái dùng thiết kế Kiếm Bay Quanh đã chốt, chỉnh cost/damage theo hero mới), thang grade Pháp khí → Đế binh, phẩm Hạ → Cực, tu luyện / tinh đồ — chỉ làm sau khi vòng lặp cốt lõi đã vui. Mọi số liệu là data, không hardcode.

**Phase 4 — Nội dung + polish.** Vùng/stage bằng data, boss theo vùng (Rebel Clause là hero nên boss vùng sẽ là nhân vật khác, chọn sau), cân bằng số, build điện thoại, Play-test.

## 5. Tài sản + spec tái dùng từ game cũ (đừng làm lại)

- Art: gem đã chuẩn hóa, UI kit Classic Dark Fantasy, icon coin/gem/bolt/mail tự vẽ, sảnh chính v11, background đảo bay.
- Spec đã chốt: thang grade (Pháp khí, Bảo khí, Linh khí, Đạo khí, Tiên khí, Thần khí, Thánh khí, Đế binh), phẩm Hạ/Trung/Thượng/Cực, thiết kế skill Kiếm Bay Quanh, luật board 2/11, luật Tinh đồ.
- Kỷ luật làm việc: 1 tính năng 1 lần, Play-test giữa các bước, không hardcode số mẫu, không đoán số anchor — đo trong game rồi mới chốt, commit sạch (chỉ add file đổi).

## 6. Bẫy cần tránh (rút từ game cũ)

- **3D nặng máy:** test trên điện thoại ngay từ Phase 0, đừng đợi cuối mới phát hiện.
- **Đừng để 3D lấn 2D:** board Match-3 mới là lõi, nhân vật là trình diễn. Nếu 3D làm chậm vòng lặp thì giữ nhân vật ở sảnh + intro trận, trận đánh vẫn 2D.
- **Đừng gán vùng/stage cho boss vội.** Boss vùng chọn sau, khi đã có danh sách vùng.
- **Không commit Library/Temp/Logs/build rác** (bài học Prompt 56).
- **Không đổi tên file FBX/texture sau khi import** (mất reference).

## 7. Câu hỏi còn mở

1. Tên repo GitHub mới là gì? — **ĐÃ CHỐT: RPGWaifuPluzze** (`thaophamhetxat/RPGWaifuPluzze`, 2026-11-29).
2. Tên hero trong game mới: giữ "Rebel Clause" hay đặt tên tu tiên mới?
3. Trang phục mặc định của hero: Vari05 (gốc) hay Cos20Advance / Cos21Ash?
4. Boss vùng đầu tiên là ai? (chọn sau Phase 1)
5. Khi nào quay lại game cũ chạy 186-188? (đang pending, không có deadline)
