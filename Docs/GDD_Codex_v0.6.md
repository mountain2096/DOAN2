# GAME DESIGN DOCUMENT (GDD) – CODEX READY v0.6

**Tên dự án:** Chưa đặt tên  
**Phiên bản:** 0.6.1 – Cập nhật mô hình swing và nguồn bắn ở bàn tay  
**Ngày cập nhật:** 07/12/2026  
**Thay thế:** `GDD_Codex_v0.5.md` (bản v0.4 chỉ còn giá trị lịch sử)  
**Trạng thái hiện tại:**  
- **Đã hoàn thành (first-pass, PROVISIONAL):** Milestone 0–5, lộ trình hình ảnh V1–V5 (voxel placeholder sinh tự động bằng code), và đòn đánh cơ bản của Energy Hand (**Energy Beam**).  
- **Đang ở đâu:** Prototype chơi được trong scene `Game/Assets/Scenes/TestArena.unity` (tạo/cập nhật qua menu `Tools/DoAn2/Create TestArena`).  
- **Sắp làm gì:** Milestone 6 (nội dung chiến đấu, quái vật, nâng cấp thật và Boss/ML-Agents), sau đó Swing grapple and the SwingArena; gesture control follows completion of gameplay design. Skills, official upgrades, new monsters and bosses remain later/TBD.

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
11. Không thêm spam `Debug.Log`; diagnostics require a serialized opt-in flag defaulting false. Keep palette colors only, preserve pixel render P/O, hands J, F3, level-up, EXP, waves, Energy Beam and overheat.
12. Sau mỗi task, nêu rõ: các file đã tạo/sửa, cách chạy thử từng bước, phần không thể tự kiểm chứng và phần còn thiếu.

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

### 1.1. Quyết định nghệ thuật được khôi phục [CONFIRMED / PROVISIONAL]
- Palette: shadow `#14161C`, `#2A2E38`; stone `#4A5060`, `#727889`, `#A3A8B5`; earth/sand `#6B5A4A`, `#A8916F`, `#D9C9A3`; cyan energy `#0E5A66`, `#1FA7A8`, `#4FE3D5`, `#C8FFF4`; danger `#8C2F39`, `#E8553A`, `#FFB03B`; UI text `#F2F4F8`.
- Cyan communicates the player side; orange/red communicates danger. Maximum three shades per material; no gradients. Enemy look: stone golems with amber core. Hands: voxel technomagic first-person hands. HUD: compact low-resolution pixel UI.
- Performance on integrated graphics: no per-frame `Find*`, no per-frame allocations, no post-processing, and no extra cameras without reason. Brace-check edited files, cross-check member names between files, keep every Create menu idempotent, and report honestly what was not verified.

## 2. Hiện trạng đã làm được (What's Built)

### 2.1. Core Player, Camera & Input [DONE]
- First-person movement & camera look: `PlayerMovement.cs`, `CameraController.cs`.
- Kiến trúc Input tách biệt qua interface `IInputProvider.cs` và implementation `KeyboardMouseInput.cs` (chuột + bàn phím cho giai đoạn prototype).

### 2.2. Swing Grapple (Tay trái) [DONE - PROVISIONAL]
- `GrappleSystem.cs` swings from any valid static terrain surface using gravity integration and a rope sphere constraint. Ground snap is bypassed while attached, and grounded attachment receives a small upward impulse. Rope visuals run from the animated left fingertip `LeftMuzzle` to the camera-aimed anchor.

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

### Milestone 7 – AI nhận diện cử chỉ tay (và giọng nói) [LATER]
- Begin after gameplay design is complete. Use a new `IInputProvider`; do not couple gameplay to devices. Voice input remains TBD.

### Milestone 8 – Grapple Swing & Hoàn thiện [IN PROGRESS / CONFIRMED]
- Implement swing grapple and SwingArena. Hand gesture control follows gameplay design. Skills, real upgrades, new monsters and bosses are later and TBD; pending user wishes stay TBD.
- Thay thế/nâng cấp các asset voxel placeholder bằng asset hoàn thiện hơn, cân bằng số liệu gameplay, âm thanh và polish.

---

## 5. Swing Grapple [CONFIRMED by user]
- The player can grapple any static terrain surface; `GrappleAnchor` points are not required and its script/assets are obsolete legacy content.
- Controls: hold RMB to attach and stay attached, release RMB to detach while retaining velocity, hold Space to reel toward the anchor; LMB remains Energy Beam. Keyboard, mouse, and gesture sources stay behind `IInputProvider`; only `KeyboardMouseInput` and `DebugCombatTools` may read hardware.
- Swing uses semi-implicit gravity integration with substeps, projection to the rope sphere, and outward radial velocity removal while retaining tangential momentum. While attached, A/D applies 32 m/s² lateral acceleration projected onto the rope tangent plane and turns tangential velocity toward the chosen side at 90°/s while preserving its magnitude; W/S applies 8 m/s² along-arc acceleration. Mouse-look steering remains 60°/s toward projected camera forward without changing speed magnitude. Attached ground contact cancels only downward velocity; wall contacts remove only inward velocity.
- Anchor selection uses the exact camera-center hit, with the existing near-center sphere fallback. RMB presses buffer for 0.15 s across cooldown; cooldown uses unscaled time. The debug overlay reports the last failed attach reason and, while Space is held, the A/D value and pull-direction angle.
- Speed is hard-capped at 32 m/s after swing and release updates and during free flight. Boost strength scales down linearly from 70% speed to zero at the cap. Release boosts only apply below 80% of cap and have a 0.6 s lockout. Free-flight drag is 0.15/s. Defaults retained: range 40 m; minimum rope 5 m; attach rope multiplier 0.9; gravity multiplier 2; tangent launch 8 m/s and anchor-directed launch 4 m/s; pull target 12 m/s with 30 m/s² acceleration, A/D pull bias 0.8 and 30 m/s² lateral spiral acceleration; minimum pull distance 3 m; swing drag 0.1/s; downswing boost 12 m/s²; release speed boost 5 m/s and upward boost 6 m/s; grapple cooldown 0.25 s; maximum attachment 20 s.
- Camera feedback defaults: speed FOV boost up to 20° over 0–35 m/s, smoothing 5; roll up to 6°; both return smoothly at low speed/landing. Rope width is 0.05 m and shoots out over 0.1 s. Miss flick duration is 0.16 s and 12°. Hand aim smoothing is 14; release whoosh volume scale is 1. Optional AudioSource hooks accept attach, release and swing-whoosh clips without requiring assets. The left hand aims at the anchor while attached; right hand remains unchanged.
- Debug overlay shows speed and 32 m/s cap, rope length, anchor height, grapple state, remaining cooldown, and last failure reason; its toggle can show a marker at the rope start. The start samples `LeftMuzzle` after hand/camera updates, projects it through the hand-render camera to the display-camera viewport at 0.8 m, and supports a serialized viewport offset. Rope start width is constant and line alignment is View. Energy Beam targeting and damage remain camera-centered; HUD layout is unchanged.

### SwingArena map and navigation [PROVISIONAL]
- `Tools/DoAn2/Create SwingArena` builds a separate 140 m arena with perimeter walls, ring towers/arches, stepped central temple, pillars and cover, and an Editor-built NavMesh. Enemy steering uses NavMeshAgent direction with Rigidbody movement and a straight-line fallback in TestArena.
- New input mapping: RMB grapple, Space gently reels toward the anchor while attached, and LMB fires the beam. Space steers inward toward a 12 m/s target using 30 m/s² acceleration, stops within 3 m, and shortens rope length while gravity, steering, and the pendulum constraint continue. A/D biases pull direction (0.8) and adds 30 m/s² tangential spiral acceleration; A/D steering is 32 m/s² with 90°/s direction response. With no A/D, Space pulls directly toward the anchor. Space does not jump while attached or for 0.25 s after attach/release. Releasing RMB preserves velocity and applies the configured upward/forward boost while ascending or past the arc bottom.
- Grapple cooldown is 0.25 s of unscaled time; the existing 0.15 s grapple input buffer remains. Maximum grapple speed is 32 m/s.
- Rope origin is sampled from the animated left fingertip `LeftMuzzle` after the hand/camera updates, then mapped through the hand render viewport to the display camera at the configured depth. The F3 debug panel can show a rope-start marker.
- Temporary return-to-spawn debug key Y; J/P/O/F3/H/T/G/N/K remain available.

## 6. Module additions in v0.6
- Input: `GrappleHeld`, edge-triggered `GrapplePressed`, and `PullHeld` (Space) support grapple movement; `JumpPressed` remains for ordinary movement.
- Player: velocity-based `PlayerMovement` with swing external control that does not apply grounded velocity snapping.
- Grapple: pendulum constrained `GrappleSystem`, `GrappleRopeVisual`, legacy `GrappleAnchor` marked obsolete.
- Rendering: `SpeedFovEffect`; UI: swing grapple label and aim tint.
- Editor: `Tools/DoAn2/Create SwingArena`; Navigation: AI Navigation package, `NavMeshSurface`, Rigidbody enemies steered by NavMeshAgent.
- TEMP debug keys: Y returns to spawn; existing J/P/O/F3/H/T/G/N/K remain.

## 7. Chỉ dẫn nhanh cho agent khi nhận task mới

1. Kiểm tra `Game/Assets/Scripts/` trước khi viết code mới để tái sử dụng đúng các hệ thống đang có (`IInputProvider`, `IAbility`, `Health`, `WaveManager`, `UpgradeSystem`).
2. Nếu cần cập nhật scene `TestArena.unity` hoặc tạo asset/prefab, hãy cập nhật `CreateTestArena.cs` (đảm bảo idempotent) để người dùng chạy lại menu `Tools/DoAn2/Create TestArena`.
3. Các phần đang `[TBD]` (skill mới, loại quái mới, upgrade thật, Boss, mapping cử chỉ) phải hỏi hoặc xác nhận với người dùng trước khi chốt thiết kế.
# Grapple Hook Update

The grapple uses a `Ready -> Flying -> Attached -> Retracting -> Cooldown -> Ready` lifecycle. Pressing RMB captures the camera-center ray hit point, collider, and surface normal. If the ray misses, a 0.3 m sphere cast along the same ray is allowed, and only accepted when the contact remains within 0.5 m of the ray. No aim cone or grounded anchor adjustment is used.

The hook flies in a straight line from the left-hand muzzle emitter to the captured point. Flight duration is `max(minFlightTime, distance / hookSpeed)`. Defaults are 110 m/s, 0.06 s minimum, and 40 m range (about 91 ms at 10 m, 182 ms at 20 m, and 364 ms at 40 m). The loaded hook sits at the muzzle when Ready, travels out on fire, and returns into the muzzle on retract. The compact voxel launcher uses a 0.18–0.25 m steel barrel, cyan emitter ring, and side reel, built as shared meshes/materials without per-frame allocations. Its emitter changes from palette red-orange during cooldown to cyan at Ready. Both hands use the same dark steel/cyan palette. The 0.05 m rope runs from the muzzle emitter to the moving hook ring and remains a visual line that may pass through terrain.

Releasing RMB retracts the hook at 160 m/s and starts the 0.25 s cooldown. A miss travels to max range before retracting. The 0.15 s input buffer remains. F3 shows the captured aim point and reports hook state, distance, flight ETA, miss status, and pull speed; while Space is held it also shows pull direction angle and A/D input.

While attached, Space steers velocity toward a 12 m/s inward target with 30 m/s² maximum acceleration. A/D steers the pull direction with a 0.8 side bias and adds 30 m/s² tangential acceleration to curve around the anchor. Reeling stops within 3 m and shortens rope length to the current distance. The hard speed cap remains 32 m/s. Jump input is suppressed while attached and for 0.25 s after attach/release; player collision still removes velocity into walls.
