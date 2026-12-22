# Agri-Skyline 3D (Unity 3D + UI Toolkit Framework)

Framework Unity 3D dành cho game **Nhà Quy Hoạch Thành Phố kết hợp Nông Nghiệp** (lấy cảm hứng từ *Cities: Skylines*), sử dụng **Unity UI Toolkit (UXML + USS)** hiện đại thay cho UI C# cũ.

## Cách mở trong Unity 6 / Unity 2022+ (3D URP)
1. Mở **Unity Hub** → Tạo project mới chọn template **3D (Universal Render Pipeline - URP)**.
2. Copy toàn bộ thư mục bên trong `C:\game\AgriSkyline3D\Assets\` dán vào thư mục `Assets\` của project Unity vừa tạo.
3. Trong **Project Settings → Player → Active Input Handling**, chọn **Both**.
4. Mở Scene trống, tạo Empty GameObject tên `Bootstrap`, bấm **Add Component** → chọn **`City3DBootstrapper`**.
5. Nhấn **`▶ Play`**!

## Các hệ thống cốt lõi đã code
1. **Camera 3D chuẩn Cities: Skylines (`SkylineCameraController.cs`)**:
   - `WASD` / Phím mũi tên: Di chuyển bản đồ.
   - `Q / E` hoặc giữ **Chuột phải kéo**: Xoay 360° quanh thành phố.
   - **Cuộn chuột**: Zoom gần/xa tự nghiêng góc camera.
2. **Đền bù giải tỏa cho người dân (`CompensationSystem.cs`)**:
   - Bản đồ khởi đầu có sẵn nhà dân & ruộng thuộc quyền sở hữu của người dân (`LandOwner.Citizen`).
   - Khi bạn vẽ **Đường nhựa / Đại lộ / Công trình** đè lên đất dân, game mở **Bảng Thẩm Định Đền Bù**:
     - **Đền bù 100% giá thị trường:** Dân hài lòng (`+3.5% Uy tín`).
     - **Cưỡng chế (45%):** Tiết kiệm ngân sách nhưng `-12% Uy tín` (dưới 30% nông dân sẽ **đình công** giảm 50% sản lượng lúa!).
3. **Giao thông & Kẹt xe thật (`TrafficManager.cs`, `TrafficVehicle.cs`)**:
   - Xe tải nông sản (`Farm → Market`) & Xe dân cư (`Residential → Market`) tự tìm đường **BFS** trên mạng lưới đường nhựa 3D.
   - `Đường 2 Làn` chịu được 3 xe/ô; `Đại Lộ 4 Làn` chịu được 9 xe/ô. Quá tải sẽ gây **KẸT XE** (xe bò chậm còn 18%, nông sản giao trễ bị giảm doanh thu!).
   - Bấm nút **`Bản đồ Kẹt Xe`** trên thanh trên cùng để xem bản đồ nhiệt giao thông (Xanh / Vàng / Đỏ).
4. **Giao diện Unity UI Toolkit (`CityHUD.uxml` + `CityHUD.uss`)**:
   - Thiết kế bằng stylesheet USS hiện đại, sắc nét, bo góc chuẩn game đô thị.
