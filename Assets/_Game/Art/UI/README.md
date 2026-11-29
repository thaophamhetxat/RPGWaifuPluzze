# Art/UI — bộ UI game mới

## ClassicDarkFantasyKit/ — Classic Dark Fantasy RPG UI Kit (CC0 1.0)

Bộ kit anh gửi chiều 2026-11-29 (`Classic_Dark_Fantasy_RPG_UI_Kit.zip`).
114 PNG RGBA + 98 SVG + font Cinzel & Crimson Text (SIL OFL 1.1) +
`nine_slice_margins.json` (9-slice margins, Unity dùng `[L,B,R,T]`).
Theme Godot 4 đi kèm chỉ để tham khảo — Unity import tay.

- `png/` — buttons, tabs, controls, HUD bars/globes, slots, panels.
- `svg/` — bản vector gốc của các PNG.
- `fonts/` — Cinzel + Crimson Text.
- `nine_slice_margins.json` — margins 9-slice cho từng panel.

**Bẫy font (đã kiểm chứng bằng fontTools):** Cinzel KHÔNG có dấu tiếng Việt
ghép (ố ệ ữ ơ ư ả ộ) — tiêu đề tiếng Việt dùng **Crimson Text Bold**,
Cinzel chỉ dùng cho số / chữ không dấu.

**Lưu ý tone:** kit tối (obsidian/brass), nền game sáng — dùng parchment +
gold là chính, panel đen dùng ít thôi (đọc như cục đen trên nền sáng).

## icons/ — icon tự vẽ (Tử Linh vẽ 2026-11-29, PNG trong suốt 256×256)

Kit KHÔNG có icon nội dung game nên vẽ riêng:
- `icon_coin_gold.png` — Vàng
- `icon_gem_linhthach.png` — Linh thạch
- `icon_bolt_the_luc.png` — Thể lực
- `icon_mail.png` — Thư (phong bì vàng + sáp)

## ui/ — border sprite tự vẽ (dùng với UI Image Type = Sliced)

- `pill_border_gold.png` (512×160, border 80) — viền pill (bản v9 trở về
  trước; từ v10 pill dùng nền tối theo ảnh mẫu, không dùng sprite này nữa)
- `btn_square_border_gold.png` (256×256, border 30) — viền nút vuông

## File lẻ

- `nav_bar_cut.png` — thanh nav dưới đã cắt nền đen (2560×572, trong suốt):
  Shop / Nhân vật / kiếm chéo giữa (đánh) / Túi / banner. Gốc là JPG
  2560×800 không alpha; Unity cần PNG trong suốt thì dùng file này.
- `avatar_frame_square.png` — khung avatar vuông (viền navy, góc vàng,
  giữa parchment) làm tham khảo; portrait thật bỏ vào trong.
- `bg_sanh_chinh.jpg` — background đảo bay, đã crop watermark Meta AI ở
  bản demo (1008×2040). **Bản ship cần ảnh nền sạch không watermark.**
