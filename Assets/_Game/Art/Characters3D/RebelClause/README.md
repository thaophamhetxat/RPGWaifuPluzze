# Rebel Clause — King's Raid 3D model (Hero_Clause_Traitor)

Nguồn: repo Gitea `faberuser/kingsraid-models`
(`https://gitea.k-clowd.top/faberuser/kingsraid-models`,
thư mục `models/heroes/Rebel Clause/`), tải ngày 2026-11-29.
"Rebel Clause" là 1 hero RIÊNG trong game (không phải trang phục của
Clause thường) — tên nội bộ trong kho là `Hero_Clause_Traitor`.

## Giấy phép / lưu ý

- Data/asset trích từ game King's Raid, thuộc Vespa Inc., repo ghi rõ
  chỉ dùng cho educational / community, không affiliated với team chính thức.
- Dùng cho project học tập / vibe-code (không thương mại) như game của Thao
  là phù hợp trong bối cảnh này; KHÔNG dùng cho mục đích thương mại.

## Nội dung (46 file, ~135 MB)

### Body gốc — Vari05 (mặc định)
- `Hero_Clause_Traitor_Vari05_Body.fbx` (38,5 MB) — body + animation
  (takes đã kiểm chứng trong file: Idle, Attack1, Skill1, Skill2,
  Dead, Damage, Victory, Stun, Getup, Run, SoulWeaponSkill1, ...)
- `Hero_Clause_Traitor_Vari05_Body_D.png` / `_AS.png` — texture diffuse / alpha
- `Hero_Clause_Traitor_Vari05_Cape_D.png` / `_AS.png` — texture áo choàng
- `Hero_Clause_Traitor_Eye_01_D.png` / `_AS.png` — texture mắt
- `Hero_Clause_Traitor_Vari05_Weapon.fbx` + `_D.png` / `_AS.png` — kiếm

### Tóc (3 kiểu) + mặt
- `Hero_Clause_Traitor_Hair_01.fbx` (4,4 MB) + `_D.png` / `_AS.png`
- `Hero_Clause_Traitor_Hair_02.fbx` (2,9 MB) + `_D.png` / `_AS.png`
- `Hero_Clause_Traitor_Hair_03.fbx` (143 KB) + dùng chung texture Hair_01
- `Hero_Clause_Traitor_Facial_Mesh.fbx` (7,1 MB) — mặt

### Vũ khí Unique
- `Hero_Clause_Traitor_Unique01_Weapon.fbx` + `_D.png` / `_AS.png`

### Trang phục 1 — Cos20Advance
- `Hero_Clause_Traitor_Cos20Advance_Body.fbx` (40,6 MB) + Body `_D` / `_AS`,
  Cape `_D` / `_AS`, Eye_01 `_D` / `_AS`
- `Hero_Clause_Traitor_Cos20Advance_Weapon.fbx` + `_D.png` / `_AS.png`

### Trang phục 2 — Cos21Ash
- `Hero_Clause_Traitor_Cos21Ash_Body.fbx` (38,7 MB) + Body `_D` / `_AS`,
  Cape `_D` / `_AS`, Eye_01 `_AS`, Eye_02 `_D`, Hair_02 `_D` / `_AS`
- `Hero_Clause_Traitor_Cos21Ash_Weapon.fbx` + `_D.png` / `_AS.png`

### Ảnh 2D tham khảo (`2D_ref/`, từ `faberuser/kingsraid-data`)
- `sa.png` — splash art Rebel Clause (xem trước tạo hình)
- `ico.png`, `uw.png` (Unique Weapon), `sw.png` (Soul Weapon)
- `cos/Basic.png`, `cos/Ashen.png`, `cos/Limited.png` — ảnh trang phục
- `Rebel Clause.json` — data hero (hero-facial)

## Đưa vào Unity (giống cách đã làm với Kasel — Prompt 171)

1. Giải nén vào `Assets/Art/Characters3D/RebelClause/`, giữ nguyên tên file.
2. Import FBX với Rig = **Generic** (giữ nguyên takes gốc, không Humanoid).
3. Lắp nhân vật: Body làm gốc, Hair + Facial remap xương về xương Body
   cùng tên (Bip001), Weapon parent vào xương tay `Bip001 R Hand`.
   Rebel Clause dùng kiếm 2 tay, KHÔNG có khiên (không như Clause thường).
4. Đổi trang phục = thay cặp Body FBX + Weapon FBX
   (Vari05 ↔ Cos20Advance ↔ Cos21Ash), giữ nguyên Hair/Facial.
5. Animation dùng thẳng takes trong Body: Idle / Attack1 / Skill1 /
   Skill2 / Dead / Damage / Victory / ...

## Khác với Clause thường

- Clause thường có khiên + kiếm 1 tay; Rebel Clause (Traitor) dùng
  đại kiếm 2 tay, không có thư mục Shield nào trong kho.
- Kho Clause thường có 10 bộ Cos (SL/Idol/Summer/Frozen/Maid/NewYear/
  Advance/Wedding/Thanks...); Rebel Clause chỉ có 2 bộ Cos
  (Cos20Advance, Cos21Ash) + Vari05 mặc định.
