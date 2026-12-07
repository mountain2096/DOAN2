# GAME DESIGN DOCUMENT (GDD) – CODEX READY v0.5

**Tên dự án:** Chưa đặt tên  
**Phiên bản:** 0.5 – Tổng hợp hiện trạng triển khai thực tế để bàn giao cho agent tiếp theo  
**Ngày cập nhật:** 07/12/2026  
**Thay thế:** `GDD_Codex_v0.4.md` (bản v0.4 chỉ còn giá trị lịch sử)  
**Trạng thái hiện tại:**  
- **Đã hoàn thành (first-pass, PROVISIONAL):** Milestone 0–5, lộ trình hình ảnh V1–V5 (voxel placeholder sinh tự động bằng code), và đòn đánh cơ bản của Energy Hand (**Energy Beam**).  
- **Đang ở đâu:** Prototype chơi được trong scene `Game/Assets/Scenes/TestArena.unity` (tạo/cập nhật qua menu `Tools/DoAn2/Create TestArena`).  
- **Sắp làm gì:** Milestone 6 (nội dung chiến đấu, quái vật, nâng cấp thật và Boss/ML-Agents), sau đó Milestone 7 (AI nhận diện cử chỉ tay qua webcam), rồi Milestone 8 (Grapple Swing & hoàn thiện).

---

## 0. Mục đích và quy tắc sử dụng tài liệu

Tài liệu này là nguồn tham chiếu chính cho người phát triển và các agent lập trình (Codex, Antigravity hoặc công cụ tương tự) khi tiếp quản và triển khai tiếp dự án. Mục tiêu là giúp agent mới hiểu ngay: **ta đã làm được gì, đang ở đâu, và sắp làm gì**, cùng các quy tắc bắt buộc.

### 0.1. Quy ước trạng thái

- **[CONFIRMED]**: Người dùng đã xác nhận. Không tự ý thay đổi.
- **[PROVISIONAL]**: Đề xuất tạm thời để làm prototype. Có thể thay đổi sau khi kiểm thử.
- **[TBD]**: Chưa quyết định. Agent không được tự sáng tác thành tính năng chính thức.
- **[LATER]**: Có định hướng nhưng chưa triển khai ở giai đoạn hiện tại.
- **[DONE]**: Đã được triển khai trong repo. Giá trị số đi kèm vẫn thường là **[PROVISIONAL]**.

### 0.2. Quy tắc bắt buộc dành cho agent

1. Đọc tài liệu này trước khi sửa hoặc tạo mã nguồn liên quan đến game.
2. Chỉ triển khai đúng phạm vi được yêu cầu trong từng task. Không tự xây toàn bộ game trong một lần.
3. Không tự quyết định nội dung đang đánh dấu **[TBD]** (kỹ năng mới, cốt truyện, loại quái vật, Boss, nâng cấp chính thức, thông số cân bằng, hình ảnh chính thức, mapping cử chỉ/giọng nói).
4. Không hard-code thông số gameplay. Dùng `[SerializeField]` hoặc `ScriptableObject` để chỉnh trong Inspector.
5. Giữ các hệ thống độc lập. Ví dụ: Grappling Hook và Ability không được phụ thuộc trực tiếp vào webcam, MediaPipe hoặc micro.
6. **Gameplay code không được tham chiếu trực tiếp `Keyboard`, `Mouse` hay thiết bị nhập liệu.** Chỉ các lớp Input Provider (như `KeyboardMouseInput`) và công cụ debug (`DebugCombatTools`) được phép.
7. **Không chạy `git commit` hoặc `git push`.** Người dùng tự commit sau khi chạy thử.
8. **Không sửa `ProjectSettings`, `Packages/manifest.json`, `.gitignore`, TagManager hoặc Physics layers** nếu không thật sự cần; nếu cần thì nêu rõ lý do trước.
9. **Không tạo thủ công `.meta`, `.prefab`, `.mat`, `.asset`, `.unity`.** Prefab, material, ScriptableObject và scene được tạo/cập nhật qua script Editor (`Tools/DoAn2/Create TestArena` hoặc script Editor tương ứng), và phải an toàn khi chạy lại nhiều lần (tái sử dụng asset đã có, không tạo trùng).
10. **Không khẳng định mã biên dịch hoặc scene chạy được nếu chưa kiểm chứng.** Nếu agent không mở được Unity thì phải nói rõ phần nào chưa kiểm chứng.
11. Sau mỗi task, nêu rõ: các file đã tạo/sửa, cách chạy thử từng bước, phần không thể tự kiểm chứng và phần còn thiếu.

---

## 1. Tổng quan sản phẩm

- **Thể loại:** First-person Survivors-like / Roguelite 3D. **[CONFIRMED]**
- **Cơ chế hai tay:**
  - **Tay trái:** Grappling Hook để di chuyển và né tránh. **[CONFIRMED]**
  - **Tay phải:** Energy Hand để chiến đấu và kích hoạt kỹ năng. **[CONFIRMED]**
- **Phong cách hình ảnh:** 3D Pixel Art / retro low-resolution, chủ đề Technomagic (tàn tích đá cổ đại + rune cyan; kẻ địch/năng lượng bão hòa cao). Render ở độ phân giải nội bộ thấp (**640×360** mặc định, có thể chuyển 320×180 / 480×270 / 640×360 để test) rồi phóng lên bằng point filtering. **[CONFIRMED / DONE - PROVISIONAL]**
- **Ba thành phần AI định hướng cho đồ án:**
  1. Nhận diện cử chỉ tay qua webcam để điều khiển. **[CONFIRMED - LATER]**
  2. Nhận diện giọng nói/âm thanh bổ sung. **[CONFIRMED - LATER]**
  3. Học tăng cường (RL) cho Boss AI bằng Unity ML-Agents. **[CONFIRMED - LATER]**

---

## 2. Hiện trạng đã làm được (What's Built)

### 2.1. Core Player, Camera & Input [DONE]
- First-person movement & camera look: `PlayerMovement.cs`, `CameraController.cs`.
- Kiến trúc Input tách biệt qua interface `IInputProvider.cs` và implementation `KeyboardMouseInput.cs` (chuột + bàn phím cho giai đoạn prototype).

### 2.2. Grappling Hook (Tay trái) [DONE]
- `GrappleSystem.cs` và `GrappleAnchor.cs`: hỗ trợ Grapple Pull tới các điểm bám hợp lệ, có material phân biệt trạng thái được phép / không được phép (`GrappleAnchor_RuneAllowed.asset`, `GrappleAnchor_RuneDisallowed.asset`).
- Grapple Swing để dành cho Milestone 8 **[LATER]**.

### 2.3. Combat & Energy Hand (Tay phải) [DONE - PROVISIONAL]
- Hệ thống sát thương & máu: `Health.cs`, `DamageInfo.cs`, `HitFlash.cs`, `TargetDummy.cs`.
- Khung kỹ năng: `IAbility.cs`, `AbilitySystem.cs`.
- Đòn đánh cơ bản **Energy Beam**: `EnergyBeamAbility.cs`, `EnergyBeamData.cs`, `EnergyBeamVisual.cs`, cấu hình bằng `Game/Assets/Data/Abilities/EnergyBeam.asset`.
- Công cụ test nhanh: `DebugCombatTools.cs` (mã tạm cho debug).

### 2.4. Enemy, Waves & Progression [DONE - PROVISIONAL]
- **Enemy:** `EnemyController.cs`, `EnemyExpDrop.cs`, `EnemyGolemBob.cs`, prefab `EnemyPlaceholder.prefab`.
- **Waves:** `WaveManager.cs`, `WaveConfig.cs`, cấu hình thử nghiệm `TestWaveConfig.asset`.
- **EXP, Level & Upgrades:** `ExperienceSystem.cs`, `ExpOrb.cs` (`ExpOrb.prefab`), `LevelSystem.cs`, `UpgradeSystem.cs`, `UpgradeData.cs` với 4 asset thử nghiệm (`TestUpgrade_A_MaxHealth.asset`, `TestUpgrade_B_MoveSpeed.asset`, `TestUpgrade_C_LogOnly.asset`, `TestUpgrade_D_MaxHealthLarge.asset`).

### 2.5. Visual Track V1–V5 & HUD [DONE - PROVISIONAL]
- **Pixel Render & Hands Rig:** `PixelRenderController.cs`, `HandsRig.cs`.
- **Voxel Art sinh tự động bằng code:** `VoxelModelBuilder.cs`, `VoxelModelsData.cs` tạo ra `LeftHand`, `RightHand`, `EnemyGolem`, `ExpCrystal` (lưu trong `Assets/Models/Voxels/` và `Assets/Prefabs/Visuals/`), cùng bảng màu `VoxelPalette.asset` và material tàn tích (`RuinsFloorTile.asset`, `RuinsStoneTile.asset`).
- **HUD:** `HudController.cs`.

### 2.6. Scene & Editor Tooling [DONE]
- Scene kiểm thử chính: `Game/Assets/Scenes/TestArena.unity` (tạo/cập nhật qua `Game/Assets/Editor/CreateTestArena.cs` -> menu `Tools/DoAn2/Create TestArena`).

---

## 3. Cấu trúc mã nguồn hiện tại (`Game/Assets/`)

- `Scripts/Input/`: `IInputProvider.cs`, `KeyboardMouseInput.cs`
- `Scripts/Player/`: `PlayerMovement.cs`, `CameraController.cs`
- `Scripts/Grapple/`: `GrappleSystem.cs`, `GrappleAnchor.cs`
- `Scripts/Abilities/`: `IAbility.cs`, `AbilitySystem.cs`, `EnergyBeamAbility.cs`, `EnergyBeamData.cs`, `EnergyBeamVisual.cs`
- `Scripts/Combat/`: `Health.cs`, `DamageInfo.cs`, `HitFlash.cs`, `TargetDummy.cs`
- `Scripts/Enemy/`: `EnemyController.cs`, `EnemyExpDrop.cs`
- `Scripts/Waves/`: `WaveManager.cs`, `WaveConfig.cs`
- `Scripts/Progression/`: `ExperienceSystem.cs`, `ExpOrb.cs`, `LevelSystem.cs`, `UpgradeSystem.cs`, `UpgradeData.cs`
- `Scripts/Rendering/`: `PixelRenderController.cs`, `HandsRig.cs`
- `Scripts/Visual/`: `VoxelModelsData.cs`, `EnemyGolemBob.cs`, `Editor/VoxelModelBuilder.cs`
- `Scripts/UI/`: `HudController.cs`
- `Scripts/Debug/`: `DebugCombatTools.cs`
- `Data/`: `Abilities/EnergyBeam.asset`, `Upgrades/TestUpgrade_*.asset`, `Waves/TestWaveConfig.asset`
- `Editor/`: `CreateTestArena.cs`
- `Scenes/`: `TestArena.unity`, `SampleScene.unity`

---

## 4. Lộ trình tiếp theo (What's Next)

### Milestone 6 – Combat Content & Boss [NEXT / TBD]
- Thiết kế và triển khai nội dung chiến đấu thật:
  - Các loại quái vật chính thức (thay thế/mở rộng từ `EnemyPlaceholder`).
  - Hệ thống kỹ năng bổ sung cho Energy Hand (ngoài đòn cơ bản Energy Beam).
  - Danh sách nâng cấp (Upgrade) chính thức cho vòng lặp Roguelite.
  - **Boss & Boss AI:** thiết kế Boss xuất hiện sau số đợt nhất định; chuẩn bị kiến trúc để tích hợp học tăng cường (Unity ML-Agents) ở giai đoạn AI.

### Milestone 7 – AI nhận diện cử chỉ tay (và giọng nói) [PLANNED]
- Tích hợp nhận diện cử chỉ tay qua webcam thông qua một `IInputProvider` mới (không sửa trực tiếp logic gameplay của Grapple/Ability/Movement).
- Nghiên cứu bổ sung nhận diện giọng nói/âm thanh làm nguồn điều khiển phụ.

### Milestone 8 – Grapple Swing & Hoàn thiện [LATER]
- Bổ sung cơ chế đu dây (Grapple Swing) cho tay trái.
- Thay thế/nâng cấp các asset voxel placeholder bằng asset hoàn thiện hơn, cân bằng số liệu gameplay, âm thanh và polish.

---

## 5. Chỉ dẫn nhanh cho agent khi nhận task mới

1. Kiểm tra `Game/Assets/Scripts/` trước khi viết code mới để tái sử dụng đúng các hệ thống đang có (`IInputProvider`, `IAbility`, `Health`, `WaveManager`, `UpgradeSystem`).
2. Nếu cần cập nhật scene `TestArena.unity` hoặc tạo asset/prefab, hãy cập nhật `CreateTestArena.cs` (đảm bảo idempotent) để người dùng chạy lại menu `Tools/DoAn2/Create TestArena`.
3. Các phần đang `[TBD]` (skill mới, loại quái mới, upgrade thật, Boss, mapping cử chỉ) phải hỏi hoặc xác nhận với người dùng trước khi chốt thiết kế.
