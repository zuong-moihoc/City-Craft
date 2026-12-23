# Agri-Skyline 3D — Quy chuẩn Model 3D Địa hình Đồi Núi & Đường Đèo

Tài liệu hướng dẫn cho team 3D dựng bộ asset địa hình đồi cỏ, núi và đường đèo để thả trực tiếp vào Unity 6 (`AgriSkyline3D`) mà không cần chỉnh sửa code.

---

## 1. Danh sách model cần dựng

| Nhóm | Tên file đề xuất | Số lượng | Kích thước tham khảo (Rộng × Dài × Cao) | Ghi chú tạo hình |
| :--- | :--- | :---: | :--- | :--- |
| **Đồi cỏ xanh** | `Hill_Green_01..03.fbx` | 3 dáng | `10–16m × 10–16m × 1.5–3.0m` | Sườn thoai thoải, đỉnh bo tròn mềm, dễ ghép cạnh thung lũng |
| **Cụm núi chính** | `Mountain_Peak_01..04.fbx` | 4 dáng | `14–24m × 14–24m × 5.0–10.0m` | Chân núi xòe rộng, nhiều tầng mảng đá + cỏ rêu, không làm khối vuông cứng |
| **Đá tảng & mỏm đá** | `Rock_Natural_01..03.fbx` | 3 dáng | `2.0–4.5m × 2.0–4.5m × 1.2–3.0m` | Đá bo cạnh low-poly, đồng bộ phong cách `SimpleNaturePack` |
| **Kè đá & lan can đèo** | `Pass_RetainingWall.fbx`, `Pass_Guardrail.fbx` | 2 module | Dài `2.0m` / `4.0m` theo trục `+Z` | Dùng ghép nối dọc theo đường đèo (tùy chọn nâng cấp) |

---

## 2. Quy chuẩn kỹ thuật xuất file (Blender / Maya → Unity)

- **Định dạng:** `.fbx` (Binary, Apply All Transforms trước khi xuất).
- **Đơn vị & tỷ lệ:** `Meters`, Scale = `1.0`, trục **`+Y` hướng lên**, trục **`+Z` hướng tới trước**.
- **Vị trí Pivot:**
  - Đặt ở **chính giữa mặt đáy (`X = 0, Y = 0, Z = 0`)**.
  - Cho phần chân núi/đồi **ăn sâu xuống dưới `Y = 0` khoảng `0.4m – 0.8m`** (skirt) để khi đặt trên nền đất nghiêng không bao giờ bị hở gầm.
- **Phong cách & Material:**
  - Low-poly stylized, đồng bộ với bộ `SimplePoly City` và `SimpleNaturePack` đang có trong dự án.
  - Ưu tiên dùng chung 1 texture palette màu (`Colors_Palette.png`, chế độ `Point` hoặc `Bilinear`, không cần normal map nặng) để nhẹ draw call và ăn ánh sáng ngày/đêm/mùa tốt.
  - **Không** dùng màu tuyết trắng cứng trên chóp núi (trừ khi làm biến thể mùa đông riêng) — dùng đá granite xám ấm + cỏ rêu xanh.
- **Polycount đề xuất:**
  - Đồi / Đá tảng: `150 – 500 tris`
  - Cụm núi lớn: `600 – 1,800 tris`
- **Collider:** Không cần gắn collider phức tạp (hệ thống tự động lược bỏ sub-collider khi spawn để raycast lưới luôn chính xác).

---

## 3. Cách đưa vào game (không cần sửa code)

1. Chép file `.fbx` và texture vào thư mục: `Assets/Models/Terrain/`
2. Tạo Prefab tương ứng (nếu có chỉnh material).
3. Mở file **`Assets/Resources/CityPrefabProfile.asset`** trong Inspector của Unity:
   - Kéo các prefab núi/đồi vào mảng **`MountainPrefabs`**.
   - Kéo các prefab đá tảng vào mảng **`RockPrefabs`**.
4. Bấm **Play** — `CityAssetLoader` sẽ tự căn tỷ lệ, đặt đáy chạm mặt đất và xoay ngẫu nhiên theo seed bản đồ.
