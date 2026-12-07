# GAME DESIGN DOCUMENT (GDD) – CODEX READY v0.12

**Tên dự án:** Chưa đặt tên  
**Phiên bản:** 0.12 – PillarField generated map  
**Ngày cập nhật:** 07/12/2026  
**Thay thế:** `GDD_Codex_v0.11.md` (giữ lại làm lịch sử)  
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

### 2.2. Dual Swing Grapple [DONE - PROVISIONAL]
- `GrappleSystem.cs` supports independent left/right hooks on valid static terrain surfaces using gravity integration and sequential rope sphere constraints. Rope visuals run from each animated hand muzzle to its camera-aimed anchor.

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

| Input | Action |
|---|---|
| Q | Fire/hold left hook from left hand; release detaches left rope |
| E | Fire/hold right hook from right hand; release detaches right rope |
| Gamepad left/right shoulder | Optional left/right hook bindings |
| Space | Reel in every attached rope |
| A/D | Lateral swing force, usable without Space |
| W/S | Camera-relative forward/back swing force |
| LMB | Energy Beam |
| RMB | No grapple action |
| F | Interact (moved from E to free the right-hook key) |

- The player can grapple any static terrain surface; `GrappleAnchor` points are not required and its script/assets are obsolete legacy content. Controls: hold Q for the left hand hook and E for the right hand hook; release each key to detach that rope. RMB does not fire a grapple. Space reels in all attached ropes, A/D steers laterally, W/S adds projected forward control, and LMB remains Energy Beam. Optional gamepad bindings use left/right shoulder for Q/E hooks.
- **Swing physics:** keep velocity on attachment and set rope length to the current hook distance (at least the minimum). Apply full gravity, then constrain the player to the rope sphere by removing only outward radial velocity and correcting any excess distance; tangential velocity is preserved. A/D lateral and W/S forward acceleration are camera-relative and projected onto the average rope tangent plane. For two hooks, each rope independently removes outward radial velocity and corrects position sequentially so the player remains within both rope spheres. Space shortens rope and adds modest acceleration toward the hook. Detaching preserves carried velocity; grounded response is suppressed briefly after attach/release so collision does not erase momentum. No speed steering or downswing impulse is used; light linear air drag and a 45 m/s hard swing cap limit runaway speed.
- **Swing tuning defaults (v0.10):** gravity multiplier 1.0; minimum rope length 3 m; lateral acceleration 30 m/s²; forward acceleration 15 m/s²; reel speed 20 m/s; reel pull acceleration 25 m/s²; linear swing air drag 0.05/s; hard swing speed cap 45 m/s; release boost 1.08 above 5 m/s. Air control after release is 0.1 for 0.4 s. There is no soft speed cap or quadratic drag; swing input and reeling do not fade with speed. Each hook has its own 0.25 s cooldown and may attach to valid static surfaces within 40 m.
- Anchor selection uses the exact camera-center hit, with the existing near-center sphere fallback. Each hook has an independent 0.25 s cooldown; cooldown uses unscaled time. F3 reports left/right hook state, each rope length and distance, and a simple current-speed readout; the chain resets after two seconds with no attached hook.
- Camera effects smooth back to base FOV and neutral roll after release. Rope width is 0.05 m and shoots out over 0.1 s. Miss flick duration is 0.16 s and 12°. Hand aim smoothing is 14; release whoosh volume scale is 1. Optional AudioSource hooks accept attach, release and swing-whoosh clips without requiring assets. Each hand aims at its own anchor while its hook is attached.

### SwingArena map and navigation [PROVISIONAL]
- `Tools/DoAn2/Create SwingArena` builds a separate 140 m arena with perimeter walls, ring towers/arches, stepped central temple, pillars and cover, and an Editor-built NavMesh. Enemy steering uses NavMeshAgent direction with Rigidbody movement and a straight-line fallback in TestArena.
- Q/E dual hooks, Space reels in all attached ropes, and LMB fires the beam. A/D steers laterally without requiring Space; W/S may add smaller projected forward acceleration. Space suppresses jump while attached and for 0.25 s after attach/release. Each hook has its own 0.25 s cooldown.
- Each hook’s rope origin and projectile visual begin at its wrist-top anchor, attached to and following the animated hand. Aim still raycasts from the camera crosshair; rope physics use the player body pivot and surface hit point.
- Temporary return-to-spawn debug key Y; J/P/O/F3/H/T/G/N/K remain available.

## 6. Module additions in v0.7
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

Each hook uses a `Ready -> Flying -> Attached -> Retracting -> Cooldown -> Ready` lifecycle. Pressing and holding Q or E captures a camera-center hit on a valid static surface. If the ray misses, the existing 0.3 m sphere cast fallback accepts contacts within 0.5 m of the ray. No aim cone or grounded anchor adjustment is used.

The hook flies in a straight line from that hook’s top-of-wrist muzzle emitter to the captured point; aim remains camera-centered. Flight duration is `max(minFlightTime, distance / hookSpeed)`. Defaults are 110 m/s, 0.06 s minimum, and 40 m range (about 91 ms at 10 m, 182 ms at 20 m, and 364 ms at 40 m). The loaded hook sits at the muzzle when Ready, travels out on fire, and returns into the muzzle on retract. The compact voxel launcher uses a 0.18–0.25 m steel barrel, cyan emitter ring, and side reel, built as shared meshes/materials without per-frame allocations. Its emitter changes from palette red-orange during cooldown to cyan at Ready. Both hands use the same dark steel/cyan palette. The 0.05 m rope runs from the wrist-top muzzle emitter to the moving hook ring and remains a visual line that may pass through terrain.

Releasing Q or E retracts that hook at 160 m/s and starts the 0.25 s cooldown. F3 reports both hook states, rope lengths and distances, plus current speed as documented in section 5. Jump input is suppressed while attached and for 0.25 s after attach/release; player collision removes only velocity entering walls.

## 6. RuinedCity map [PROVISIONAL]

- A separate deterministic city, approximately **256 × 256 units**, centered at the origin. Generate or rebuild with **Tools → DoAn2 → Create RuinedCity**; the seed field defaults to `12345`. The generator creates `Assets/Scenes/RuinedCity.unity` and adds RuinedCity and SwingArena to Build Settings.
- An irregular 6 × 6 block layout leaves roughly 14–20-unit streets and plazas. The generator places about 120–220 voxel-style stone buildings across low ruins (8–20 high), mid towers (25–50), and tall towers (60–90), with broken caps, some ledges, skybridges, and floating hook platforms.
- One central landmark spire is about 122 units high and uses cyan rune accents. Shared ruins palette materials, static geometry, and simple box colliders keep the city compatible with the project’s integrated-graphics target. Perimeter walls, overhead boundary colliders, and a kill/respawn plane contain the player.
- City hookables use the existing grapple rule: static, non-trigger collider, no Rigidbody, and no combat/enemy component. No grapple physics, tuning, or combat code is changed. The generator samples street positions and logs hook coverage for a 40-unit range and 15-unit minimum anchor height; it adds pillars when measured coverage falls below 90%.
- Fog is disabled. The camera far clip is 650 units and a solid sky color with flat ambient light keeps distant towers readable. Existing 640 × 360 pixel rendering remains in use.
- The editor generator bakes a street-and-plaza NavMesh. Raised buildings, bridges, and hook geometry are Not Walkable. WaveManager uses NavMesh-valid locations in a 35–70-unit ring around the player. Spawn point gizmos can be toggled in the Scene view; the debug overlay adds player world position and 64-unit chunk coordinates.
- Regeneration is deterministic from the seed. RuinedCity scene and NavMesh data are generator outputs; run the menu command to recreate them when they are not checked in.

**Verification note:** The editor generator and scene have not been run in Unity in this environment. Verify Console output, coverage, swinging, NavMesh waves, pixel rendering, performance, and SwingArena after generation.

## Hook anchors (v0.10)

Left and right hook anchors are children of their animated hand meshes, positioned on the dorsal wrist just forward of the wrist. Each carries a compact dark-stone voxel launcher with a cyan front accent; the anchor is the launcher muzzle. Anchor local offsets/rotations and launcher scale are Inspector settings under GrappleSystem → Hook Anchors, with Scene-view gizmos for both origins. Camera-center raycasts still select the surface; anchors affect visual launch, flight and rope origins only. The rope constraint remains based on the player body pivot and the hit point.


## Performance notes (v0.11)

- Standalone and Editor default to the **Low spec** quality profile: realtime shadows off, one cascade configured, 70-unit shadow distance, one pixel light, and low texture/LOD settings. The PC URP asset disables soft shadows, additional-light shadows, depth/opaque textures, HDR, and SSAO. RuinedCity creates one directional light with shadows disabled and no per-building lights.
- `Tools/DoAn2/Create RuinedCity` includes **Optimize for integrated GPU** (on by default). When enabled, static city renderer geometry is combined by shared material into 16 × 16-unit render chunks; original per-object colliders remain, preserving grapple surfaces and collider-based NavMesh input. Rune and ledge chunks use an LODGroup to cull them when their screen size is below 1.5%. The generator reports render batch estimate, shadow setting, light count, collider count, and hook coverage.
- `PixelRenderController` renders the scene camera into a point-filtered 640 × 360 RenderTexture when enabled, then displays that image full-screen. Confirm the actual Game view and GPU behavior in Unity; this static review cannot verify the active camera wiring or driver stability.
- Unity was unavailable for this change. Regenerate RuinedCity and inspect Console, draw calls, pixel rendering, culling, hook coverage, NavMesh spawning and runtime stability on the integrated GPU before treating these settings as verified.

## 7. PillarField map [PROVISIONAL]

- `Tools → DoAn2 → Create PillarField` opens the deterministic Editor generator. It builds `Game/Assets/Scenes/PillarField.unity`, saves once after geometry and again after baking the NavMesh, then registers the scene in Build Settings alongside SwingArena. Regenerate through the menu; scene and NavMesh data are generator outputs.
- The default field is 300 × 300 units around the origin, with a clear player start and five broad no-pillar landing/fight zones. Seed defaults to `12345`; placement uses jittered spacing and creates nearby mixed-height clusters.
- Default tier shares/heights: low 30% at 10–20, mid 40% at 25–45, tall 25% at 50–80, spires 5% at 90–110. Pillars use 3–6-unit stone thickness, occasional 8 × 3 slabs, stepped upper sections, optional ledges, and cyan rune accents. Floating platforms default to 40 at 20–60 height and 6–14 size; arches default to 25 at 20–55 height. Share, size, count, spacing, and detail controls are exposed in the window.
- All terrain hooks use static BoxColliders, no Rigidbody, and the existing GrappleSystem validity rule; enemies and dynamic objects remain non-hookable. No swing physics, tuning, Q/E input, or WaveManager behavior is changed. Platforms and arches receive the same static hookable collider behavior. Pillar/bridge/NavMesh obstruction is marked Not Walkable.
- Hook coverage is sampled over ground at 12-unit intervals using the 40-unit hook range and 15-unit minimum anchor height. If below 95%, the generator adds spaced fill pillars and reports coverage, average nearby hookable surfaces, tier counts, height range, chunk/collider/triangle estimates, overlap rejections, and generation time.
- The map uses the RuinedCity palette materials and player/combat scene setup, no fog, a 600-unit camera far clip, a shadowless directional light, static render chunks by material in 16-unit regions, and detail LOD culling. A perimeter wall, overhead invisible BoxCollider boundary, and kill/respawn plane contain the player. NavMesh spawn gizmos are sampled from valid ground around the player; enemies retain the 35–70-unit spawn band.
- **Verification:** Unity was not available for this change. Run the menu in the Editor and inspect Console errors, generated scene and NavMesh, coverage percentage, swing targets/landing, enemy navigation/waves, Build Settings, and integrated-GPU stability. SwingArena and RuinedCity were not regenerated.