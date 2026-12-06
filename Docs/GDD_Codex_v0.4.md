# GAME DESIGN DOCUMENT (GDD) – CODEX READY v0.4

**Tên dự án:** Chưa đặt tên  
**Phiên bản:** 0.4 – Gameplay nền tảng và lộ trình hình ảnh V1–V5 đã hoàn thành ở mức first-pass (PROVISIONAL)  
**Ngày cập nhật:** 06/12/2026  
**Thay thế:** `GDD_Codex_v0.3.md` (bản v0.3 chỉ còn giá trị lịch sử)  
**Trạng thái:** Milestone 0–5 và các bước hình ảnh V1–V5 đã DONE (first-pass, **PROVISIONAL**, voxel art chất lượng placeholder được sinh tự động bằng code). Bước tiếp theo là thiết kế gameplay cho đòn đánh cơ bản của Energy Hand, sau đó tới nội dung Milestone 6; nhận diện cử chỉ tay (Milestone 7) làm sau. Tài liệu vẫn chưa phải đặc tả hoàn chỉnh của toàn bộ game.

---

## 0. Mục đích và quy tắc sử dụng tài liệu

Tài liệu này là nguồn tham chiếu chính cho người phát triển và các agent lập trình (Codex, Antigravity hoặc công cụ tương tự) khi triển khai game. Mục tiêu là mô tả rõ những quyết định đã thống nhất, những gì đã được xây, những hệ thống cần xây tiếp và những chi tiết chưa được quyết định.

### 0.1. Quy ước trạng thái

- **[CONFIRMED]**: Người dùng đã xác nhận. Không tự ý thay đổi.
- **[PROVISIONAL]**: Đề xuất tạm thời để có thể làm prototype. Có thể thay đổi sau khi kiểm thử.
- **[TBD]**: Chưa quyết định. Agent không được tự sáng tác thành tính năng chính thức.
- **[LATER]**: Có định hướng nhưng chưa triển khai ở giai đoạn hiện tại.
- **[DONE]**: Đã được triển khai và người dùng đã kiểm thử trong Unity. Giá trị số đi kèm vẫn thường là [PROVISIONAL].

### 0.2. Quy tắc bắt buộc dành cho agent

1. Đọc tài liệu này trước khi sửa hoặc tạo mã nguồn liên quan đến game.
2. Chỉ triển khai đúng phạm vi được yêu cầu trong từng task. Không tự xây toàn bộ game trong một lần.
3. Không tự quyết định nội dung đang đánh dấu **[TBD]**, đặc biệt là kỹ năng, cốt truyện, loại quái vật, Boss, nội dung nâng cấp, thông số cân bằng, hình ảnh chính thức và cách điều khiển bằng cử chỉ hoặc giọng nói.
4. Nếu một chi tiết chưa được quyết định nhưng cần thiết cho prototype, hãy dùng giá trị cấu hình tạm thời, ghi rõ đó là giá trị thử nghiệm (PROVISIONAL) và không coi nó là thiết kế cuối cùng.
5. Không hard-code các thông số gameplay. Dùng `[SerializeField]` hoặc dữ liệu cấu hình (ScriptableObject) để dễ điều chỉnh trong Inspector.
6. Giữ các hệ thống độc lập. Ví dụ: Grappling Hook không được phụ thuộc trực tiếp vào webcam, MediaPipe hoặc micro.
7. Trước khi sửa nhiều file, hãy kiểm tra cấu trúc dự án hiện tại và tóm tắt kế hoạch ngắn gọn (3–5 dòng). Không ghi đè hoặc xóa mã nguồn đang chạy nếu chưa có lý do rõ ràng. Không phá hành vi của các milestone đã hoàn thành.
8. Sau mỗi task, nêu các file đã tạo/sửa, cách chạy thử từng bước, phần không thể tự kiểm chứng và phần còn thiếu.
9. Không tự thêm hệ thống ngoài phạm vi GDD chỉ vì cho rằng nó sẽ làm game hay hơn.
10. Ưu tiên prototype chạy được, dễ kiểm tra và dễ mở rộng hơn là tạo nhiều mã nguồn chưa thể kiểm chứng.
11. **Không chạy `git commit` hoặc `git push`.** Người dùng tự commit sau khi chạy thử.
12. **Không sửa `ProjectSettings`, `Packages/manifest.json`, `.gitignore`, TagManager hoặc Physics layers** nếu không thật sự cần; nếu cần thì nêu rõ lý do trước. Không thêm package mới nếu chưa được phép.
13. **Không tạo thủ công các file `.meta`, `.prefab`, `.mat`, `.asset`, `.unity`.** Unity tự sinh `.meta`; prefab, material, ScriptableObject và scene được tạo qua script Editor (menu `Tools/DoAn2/Create TestArena`).
14. **Gameplay code không được tham chiếu trực tiếp `Keyboard`, `Mouse` hay thiết bị nhập liệu.** Chỉ các lớp Input Provider (ví dụ `KeyboardMouseInput`) và công cụ debug (`DebugCombatTools`) được phép, và công cụ debug phải ghi chú rõ đó là mã tạm.
15. **Không khẳng định mã biên dịch hoặc scene chạy được nếu chưa kiểm chứng.** Nếu agent không mở được Unity thì phải nói rõ phần nào chưa kiểm chứng.
16. Menu `Tools/DoAn2/Create TestArena` phải luôn an toàn khi chạy lại nhiều lần: tái sử dụng asset đã có, không tạo bản trùng lặp.
17. Nếu công cụ review `ponytail` có sẵn trong phiên làm việc, chạy `/ponytail-review` trên các thay đổi trước khi báo cáo; nếu không có thì nói rõ và tiếp tục.

### 0.3. Quy trình làm việc

1. Người dùng giao một milestone hoặc bước cụ thể bằng prompt.
2. Agent kiểm tra repo, tóm tắt kế hoạch, triển khai đúng phạm vi và báo cáo.
3. Người dùng mở Unity, chạy `Tools/DoAn2/Create TestArena`, nhấn Play và kiểm thử theo điều kiện hoàn thành.
4. Nếu đạt, người dùng tự `git add -A`, commit và push. Nếu không đạt, báo lỗi để sửa trước khi sang bước tiếp theo.

---

## 1. Tổng quan sản phẩm

### 1.1. Ý tưởng cốt lõi

[CONFIRMED] Đây là game sinh tồn theo từng đợt quái vật, thuộc hướng **First-person Survivors-like / Roguelite**. Người chơi chiến đấu với số lượng lớn kẻ địch, tiêu diệt chúng để nhận EXP, lên cấp và chọn một trong ba nâng cấp. Độ khó tăng dần và Boss xuất hiện sau một số đợt nhất định.

Điểm nhận diện của game là cơ chế điều khiển hai tay:

- **Tay trái:** sử dụng Grappling Hook để hỗ trợ di chuyển và né tránh.
- **Tay phải:** sử dụng Energy Hand để chiến đấu và kích hoạt kỹ năng.

[LATER] Game sẽ tích hợp AI nhận diện cử chỉ tay qua webcam để điều khiển. Trong giai đoạn phát triển gameplay, bàn phím và chuột được dùng để kiểm thử.

### 1.2. Thể loại và góc nhìn

- Thể loại: First-person Survivors-like / Roguelite. **[CONFIRMED]**
- Góc nhìn: First-person, camera quan sát qua mắt nhân vật. **[CONFIRMED]**
- Không gian: môi trường game 3D. **[CONFIRMED]**
- Chế độ chơi: một người chơi là định hướng ban đầu. **[PROVISIONAL]**
- Nền tảng mục tiêu: PC (Windows) là định hướng ban đầu. **[PROVISIONAL]**

### 1.3. Định hướng hình ảnh và thế giới

- Phong cách: 3D Pixel Art / retro low-resolution. **[CONFIRMED]**
- Người chơi nhìn thấy hai bàn tay hoặc thiết bị trên tay ở tiền cảnh. **[CONFIRMED]**
- Quái vật xuất hiện trực tiếp trong không gian 3D trước mặt người chơi. **[CONFIRMED]**
- Chủ đề hình ảnh: công nghệ kết hợp ma thuật (Technomagic). **[CONFIRMED]**
- Định hướng thế giới: nền văn minh ma thuật cổ đại đã biến mất một cách bí ẩn. **[CONFIRMED]**
- Cách đạt phong cách pixel: render game ở độ phân giải nội bộ thấp rồi phóng lên màn hình bằng lấy mẫu điểm (point filtering). **[CONFIRMED]** Độ phân giải nội bộ: **640×360** **[DONE - PROVISIONAL]** (phím P/O vẫn chuyển qua lại giữa 320×180, 480×270, 640×360 để kiểm thử).
- Hướng nghệ thuật: tàn tích đá cổ đại với các chữ rune phát sáng màu cyan. Môi trường dùng đá/cát giảm bão hòa; kẻ địch và năng lượng có độ bão hòa cao. **[PROVISIONAL]**
- Quy tắc màu: cyan = phe người chơi (năng lượng, EXP, grapple); cam/đỏ = nguy hiểm (kẻ địch, sát thương). **[PROVISIONAL]**
- Bảng màu (16 màu): bóng/viền `#14161C` `#2A2E38`; đá `#4A5060` `#727889` `#A3A8B5`; đất/cát `#6B5A4A` `#A8916F` `#D9C9A3`; năng lượng cyan `#0E5A66` `#1FA7A8` `#4FE3D5` `#C8FFF4`; nguy hiểm `#8C2F39` `#E8553A` `#FFB03B`; chữ/UI `#F2F4F8`. Tối đa 3 sắc độ cho mỗi vật liệu, không dùng gradient. **[PROVISIONAL]**
- Tạo hình kẻ địch: các cỗ máy/golem đá cổ đại dạng khối với lõi hổ phách phát sáng. Thiết kế quái vật cuối cùng vẫn **[TBD]**. **[PROVISIONAL]**
- Tạo hình hai tay: tay trái = găng tay đá-kim loại có bệ phóng móc và rãnh màu teal; tay phải = găng tay tối màu có các đường mạch cyan phát sáng. **[PROVISIONAL]**
- Nguồn tài nguyên (asset): MagicaVoxel cho quái vật, hai tay và vật thể (props); các gói CC0 (Kenney, Quaternius) chỉ dùng làm vật liệu lấp chỗ tạm thời, tô lại theo bảng màu và kiểm tra giấy phép. **[PROVISIONAL]**
- Phong cách HUD: tối giản, font pixel, bảng nền đá xám tối, viền pixel, điểm nhấn cyan; thanh máu đỏ-cam, thanh EXP cyan. **[PROVISIONAL]**
- Cốt truyện, nguyên nhân biến mất, nhân vật và lịch sử thế giới: **[TBD]**, chưa thuộc phạm vi triển khai hiện tại.

### 1.4. Các thành phần AI trong đồ án

Đây là đồ án có yêu cầu về AI. Ba thành phần được người dùng xác nhận muốn có:

1. **Nhận diện cử chỉ tay qua webcam** để điều khiển. **[CONFIRMED]** là sẽ làm; mapping cử chỉ và công nghệ cụ thể: **[TBD]** (xem mục 12).
2. **Nhận diện giọng nói/âm thanh** như một nguồn điều khiển bổ sung. **[CONFIRMED]** là muốn có; chi tiết: **[TBD]** (xem mục 12.4).
3. **Học tăng cường (RL) cho Boss AI** bằng Unity ML-Agents. **[CONFIRMED]** hướng này; chi tiết: **[TBD]** (xem mục 10).

---

## 2. Các trụ cột thiết kế (Game Pillars)

1. **Sinh tồn trong góc nhìn thứ nhất:** người chơi phải phản ứng với nhiều kẻ địch xuất hiện từ các hướng khác nhau.
2. **Di chuyển có tính kỹ thuật:** Grappling Hook là công cụ di chuyển quan trọng, không chỉ là hiệu ứng trang trí.
3. **Chiến đấu bằng Energy Hand:** tay phải đảm nhiệm hệ thống tấn công và kỹ năng. Nội dung kỹ năng do người dùng tự thiết kế.
4. **Tiến triển trong một lượt chơi:** tiêu diệt kẻ địch, nhận EXP, lên cấp và chọn nâng cấp.
5. **Khả năng mở rộng điều khiển:** gameplay phải tách biệt khỏi thiết bị nhập liệu để chuyển từ bàn phím/chuột sang cử chỉ tay và giọng nói.

---

## 3. Vòng lặp gameplay chính (Core Gameplay Loop)

Vòng lặp dự kiến:

1. Người chơi bước vào khu vực chiến đấu.
2. Quái vật xuất hiện theo từng đợt hoặc theo nhịp sinh quái được thiết kế.
3. Quái vật tìm cách tiếp cận và tấn công người chơi.
4. Người chơi dùng Grappling Hook ở tay trái để thay đổi vị trí, né tránh hoặc thoát khỏi vòng vây.
5. Người chơi dùng Energy Hand ở tay phải để chiến đấu.
6. Kẻ địch bị tiêu diệt sẽ cung cấp EXP.
7. Người chơi thu thập đủ EXP để lên cấp.
8. Khi lên cấp, người chơi chọn 1 trong 3 nâng cấp.
9. Trận đấu tiếp tục với áp lực và độ khó tăng dần.
10. Sau một số đợt, Boss xuất hiện.
11. Người chơi đánh bại Boss hoặc bị đánh bại. Điều kiện chiến thắng/kết thúc lượt chơi chi tiết: **[TBD]**.

Lưu ý: đây là vòng lặp ở mức tổng quan. Số lượng quái, thời gian mỗi đợt, số đợt, chỉ số và điều kiện kết thúc chưa được chốt. Các bước 1–9 đã chạy được ở mức prototype với dữ liệu thử nghiệm.

---

## 4. Người chơi và hệ thống góc nhìn

### 4.1. Camera

- Camera đặt tại vị trí mắt nhân vật và dùng góc nhìn thứ nhất. **[CONFIRMED]**
- Người chơi xoay góc nhìn bằng chuột; góc nhìn dọc bị kẹp trong khoảng [-85°, 85°]. **[DONE – PROVISIONAL]**
- Độ nhạy chuột (hiện 0.1), FOV và hiệu ứng camera: **[TBD]**.
- Camera không được chuyển sang top-down hoặc third-person.
- Khi game bị dừng (`Time.timeScale == 0`, ví dụ lúc chọn nâng cấp) camera không xoay.

### 4.2. Di chuyển cơ bản

Để kiểm thử trước khi tích hợp AI, dùng bàn phím và chuột:

- WASD: di chuyển trên mặt phẳng, chuẩn hóa để đi chéo không nhanh hơn. **[DONE – PROVISIONAL]**
- Mouse: xoay camera. **[DONE – PROVISIONAL]**
- Space: nhảy, chỉ nhảy khi đang đứng trên mặt đất. **[DONE – PROVISIONAL]** (chuyển từ [TBD] sang provisional vì cần thiết cho cảm giác di chuyển và Grapple).
- Chạy nhanh, cúi người: **[TBD]**, không tự triển khai như tính năng chính thức.

Giá trị khởi đầu (PROVISIONAL): moveSpeed 6, jumpHeight 1.2, gravity -20.

Các phím trên chỉ là phương thức kiểm thử tạm thời. Gameplay không được phụ thuộc trực tiếp vào WASD hay thiết bị chuột; mọi input đi qua `IInputProvider` (mục 12).

### 4.3. Hiển thị tay nhân vật

- Tay trái hiển thị thiết bị Grappling Hook.
- Tay phải hiển thị bàn tay năng lượng (Energy Hand).
- Mô hình tay/thiết bị là phần hiển thị góc nhìn thứ nhất, cần đồng bộ hợp lý với hành động nhưng không được che quá nhiều tầm nhìn.
- Model, animation, hiệu ứng và kích thước cụ thể: **[TBD]**. Hiện đã có hai bàn tay placeholder ở tiền cảnh (first-pass, **PROVISIONAL**) thông qua `HandsRig` để phục vụ kiểm thử góc nhìn thứ nhất; mô hình và animation thật sẽ thay thế sau.

---

## 5. Hệ thống di chuyển – Grappling Hook

### 5.1. Vai trò

[CONFIRMED] Tay trái sử dụng Grappling Hook làm cơ chế di chuyển đặc trưng.

[CONFIRMED] Lộ trình phát triển gồm hai giai đoạn:

- Giai đoạn đầu: **Grapple Pull** – phóng móc vào điểm bám và kéo nhân vật về phía đó. **[DONE]**
- Giai đoạn sau: **Grapple Swing** – phát triển thêm cơ chế đu dây, lấy đà và di chuyển theo quán tính. **[LATER]**

### 5.2. Grapple Pull – phạm vi MVP

Mục tiêu: tạo được một cơ chế phóng móc và kéo người chơi đến một điểm bám trong môi trường 3D.

Luồng hoạt động:

1. Người chơi hướng tâm ngắm vào một điểm có thể móc.
2. Người chơi kích hoạt Grappling Hook (hiện là phím Q, PROVISIONAL; hành động trừu tượng là `GrapplePressed`).
3. Hệ thống kiểm tra có điểm bám hợp lệ trong tầm hay không.
4. Nếu hợp lệ, móc kết nối với điểm bám và bắt đầu kéo nhân vật về phía đó.
5. Khi người chơi đến đủ gần điểm bám, quá trình kéo kết thúc và móc được thu hồi.
6. Người chơi sử dụng lại móc sau khi hết hồi chiêu.

### 5.3. Điểm bám (Grapple Anchor)

[PROVISIONAL] Chỉ những vị trí được đánh dấu bằng component `GrappleAnchor` mới có thể móc vào. Mỗi điểm bám có cờ cho phép/không cho phép móc và tùy chọn vị trí bám riêng.

Việc kiểm tra mục tiêu dùng SphereCast từ camera theo hướng nhìn; **vật thể đầu tiên bị trúng** phải là một `GrappleAnchor` hợp lệ. Nếu vật thể đầu tiên là tường hoặc bất cứ thứ gì khác, mục tiêu không hợp lệ (điểm bám sau tường không móc được).

Không mặc định cho phép móc vào mọi bề mặt, quái vật, viên EXP hoặc vật thể có thể di chuyển.

### 5.4. Trạng thái của Grappling Hook

Hệ thống được tổ chức theo các trạng thái: `Ready`, `SearchingTarget`, `Attached`, `Pulling`, `Cooldown`. Hiện nhánh `SearchingTarget` được xử lý đồng bộ trong một frame nên gần như không tồn tại lâu; giữ nguyên để khớp luồng thiết kế.

### 5.5. Quy tắc và giới hạn

- Nếu không tìm thấy điểm bám hợp lệ, không kéo nhân vật.
- Không được dịch chuyển tức thời người chơi đến điểm bám.
- Chuyển động kéo tôn trọng va chạm môi trường (dùng `CharacterController.Move`); không xuyên tường hoặc vật cản.
- Khi tới gần điểm bám, kết thúc lực kéo để tránh nhân vật dao động.
- Có cơ chế an toàn: kết thúc kéo nếu tiến trình bị kẹt hoặc quá thời gian tối đa.
- Bấm lại phím grapple khi đang kéo sẽ hủy móc. **[PROVISIONAL]** (cách hủy chính thức: **[TBD]**).
- Giá trị khởi đầu (PROVISIONAL): maxRange 25, aimRadius 0.3, pullSpeed 25, stopDistance 2, cooldownSeconds 1, stallTimeout 0.5, maxPullDuration 3.
- Quy tắc khi người chơi bị tấn công trong lúc kéo: **[TBD]**.

### 5.6. Grapple Swing – phạm vi tương lai

[LATER] Không triển khai trước Milestone 8.

Khi được phát triển, Grapple Swing sẽ bổ sung:

- Dây móc giữ kết nối với điểm bám trong khi người chơi di chuyển.
- Chuyển động đu theo quán tính và trọng lực.
- Khả năng lấy đà và chủ động thả móc.
- Khả năng móc liên tiếp vào các điểm bám khác nhau.

Không giả lập Grapple Swing bằng cách chỉ tăng tốc độ Grapple Pull. Đây là cơ chế vật lý/chuyển động riêng cần thiết kế và kiểm thử riêng.

---

## 6. Hệ thống chiến đấu – Energy Hand

### 6.1. Định hướng

[CONFIRMED] Tay phải là **Energy Hand**: bàn tay trực tiếp tạo ra hoặc điều khiển năng lượng để tấn công và sử dụng kỹ năng. Nhân vật không bị giới hạn vào một vũ khí cầm tay cố định.

### 6.2. Quyền quyết định thiết kế kỹ năng

[CONFIRMED] Người dùng sẽ tự thiết kế hệ thống kỹ năng và nội dung từng kỹ năng.

Do đó:

- Chưa xác định Basic Attack.
- Chưa xác định danh sách kỹ năng.
- Chưa xác định nguyên tố, hiệu ứng, sát thương, phạm vi, thời gian hồi chiêu hoặc cách ngắm.
- Agent không được tự tạo Fireball, Lightning, Ice, Beam, Projectile, Burst hoặc kỹ năng cụ thể khác làm nội dung chính thức.

### 6.3. Yêu cầu kiến trúc

Khi triển khai, tạo một hệ thống kỹ năng có thể mở rộng, tách khỏi Player Controller và Input System. Hệ thống cần hỗ trợ về mặt kiến trúc:

- Kích hoạt một kỹ năng thông qua một lệnh đầu vào trừu tượng.
- Kiểm tra kỹ năng có thể sử dụng hay không.
- Quản lý trạng thái đang thi triển và hồi chiêu nếu kỹ năng cần.
- Gửi yêu cầu gây sát thương hoặc tạo hiệu ứng thông qua các thành phần dùng chung (`Health`, `DamageInfo`).

### 6.4. Trạng thái hiện tại

`AbilitySystem` **chưa được xây**; chỉ làm khi người dùng yêu cầu (Milestone 6). Hiện nguồn sát thương duy nhất lên quái là công cụ debug `DebugCombatTools` (phím F, hitscan từ camera, sát thương thử nghiệm). Đây **không phải** kỹ năng và sẽ bị xóa hoặc thay thế sau này.

---

### 6.5. Đòn đánh cơ bản của Energy Hand: Energy Beam [PROVISIONAL, chosen by user]

- **Cơ chế:** Giữ chuột trái (`IInputProvider.PrimaryFireHeld`) để bắn tia năng lượng liên tục; thả ra để dừng. Không bắn khi `Time.timeScale <= 0`, người chơi đã chết hoặc đang chọn nâng cấp.
- **Thông số tạm thời (`Assets/Data/Abilities/EnergyBeam.asset` - `EnergyBeamData`):**
  - `damagePerTick`: `2.5` mỗi `tickInterval = 0.1s` (~25 DPS), đi qua `Health.TakeDamage(DamageInfo)`.
  - `range`: `12`, `sphereCastRadius`: `0.2` từ camera theo `camera.forward` (`QueryTriggerInteraction.Ignore`, bỏ qua collider của Player, dừng ở vật cản đầu tiên, không xuyên).
- **Kiến trúc:** `AbilitySystem` (đọc `IInputProvider`, điều khiển `IAbility` chính, phát `OnPrimaryStarted` / `OnPrimaryStopped`), `EnergyBeamAbility` (logic tia & tick sát thương), `EnergyBeamVisual` (dùng lại một `LineRenderer` từ `RightHandMuzzle` và một khối va chạm nhỏ theo bảng màu `#C8FFF4` / `#4FE3D5`).

---

## 7. Quái vật và hành vi AI

### 7.1. Định hướng chung

[CONFIRMED] Game có nhiều quái vật xuất hiện và truy đuổi người chơi. Số lượng và độ khó tăng dần theo tiến trình.

### 7.2. Enemy placeholder

[DONE – PROVISIONAL] `EnemyPlaceholder` là enemy dùng để kiểm thử hệ thống nền tảng, chưa phải thiết kế quái vật chính thức:

- Di chuyển về phía người chơi trên mặt phẳng (Rigidbody, di chuyển trong FixedUpdate), dừng ở khoảng cách `stopDistance`.
- Có `Health` và bị tiêu diệt bởi hệ thống sát thương; bị hủy khi chết.
- Gây sát thương khi tiếp xúc theo nhịp (kiểm tra khoảng cách), dừng tấn công khi người chơi đã chết.
- Có thể nhận hệ số tăng áp lực (máu, sát thương, tốc độ) từ hệ thống wave thông qua `ApplyScaling`.
- Rơi một viên EXP khi chết (`EnemyExpDrop`).
- Không phải mục tiêu của Grappling Hook.
- Giá trị khởi đầu (PROVISIONAL): enemyMaxHealth 30, moveSpeed 3, stopDistance 1.2, contactDamage 5, attackRange 1.6, attackInterval 1.

`TargetDummy` là vật đứng yên có `Health`, nháy màu khi trúng sát thương; không rơi EXP.

### 7.3. Nội dung chưa quyết định

- Chủng loại, ngoại hình và tên quái vật: **[TBD]**.
- Tốc độ, máu, sát thương và khả năng đặc biệt chính thức: **[TBD]**.
- Quái vật đánh cận chiến, đánh xa, bay, chia tách hoặc hỗ trợ nhau: **[TBD]**.
- Thuật toán di chuyển/AI cụ thể cho quái chính thức (hiện chỉ di chuyển trực tiếp về phía người chơi): **[TBD]**. Chưa dùng NavMesh.

---

## 8. Waves và độ khó

### 8.1. Waves

[CONFIRMED] Quái vật xuất hiện theo các đợt hoặc nhịp tăng dần. Sau một số đợt nhất định sẽ xuất hiện Boss.

### 8.2. Độ khó tăng dần

Các yếu tố có thể được dùng để tăng độ khó, nhưng chưa chốt yếu tố nào sẽ áp dụng:

- Số lượng quái vật.
- Tần suất sinh quái.
- Máu và sát thương của quái vật.
- Tốc độ hoặc thành phần đội hình quái vật.
- Sự xuất hiện của enemy đặc biệt.

Tất cả thông số phải có thể cấu hình. Không tự đặt đường cong độ khó cuối cùng.

### 8.3. Bộ quản lý Wave

[DONE] `WaveManager` đọc dữ liệu từ `WaveConfig` (ScriptableObject) thay vì chứa thông số trong mã nguồn.

- `WaveConfig` chứa danh sách `WaveDefinition`. Mỗi wave có: tên, danh sách `SpawnGroup` (prefab enemy, số lượng, độ trễ bắt đầu, khoảng cách giữa các lần sinh), thời gian nghỉ sau wave, và hệ số tăng áp lực (máu, sát thương, tốc độ).
- Trạng thái: `Idle`, `Active`, `Intermission`, `Finished`.
- Một wave kết thúc khi mọi nhóm đã sinh xong và mọi enemy của wave đã chết.
- Có sự kiện: `OnWaveStarted`, `OnWaveCleared`, `OnIntermissionStarted`, `OnAllWavesFinished`.
- Timer dùng thời gian co giãn nên dừng khi game dừng.
- Giới hạn số enemy sống cùng lúc (`maxAliveEnemies`) để bảo vệ hiệu năng.
- Vị trí sinh: vòng quanh người chơi, kiểm tra mặt đất và va chạm, không sinh trong vật cản.
- Sau wave cuối: trạng thái `Finished` và sự kiện; **chưa có** Boss, điều kiện thắng hay màn hình kết thúc (**[TBD]**).
- Khi người chơi chết: ngừng sinh enemy mới (hành vi khi người chơi chết là **[TBD]**).
- Dữ liệu thử nghiệm: `TestWaveConfig` với 5 wave (số lượng 5, 8, 12, 16, 20; hệ số máu 1.0 đến 1.6; nghỉ 5 giây). Đây là giá trị TEST, **không phải** đường cong độ khó chính thức.

---

## 9. EXP, Level và Upgrade

### 9.1. EXP

[CONFIRMED] Tiêu diệt quái vật giúp người chơi nhận EXP.

[DONE – PROVISIONAL] EXP được biểu diễn bằng viên `ExpOrb` rơi tại vị trí quái chết. Viên EXP bay về phía người chơi khi ở trong `magnetRange` và được nhặt khi trong `pickupRange`; tự biến mất sau `orbLifetime`. Giá trị khởi đầu: enemyExpReward 10, magnetRange 5, magnetSpeed 10, pickupRange 1.2, orbLifetime 30. Cách rơi và khoảng cách hút cuối cùng cần kiểm thử thêm.

### 9.2. Level

[CONFIRMED] Khi tích lũy đủ EXP, người chơi lên cấp.

- Công thức EXP cần thiết: **[TBD]**. Công thức tạm thời: `expToNext = baseExpToLevel + (level - 1) * expIncrementPerLevel` với baseExpToLevel 20 và expIncrementPerLevel 10. **[PROVISIONAL]**
- Cấp tối đa: **[TBD]** (hiện không có giới hạn).
- Lên cấp có dừng thời gian game hay không: **[TBD]**. Hiện đặt `pauseOnLevelUp = true`. **[PROVISIONAL]**
- Nếu một lần nhận EXP gây nhiều lần lên cấp, các lựa chọn nâng cấp xuất hiện lần lượt từng cái.

### 9.3. Lựa chọn nâng cấp

[CONFIRMED] Mỗi lần lên cấp, người chơi được cung cấp 3 lựa chọn và chọn 1.

[CONFIRMED] Nội dung nâng cấp do người dùng quyết định sau. Agent không được tự thiết kế danh sách nâng cấp chính thức.

[DONE] Khung kỹ thuật:

- `UpgradeData` (ScriptableObject): id, tên hiển thị, mô tả, loại hiệu ứng, giá trị.
- Loại hiệu ứng chỉ dùng để thử nghiệm: `AddMaxHealth`, `MultiplyMoveSpeed`, `LogOnly`.
- `UpgradeSystem` chọn tối đa 3 lựa chọn khác nhau từ một danh sách, hiển thị bảng chọn (OnGUI, placeholder), áp dụng lựa chọn và ghi nhận số lần mỗi nâng cấp đã được chọn.
- Chọn bằng hành động trừu tượng `UpgradeChoice` (0 = không, 1 đến 3 = lựa chọn), hiện gắn với phím 1, 2, 3.
- 4 nâng cấp thử nghiệm đặt tên rõ ràng là TEST (`TEST Upgrade A` đến `D`). Chúng không phải nội dung chính thức.

Quy tắc tránh trùng lựa chọn giữa các lần lên cấp, trọng số xuất hiện, độ hiếm và nâng cấp tiến hóa: **[TBD]**.

---

## 10. Boss

[CONFIRMED] Boss xuất hiện sau một số waves nhất định và mạnh hơn quái vật thông thường.

[CONFIRMED] Hướng RL: **Boss AI được huấn luyện bằng học tăng cường (Unity ML-Agents)**, một agent duy nhất học cách né và tấn công người chơi. Lý do chọn hướng này: một agent duy nhất không ảnh hưởng hiệu năng khi có nhiều quái, dễ nhìn thấy kết quả và dễ trình bày khi bảo vệ đồ án.

Các chi tiết sau vẫn **[TBD]**:

- Số wave trước khi Boss xuất hiện.
- Số lượng Boss trong một lượt chơi.
- Kích thước, ngoại hình và chủ đề Boss.
- Bộ chiêu thức, giai đoạn chiến đấu và cách báo hiệu đòn đánh.
- Thiết kế môi trường huấn luyện, không gian quan sát (observation), hành động (action) và hàm thưởng (reward) của agent RL.
- Phần thưởng khi đánh bại Boss.
- Điều kiện kết thúc lượt chơi sau Boss.

Yêu cầu kiến trúc cho RL:

- Môi trường huấn luyện tách khỏi gameplay chính (scene hoặc chế độ riêng).
- Huấn luyện chạy được trên CPU; lưu checkpoint thường xuyên.
- Model đã huấn luyện được nhúng vào game để chạy suy luận trong lúc chơi.

Không tạo Boss hoàn chỉnh trước khi có thiết kế riêng của người dùng.

---

## 11. HUD và phản hồi cho người chơi

Vì game là góc nhìn thứ nhất và có thể có kẻ địch từ ngoài tầm nhìn, HUD cần được thiết kế để người chơi nhận biết trạng thái và nguy hiểm mà không che khuất cảnh vật.

Các thành phần dự kiến:

- Máu người chơi.
- EXP và cấp độ.
- Trạng thái Grappling Hook (sẵn sàng, đang kéo, hồi chiêu).
- Thông tin wave hoặc thời gian sinh tồn.
- Thông báo lên cấp và giao diện chọn 1 trong 3 nâng cấp.
- Cảnh báo hướng nguy hiểm hoặc Boss nếu cần.

Danh sách và cách trình bày cuối cùng: **[TBD]**.

Hiện đã có HUD uGUI first-pass (**PROVISIONAL**) thông qua `HudController`, hiển thị: máu người chơi, EXP và cấp độ, thông tin wave, trạng thái Grappling Hook, tâm ngắm (crosshair, **PROVISIONAL**), và bảng chọn 1 trong 3 nâng cấp khi lên cấp. Các bảng OnGUI debug vẫn được giữ lại và có thể bật/tắt bằng phím F3.

*Ghi chú kỹ thuật (chỉ phục vụ hiển thị, không thay đổi gameplay):* `GrappleSystem` mở thêm các thuộc tính read-only `State`, `CooldownRemaining`, `CooldownDuration`; `Health` có event `OnHealthChanged`; `UpgradeSystem` có `CurrentChoices` và event `OnChoicesChanged`.

---

## 12. Nhận diện cử chỉ tay, giọng nói và kiến trúc Input

### 12.1. Định hướng

[CONFIRMED] Game sẽ tích hợp AI nhận diện cử chỉ tay qua webcam. Mapping cử chỉ cụ thể chưa chốt.

### 12.2. Nguyên tắc kiến trúc quan trọng

Không viết logic gameplay trực tiếp bên trong phần đọc webcam, micro hay nhận diện.

Chia thành hai lớp:

1. **Input Provider:** cung cấp dữ liệu đầu vào từ bàn phím/chuột, từ hệ thống nhận diện tay hoặc từ giọng nói.
2. **Gameplay Controller:** nhận các hành động trừu tượng và thực hiện di chuyển, Grappling Hook, kỹ năng hoặc chọn nâng cấp.

Giao diện hiện tại `IInputProvider` (đã triển khai):

- `Vector2 Move`: hướng di chuyển.
- `Vector2 Look`: độ dịch chuyển hướng nhìn trong frame.
- `bool JumpPressed`: nhảy, chỉ true ở frame bắt đầu.
- `bool GrapplePressed`: yêu cầu sử dụng hoặc hủy móc, chỉ true ở frame bắt đầu.
- `int UpgradeChoice`: 0 = không, 1 đến 3 = lựa chọn nâng cấp, chỉ khác 0 ở frame được bấm.

Hành động `UseSkill` (kích hoạt kỹ năng hoặc slot kỹ năng) sẽ được thêm khi triển khai hệ thống kỹ năng.

Lưu ý kỹ thuật: các lớp gameplay hiện lấy provider bằng `GetComponent<IInputProvider>()` trên Player, nên khi có nhiều nguồn (bàn phím + cử chỉ + giọng nói) cần một lớp ghép (composite provider) để kết hợp chúng, thay vì gắn nhiều provider rời trên cùng một đối tượng.

### 12.3. Cử chỉ tay – kế hoạch

Phát triển theo giai đoạn:

- Đã xong: dùng bàn phím và chuột để kiểm thử gameplay.
- Tiếp theo (Milestone 7): xây hệ thống nhận diện tay độc lập, thử riêng trước.
- Cuối cùng: kết nối kết quả nhận diện với Input Provider của game.

Hướng kỹ thuật dự kiến **[PROVISIONAL]**: tiến trình Python (MediaPipe Hands) đọc webcam, phân loại cử chỉ và gửi **chỉ các hành động trừu tượng** sang Unity qua UDP (không gửi hình ảnh). Unity có một provider đọc UDP. Máy phát triển không có card đồ họa rời nên cần kiểm tra độ trễ và mức tải CPU.

Danh sách cử chỉ, mapping tay trái/tay phải và danh sách hành động bằng cử chỉ: **[TBD]**. Các ý tưởng đang cân nhắc (chưa chốt, chỉ để tham khảo): chụm ngón cái và ngón trỏ ở tay trái cho Grapple; cử chỉ nắm/xòe tay phải cho tấn công cơ bản; giơ 1, 2, 3 ngón để chọn nâng cấp; di chuyển và nhìn vẫn dùng bàn phím và chuột.

### 12.4. Giọng nói

[CONFIRMED] Muốn có nhận diện giọng nói/âm thanh. Chi tiết **[TBD]**:

- Vai trò: định hướng ban đầu là cho các hành động không cần phản xạ nhanh (chọn nâng cấp, đổi chế độ, kích hoạt chiêu lớn), vì độ trễ nhận diện giọng nói cao hơn phím bấm. **[PROVISIONAL]**
- Phương pháp: nhận diện từ khóa ngắn, không cần huấn luyện model riêng. Thư viện cụ thể (ví dụ Vosk hoặc `KeywordRecognizer` của Windows) và việc dùng tiếng Việt hay tiếng Anh: **[TBD]**.
- Danh sách từ khóa và hành động tương ứng: **[TBD]**.
- Giọng nói cũng chỉ phát ra hành động trừu tượng qua Input Provider.

---

## 13. Yêu cầu kỹ thuật và cấu trúc hệ thống

### 13.1. Engine và ngôn ngữ

**[CONFIRMED]** Unity 6 (bản 6000.6.12f1) + C#, Universal Render Pipeline (URP), package Input System. Không dùng engine khác.

Dự án nằm ở thư mục `Game/` trong repo. Không thêm package mới (ví dụ AI Navigation, UI Toolkit mở rộng) nếu người dùng chưa cho phép; ngoại lệ dự kiến: Unity ML-Agents cho Boss AI, chỉ thêm khi làm Milestone 6.

### 13.2. Cấu trúc repo và các module

```
DoAn2/
  Docs/    GDD_Codex_v0.2.md
  Game/    Dự án Unity
  AI/      Nhận diện cử chỉ, giọng nói, huấn luyện RL (Python, sau này)
  README.md
```

Các module đã có (đường dẫn dưới `Game/Assets/`; agent phải kiểm tra repo vì vị trí có thể khác chút):

| Nhóm | Thành phần chính | Trạng thái |
|---|---|---|
| Scripts/Input | `IInputProvider`, `KeyboardMouseInput` | DONE |
| Scripts/Player | `PlayerMovement` (CharacterController), `CameraController` | DONE |
| Scripts/Grapple | `GrappleAnchor`, `GrappleSystem` | DONE (Pull) |
| Scripts/Combat | `DamageInfo`, `Health`, `TargetDummy` | DONE |
| Scripts/Enemy | `EnemyController`, `EnemyExpDrop` | DONE (placeholder) |
| Scripts/Progression | `ExperienceSystem`, `LevelSystem`, `UpgradeData`, `UpgradeSystem`, `ExpOrb` | DONE (dữ liệu TEST) |
| Scripts/Waves | `WaveConfig`, `WaveManager` | DONE |
| Scripts/Debug | `DebugCombatTools` (mã debug tạm) | DONE (tạm thời) |
| Editor | `CreateTestArena` (menu `Tools/DoAn2/Create TestArena`) | DONE |
| Data | `Upgrades/` (4 asset TEST), `Waves/TestWaveConfig.asset` | DONE (TEST) |
| Prefabs, Materials | `EnemyPlaceholder`, `ExpOrb` và các material | DONE (placeholder) |
| AbilitySystem | Hệ thống kỹ năng Energy Hand | DONE (first slice) |
| Scripts/Rendering | `PixelRenderController` (gồm `DisplayCamera`, `HandsRig`) | DONE (PROVISIONAL) |
| Scripts/Visual + Editor + Models/Prefabs/Visuals | Pipeline voxel (`VoxelPalette` material, Editor builder, model/prefab) | DONE (PROVISIONAL) |
| Scripts/UI | `HudController`, uGUI HUD, bảng chọn nâng cấp | DONE (PROVISIONAL) |

Phím kiểm thử hiện có (PROVISIONAL, chỉ để thử): WASD di chuyển, chuột nhìn, Space nhảy, Q grapple, F gây sát thương debug theo hướng nhìn, H tự gây sát thương, T sinh một enemy, G cộng EXP, N bỏ qua đoạn nghỉ giữa wave, K giết enemy của wave đang chạy, 1/2/3 chọn nâng cấp, P bật/tắt render pixel, O đổi độ phân giải (320×180, 480×270, 640×360; mặc định 640×360), J bật/tắt hiển thị tay, F3 bật/tắt bảng debug OnGUI.

### 13.3. Hiệu năng và khả năng mở rộng

Game hướng tới tình huống có nhiều enemy cùng hoạt động. Máy phát triển chính chỉ có GPU tích hợp, nên hiệu năng nhẹ là ưu tiên thật sự. Cần kiểm thử hiệu năng khi số lượng thực tế được xác định, và cân nhắc:

- Object pooling cho enemy, EXP và projectile nếu có (hiện chưa dùng; việc sinh đối tượng đi qua một hàm duy nhất để thay thế dễ dàng).
- Giảm các phép tính AI không cần thiết mỗi frame; không gọi `Find*` mỗi frame.
- Tách dữ liệu cấu hình khỏi logic xử lý.
- Tránh tạo/xóa quá nhiều object liên tục trong gameplay.
- Render ở độ phân giải thấp giúp giảm tải GPU.

Không tối ưu quá sớm khi chưa có số liệu; trước tiên cần prototype đúng chức năng.

---

## 14. Phạm vi phát triển theo milestone

Không triển khai toàn bộ game cùng lúc. Mỗi milestone phải chạy và kiểm thử được trước khi chuyển sang milestone tiếp theo.

### Milestone 0 – Chốt nền tảng dự án [DONE]
Unity 6 + C#, repo Git trên GitHub, scene kiểm thử `TestArena`.

### Milestone 1 – First-person Controller [DONE]
Camera góc nhìn thứ nhất, WASD, chuột, nhảy, va chạm cơ bản, kiến trúc `IInputProvider`.

### Milestone 2 – Grapple Pull [DONE]
Điểm bám, kiểm tra hợp lệ (đối tượng đầu tiên bị trúng), phóng móc và hiển thị dây, kéo bằng `CharacterController.Move`, kết thúc gần điểm bám, hồi chiêu, hủy móc, xử lý không có điểm bám. Chưa có Grapple Swing.

### Milestone 3 – Khung chiến đấu và enemy thử nghiệm [DONE]
`Health`/`DamageInfo` dùng chung, `EnemyPlaceholder`, `TargetDummy`, công cụ sát thương debug.

### Milestone 4 – EXP và Level-up framework [DONE]
Enemy rơi EXP, nhận EXP, công thức lên cấp tạm thời, bảng chọn 1 trong 3 nâng cấp TEST, áp dụng nâng cấp, tạm dừng game khi chọn.

### Milestone 5 – Wave system [DONE]
Wave theo dữ liệu cấu hình, theo dõi trạng thái, tăng áp lực bằng hệ số, đoạn nghỉ giữa wave, giới hạn số enemy sống.

### Milestone 6 – Combat content và Boss [TBD]
Chỉ triển khai sau khi người dùng cung cấp thiết kế kỹ năng, quái vật và Boss cụ thể. Gồm `AbilitySystem`, nội dung kỹ năng Energy Hand, quái vật chính thức, Boss.

**6b – Boss AI bằng RL [PROVISIONAL]:** thêm Unity ML-Agents, môi trường huấn luyện riêng, huấn luyện một agent Boss. Chỉ làm sau khi có thiết kế Boss. Chi tiết [TBD] (mục 10).

### Milestone 7 – AI nhận diện cử chỉ tay [PLANNED, làm sau phần hình ảnh]
- 7a: chương trình Python độc lập (`AI/`) đọc webcam, nhận dạng cử chỉ, hiển thị kết quả và đo độ trễ, chưa liên quan Unity.
- 7b: gửi hành động trừu tượng sang Unity qua UDP.
- 7c: provider trong Unity đọc UDP, lớp ghép với bàn phím/chuột.
- 7d: kiểm thử độ trễ, độ ổn định và tình huống nhận nhầm.

Cần người dùng chốt danh sách cử chỉ và mapping trước khi triển khai (mục 12.3).

**7e – Giọng nói [PROVISIONAL]:** nguồn input bổ sung cho các hành động không cần phản xạ nhanh (mục 12.4). Làm sau 7d.

### Milestone 8 – Grapple Swing và hoàn thiện [LATER]
- Mở rộng Grapple Pull thành Grapple Swing.
- Kiểm thử vật lý, va chạm và điều khiển.
- Hoàn thiện hình ảnh, âm thanh, HUD, cân bằng và tối ưu.

---

## 14B. Lộ trình hình ảnh (Visual Track)

Người dùng chọn làm hình ảnh **trước** nhận diện cử chỉ tay. Các bước dưới đây độc lập với các milestone gameplay, mỗi bước phải chạy và kiểm thử được trước khi sang bước tiếp.

| Bước | Nội dung | Ai làm | Trạng thái |
|---|---|---|---|
| **V1** | Render game ở độ phân giải thấp rồi phóng to bằng point filtering; độ phân giải cấu hình được; phím P bật/tắt, phím O đổi giữa 320×180, 480×270, 640×360; giữ đúng tỉ lệ khung hình | Agent | DONE |
| **V2** | Chốt hướng nghệ thuật: bảng màu, hình dáng quái, kiểu tay, phong cách giao diện, nguồn tài nguyên (tự làm voxel/Blender hay dùng asset có sẵn) | Người dùng quyết định | DONE (PROVISIONAL) |
| **V3** | Hai bàn tay ở tiền cảnh (tay trái là thiết bị móc, tay phải là Energy Hand), khung có thể thay mô hình, không che quá nhiều tầm nhìn | Agent | DONE (PROVISIONAL) |
| **V4** | Thay các khối hình placeholder (quái, EXP, dummy, môi trường) bằng mô hình thật | Người dùng chuẩn bị asset, agent gắn vào | DONE (PROVISIONAL) |
| **V5** | HUD thật bằng Unity UI và font pixel (máu, EXP, cấp, trạng thái grapple, wave); thay các bảng OnGUI tạm | Agent, phong cách do người dùng chọn | DONE (PROVISIONAL) |

Ghi chú V4: Các model voxel ở V4 được sinh tự động từ dữ liệu text (ký tự bảng màu) qua menu Editor `Tools/DoAn2/Build Voxel Models`; có thể thay thế sau bằng model làm tay. `TargetDummy` và các khối môi trường hiện vẫn là primitive đơn giản.

Quy tắc cho các bước hình ảnh:

- Không thay đổi gameplay khi làm hình ảnh.
- Mọi thay đổi hình ảnh không được phá việc bắn raycast (grapple, hitscan debug) hay logic dựa trên hướng camera.
- Không chọn hộ người dùng bảng màu, hình dáng quái hay mô hình tay; chỉ dùng placeholder cho đến khi V2 được chốt.
- Hiệu năng trên GPU tích hợp phải được giữ nhẹ.

---

## 15. Các quyết định còn cần chốt

Trạng thái sau các milestone đã làm:

1. **Engine:** ĐÃ CHỐT, Unity 6 + C# + URP.
2. **Movement:** WASD, chuột, nhảy đã có (PROVISIONAL). Chạy nhanh, cúi người: còn mở.
3. **Grapple Pull:** đã có giá trị thử nghiệm cho tầm móc, tốc độ kéo, hồi chiêu, hủy móc, bề mặt móc (chỉ `GrappleAnchor`). Giá trị chính thức: còn mở.
4. **Combat:** cách tấn công cơ bản, cơ chế ngắm, danh sách và thiết kế kỹ năng Energy Hand: còn mở.
5. **Enemy:** loại quái, hành vi, chỉ số và cách tấn công chính thức: còn mở.
6. **Waves:** thời lượng, số lượng, nhịp sinh quái và quy tắc tăng độ khó chính thức: còn mở (khung kỹ thuật đã có).
7. **Progression:** công thức EXP, cấp độ, danh sách nâng cấp và quy tắc chọn 3: còn mở (khung đã có, dữ liệu là TEST).
8. **Boss:** thời điểm xuất hiện, hành vi, điều kiện đánh bại: còn mở. Hướng RL bằng ML-Agents: ĐÃ CHỐT.
9. **Gesture control:** cử chỉ, mapping tay trái/tay phải, công nghệ: còn mở (dự kiến Python + MediaPipe, truyền qua UDP).
10. **Giọng nói:** muốn có (ĐÃ CHỐT); phương pháp, từ khóa, ngôn ngữ: còn mở.
11. **Run structure:** điều kiện thắng, thua, thời lượng, hành vi khi người chơi chết và tiến trình giữa các lượt chơi: còn mở.
12. **Hình ảnh:** độ phân giải nội bộ, bảng màu, hình dáng quái, mô hình tay, giao diện, nguồn tài nguyên: còn mở (mục 14B).

---

## 16. Chỉ dẫn mặc định dành cho agent khi bắt đầu một task

> Đọc toàn bộ `Docs/GDD_Codex_v0.2.md` và tuân thủ mục 0.2. Chưa triển khai toàn bộ game. Trước tiên, hãy kiểm tra repo hiện tại và tóm tắt kế hoạch (3–5 dòng). Chỉ triển khai milestone hoặc bước được người dùng giao, không phá các milestone đã hoàn thành, không tự quyết định các mục [TBD], không chạy `git commit` hoặc `git push`. Sau khi hoàn thành, báo cáo file đã tạo/sửa, cách chạy thử từng bước trong Unity, phần không thể tự kiểm chứng và phần còn thiếu.

**Bước tiếp theo được khuyến nghị:** Thiết kế đòn đánh cơ bản của Energy Hand (do người dùng quyết định), sau đó triển khai `AbilitySystem` (Milestone 6). Nhận diện cử chỉ tay (Milestone 7) làm sau.

---

## 17. Tóm tắt quyết định đã thống nhất

- Game thuộc hướng First-person Survivors-like / Roguelite.
- Môi trường 3D, phong cách 3D Pixel Art retro low-resolution.
- Engine: Unity 6 + C# + URP.
- Chủ đề hình ảnh Technomagic, lấy cảm hứng từ nền văn minh ma thuật cổ đại đã biến mất bí ẩn.
- Tay trái sử dụng Grappling Hook để di chuyển; lộ trình Grapple Pull trước (đã xong), Grapple Swing sau.
- Tay phải là Energy Hand để chiến đấu và sử dụng kỹ năng.
- Người dùng tự thiết kế nội dung và hệ thống kỹ năng; agent không tự ý điền kỹ năng, nâng cấp, quái hay Boss vào GDD.
- Quái vật xuất hiện theo wave, tiêu diệt quái vật để nhận EXP, lên cấp và chọn 1 trong 3 nâng cấp.
- Boss xuất hiện sau một số wave nhất định; Boss AI dùng học tăng cường (ML-Agents).
- AI trong đồ án gồm: nhận diện cử chỉ tay (webcam), nhận diện giọng nói, và RL cho Boss.
- Mọi input đi qua `IInputProvider`; trước mắt dùng bàn phím và chuột để kiểm thử gameplay.
- Milestone 0 đến 5 đã hoàn thành và kiểm thử; thứ tự tiếp theo là hình ảnh (V1 đến V5) rồi cử chỉ tay (Milestone 7).
- Bước V1 đã hoàn thành ở độ phân giải nội bộ 640×360 (PROVISIONAL; phím P/O vẫn chuyển 320×180, 480×270, 640×360 để kiểm thử).
- Hướng nghệ thuật V2 đã được chốt ở mức PROVISIONAL: tàn tích đá cổ đại với rune cyan, bảng màu 16 màu, quái golem đá lõi hổ phách, tay trái găng đá-kim loại có bệ phóng móc, tay phải găng tối có mạch cyan, nguồn MagicaVoxel (CC0 chỉ làm tạm), HUD pixel tối giản.
- Các bước V3–V5 đã hoàn thành ở mức first-pass (PROVISIONAL): tay tiền cảnh (`HandsRig`), model voxel sinh bằng code cho quái/EXP, và HUD uGUI (`HudController`).
- Thiết kế kỹ năng, quái vật, Boss, nội dung nâng cấp, cử chỉ, giọng nói, và các thông số cân bằng vẫn chưa chốt.
