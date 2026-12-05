# GAME DESIGN DOCUMENT (GDD) – CODEX READY v0.1

**Tên dự án:** Chưa đặt tên  
**Phiên bản:** 0.1 – Bản nền tảng gameplay  
**Ngày cập nhật:** 05/12/2026  
**Trạng thái:** Đang thiết kế; chưa phải đặc tả hoàn chỉnh để xây toàn bộ game.

---

## 0. Mục đích và quy tắc sử dụng tài liệu

Tài liệu này là nguồn tham chiếu chính cho người phát triển và Codex khi triển khai game. Mục tiêu là mô tả rõ những quyết định đã thống nhất, những hệ thống cần xây dựng và những chi tiết chưa được quyết định.

### 0.1. Quy ước trạng thái

- **[CONFIRMED]**: Người dùng đã xác nhận. Không tự ý thay đổi.
- **[PROVISIONAL]**: Đề xuất tạm thời để có thể làm prototype. Có thể thay đổi sau khi kiểm thử.
- **[TBD]**: Chưa quyết định. Codex không được tự sáng tác thành tính năng chính thức.
- **[LATER]**: Có định hướng nhưng chưa triển khai ở phiên bản đầu.

### 0.2. Quy tắc bắt buộc dành cho Codex

1. Đọc tài liệu này trước khi sửa hoặc tạo mã nguồn liên quan đến game.
2. Chỉ triển khai đúng phạm vi được yêu cầu trong từng task. Không tự xây toàn bộ game trong một lần.
3. Không tự quyết định nội dung đang đánh dấu **[TBD]**, đặc biệt là kỹ năng, cốt truyện, loại quái vật, thông số cân bằng và cách điều khiển bằng cử chỉ.
4. Nếu một chi tiết chưa được quyết định nhưng cần thiết cho prototype, hãy dùng giá trị cấu hình tạm thời, ghi rõ đó là giá trị thử nghiệm và không coi nó là thiết kế cuối cùng.
5. Không hard-code các thông số gameplay nếu có thể đưa chúng vào cấu hình để dễ điều chỉnh.
6. Giữ các hệ thống độc lập. Ví dụ: Grappling Hook không được phụ thuộc trực tiếp vào webcam hoặc MediaPipe.
7. Trước khi sửa nhiều file, hãy kiểm tra cấu trúc dự án hiện tại và tóm tắt kế hoạch ngắn gọn. Không ghi đè hoặc xóa mã nguồn đang có nếu chưa có lý do rõ ràng.
8. Sau mỗi task, nêu các file đã tạo/sửa, cách chạy thử, kết quả kiểm thử và phần còn thiếu.
9. Không tự thêm hệ thống ngoài phạm vi GDD chỉ vì cho rằng nó sẽ làm game hay hơn.
10. Ưu tiên prototype chạy được, dễ kiểm tra và dễ mở rộng hơn là tạo nhiều mã nguồn chưa thể kiểm chứng.

---

## 1. Tổng quan sản phẩm

### 1.1. Ý tưởng cốt lõi

[CONFIRMED] Đây là game sinh tồn theo từng đợt quái vật, thuộc hướng **First-person Survivors-like / Roguelite**. Người chơi chiến đấu với số lượng lớn kẻ địch, tiêu diệt chúng để nhận EXP, lên cấp và chọn một trong ba nâng cấp. Độ khó tăng dần và Boss xuất hiện sau một số đợt nhất định.

Điểm nhận diện của game là cơ chế điều khiển hai tay:

- **Tay trái:** sử dụng Grappling Hook để hỗ trợ di chuyển và né tránh.
- **Tay phải:** sử dụng Energy Hand để chiến đấu và kích hoạt kỹ năng.

[LATER] Game sẽ tích hợp AI nhận diện cử chỉ tay qua webcam để điều khiển. Trong giai đoạn phát triển gameplay ban đầu, có thể dùng bàn phím và chuột để kiểm thử.

### 1.2. Thể loại và góc nhìn

- Thể loại: First-person Survivors-like / Roguelite. **[CONFIRMED]**
- Góc nhìn: First-person, camera quan sát qua mắt nhân vật. **[CONFIRMED]**
- Không gian: môi trường game 3D. **[CONFIRMED]**
- Chế độ chơi: một người chơi là định hướng ban đầu. **[PROVISIONAL]**
- Nền tảng mục tiêu: PC là định hướng ban đầu. **[PROVISIONAL]**

### 1.3. Định hướng hình ảnh và thế giới

- Phong cách: 3D Pixel Art / retro low-resolution. **[CONFIRMED]**
- Người chơi nhìn thấy hai bàn tay hoặc thiết bị trên tay ở tiền cảnh. **[CONFIRMED]**
- Quái vật xuất hiện trực tiếp trong không gian 3D trước mặt người chơi. **[CONFIRMED]**
- Chủ đề hình ảnh: công nghệ kết hợp ma thuật (Technomagic). **[CONFIRMED]**
- Định hướng thế giới: nền văn minh ma thuật cổ đại đã biến mất một cách bí ẩn. **[CONFIRMED]**
- Cốt truyện, nguyên nhân biến mất, nhân vật và lịch sử thế giới: **[TBD]**, chưa thuộc phạm vi triển khai gameplay hiện tại.

---

## 2. Các trụ cột thiết kế (Game Pillars)

1. **Sinh tồn trong góc nhìn thứ nhất:** người chơi phải phản ứng với nhiều kẻ địch xuất hiện từ các hướng khác nhau.
2. **Di chuyển có tính kỹ thuật:** Grappling Hook là công cụ di chuyển quan trọng, không chỉ là hiệu ứng trang trí.
3. **Chiến đấu bằng Energy Hand:** tay phải đảm nhiệm hệ thống tấn công và kỹ năng. Nội dung kỹ năng do người dùng tự thiết kế.
4. **Tiến triển trong một lượt chơi:** tiêu diệt kẻ địch, nhận EXP, lên cấp và chọn nâng cấp.
5. **Khả năng mở rộng điều khiển:** gameplay phải tách biệt khỏi thiết bị nhập liệu để sau này có thể chuyển từ bàn phím/chuột sang nhận diện cử chỉ tay.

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

Lưu ý: đây là vòng lặp ở mức tổng quan. Số lượng quái, thời gian mỗi đợt, số đợt, chỉ số và điều kiện kết thúc chưa được chốt.

---

## 4. Người chơi và hệ thống góc nhìn

### 4.1. Camera

- Camera đặt tại vị trí mắt nhân vật và dùng góc nhìn thứ nhất. **[CONFIRMED]**
- Người chơi có thể xoay góc nhìn để quan sát môi trường. **[PROVISIONAL]**
- Độ nhạy chuột, FOV, giới hạn góc nhìn dọc và hiệu ứng camera: **[TBD]**.
- Camera không được chuyển sang top-down hoặc third-person.

### 4.2. Di chuyển cơ bản

Để kiểm thử trước khi tích hợp AI, đề xuất dùng bàn phím và chuột:

- WASD: di chuyển trên mặt phẳng.
- Mouse: xoay camera.
- Phím nhảy, chạy nhanh, cúi người: **[TBD]**, không tự triển khai như tính năng chính thức.

Các phím trên chỉ là phương thức kiểm thử tạm thời. Gameplay không được phụ thuộc trực tiếp vào phím WASD hoặc thiết bị chuột.

### 4.3. Hiển thị tay nhân vật

- Tay trái hiển thị thiết bị Grappling Hook.
- Tay phải hiển thị bàn tay năng lượng (Energy Hand).
- Mô hình tay/thiết bị là phần hiển thị góc nhìn thứ nhất, cần đồng bộ hợp lý với hành động nhưng không được che quá nhiều tầm nhìn.
- Model, animation, hiệu ứng và kích thước cụ thể: **[TBD]**.

---

## 5. Hệ thống di chuyển – Grappling Hook

### 5.1. Vai trò

[CONFIRMED] Tay trái sử dụng Grappling Hook làm cơ chế di chuyển đặc trưng.

[CONFIRMED] Lộ trình phát triển gồm hai giai đoạn:

- Giai đoạn đầu: **Grapple Pull** – phóng móc vào điểm bám và kéo nhân vật về phía điểm đó.
- Giai đoạn sau: **Grapple Swing** – phát triển thêm cơ chế đu dây, lấy đà và di chuyển theo quán tính.

### 5.2. Grapple Pull – phạm vi MVP

Mục tiêu: tạo được một cơ chế phóng móc và kéo người chơi đến một điểm bám trong môi trường 3D.

Luồng hoạt động đề xuất:

1. Người chơi hướng tâm ngắm vào một điểm có thể móc.
2. Người chơi kích hoạt Grappling Hook.
3. Hệ thống kiểm tra có điểm bám hợp lệ trong tầm hay không.
4. Nếu hợp lệ, móc kết nối với điểm bám và bắt đầu kéo nhân vật về phía đó.
5. Khi người chơi đến đủ gần điểm bám, quá trình kéo kết thúc và móc được thu hồi.
6. Người chơi có thể sử dụng lại móc theo điều kiện hồi chiêu sau này.

### 5.3. Điểm bám (Grapple Anchor)

[PROVISIONAL] Trong prototype đầu tiên, chỉ những vị trí được đánh dấu rõ ràng là `GrappleAnchor` mới có thể móc vào. Điều này giúp kiểm soát gameplay và kiểm thử dễ dàng.

Mỗi điểm bám có thể chứa:

- Vị trí bám.
- Trạng thái có cho phép móc hay không.
- Các thông số tùy chọn phục vụ hiệu ứng hoặc kiểm thử.

Không mặc định cho phép móc vào mọi bề mặt, quái vật hoặc vật thể có thể di chuyển.

### 5.4. Trạng thái của Grappling Hook

Hệ thống nên được tổ chức theo các trạng thái rõ ràng:

- `Ready`: có thể sử dụng.
- `SearchingTarget`: đang kiểm tra điểm bám.
- `Attached`: móc đã kết nối với điểm bám.
- `Pulling`: nhân vật đang được kéo.
- `Cooldown`: tạm thời chưa thể sử dụng lại.

Tên trạng thái có thể thay đổi theo engine, nhưng luồng trạng thái phải dễ đọc và kiểm thử.

### 5.5. Quy tắc và giới hạn

- Nếu không tìm thấy điểm bám hợp lệ, không kéo nhân vật.
- Không được dịch chuyển tức thời người chơi đến điểm bám.
- Chuyển động kéo phải tôn trọng va chạm môi trường; không xuyên tường hoặc vật cản.
- Khi tới gần điểm bám, kết thúc lực kéo để tránh nhân vật dao động vô hạn quanh điểm đích.
- Tầm móc, tốc độ kéo, bán kính kết thúc, thời gian hồi chiêu và cách hủy móc: **[TBD]**. Có thể dùng thông số cấu hình thử nghiệm, nhưng phải ghi rõ là provisional.
- Quy tắc khi người chơi bị tấn công trong lúc kéo: **[TBD]**.

### 5.6. Grapple Swing – phạm vi tương lai

[LATER] Không triển khai trong MVP Grapple Pull.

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

Do đó, ở phiên bản GDD này:

- Chưa xác định Basic Attack.
- Chưa xác định danh sách kỹ năng.
- Chưa xác định nguyên tố, hiệu ứng, sát thương, phạm vi, thời gian hồi chiêu hoặc cách ngắm.
- Codex không được tự tạo Fireball, Lightning, Ice, Beam, Projectile, Burst hoặc kỹ năng cụ thể khác làm nội dung chính thức.

### 6.3. Yêu cầu kiến trúc

Khi triển khai, nên tạo một hệ thống kỹ năng có thể mở rộng, tách khỏi Player Controller và Input System.

Hệ thống cần hỗ trợ về mặt kiến trúc:

- Kích hoạt một kỹ năng thông qua một lệnh đầu vào trừu tượng.
- Kiểm tra kỹ năng có thể sử dụng hay không.
- Quản lý trạng thái đang thi triển và hồi chiêu nếu kỹ năng cần.
- Gửi yêu cầu gây sát thương hoặc tạo hiệu ứng thông qua các thành phần dùng chung.

Chỉ xây khung kỹ thuật khi được yêu cầu. Không tạo kỹ năng giả làm nội dung cuối cùng. Có thể dùng một target dummy hoặc lệnh debug để kiểm tra luồng sát thương.

---

## 7. Quái vật và hành vi AI

### 7.1. Định hướng chung

[CONFIRMED] Game có nhiều quái vật xuất hiện và truy đuổi người chơi. Số lượng và độ khó tăng dần theo tiến trình.

### 7.2. Prototype quái vật đầu tiên

[PROVISIONAL] Để kiểm tra các hệ thống nền tảng, có thể tạo một enemy placeholder với hành vi tối thiểu:

- Có thể được phát hiện và tiêu diệt bởi hệ thống sát thương.
- Có thanh máu hoặc dữ liệu máu nội bộ để kiểm thử.
- Di chuyển về phía người chơi.
- Có thể gây sát thương khi tiếp xúc nếu hệ thống máu người chơi đã được triển khai.

Đây chỉ là enemy dùng để kiểm thử, chưa phải thiết kế quái vật chính thức.

### 7.3. Nội dung chưa quyết định

- Chủng loại, ngoại hình và tên quái vật: **[TBD]**.
- Tốc độ, máu, sát thương và khả năng đặc biệt: **[TBD]**.
- Quái vật đánh cận chiến, đánh xa, bay, chia tách hoặc hỗ trợ nhau: **[TBD]**.
- Cấu trúc điều khiển AI và thuật toán di chuyển cụ thể: chọn theo engine sau khi xác định yêu cầu kỹ thuật.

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

Về mặt kỹ thuật, Wave Manager nên đọc dữ liệu cấu hình thay vì chứa toàn bộ thông số trong mã nguồn. Mỗi wave có thể định nghĩa các nhóm enemy được sinh, thời điểm sinh và điều kiện kết thúc.

Cấu trúc dữ liệu chi tiết sẽ được chốt khi thiết kế wave.

---

## 9. EXP, Level và Upgrade

### 9.1. EXP

[CONFIRMED] Tiêu diệt quái vật giúp người chơi nhận EXP.

[PROVISIONAL] Có thể biểu diễn EXP dưới dạng vật phẩm rơi ra trong thế giới để người chơi thu thập. Cách rơi, khoảng cách hút EXP và thời gian tồn tại cần kiểm thử.

### 9.2. Level

[CONFIRMED] Khi tích lũy đủ EXP, người chơi lên cấp.

- Công thức EXP cần thiết cho cấp tiếp theo: **[TBD]**.
- Cấp tối đa: **[TBD]**.
- Lên cấp có dừng thời gian game hay không: **[TBD]**.

### 9.3. Lựa chọn nâng cấp

[CONFIRMED] Mỗi lần lên cấp, người chơi được cung cấp 3 lựa chọn và chọn 1.

[CONFIRMED] Nội dung nâng cấp do người dùng quyết định sau. Codex không được tự thiết kế danh sách nâng cấp chính thức.

Về kỹ thuật, hệ thống nên hỗ trợ:

- Nhận danh sách nâng cấp có thể xuất hiện.
- Chọn 3 lựa chọn hợp lệ.
- Hiển thị 3 lựa chọn.
- Áp dụng lựa chọn người chơi đã chọn.
- Lưu cấp độ hoặc số lần nâng cấp của từng lựa chọn nếu thiết kế sau này cần.

Quy tắc tránh trùng lựa chọn, trọng số xuất hiện, độ hiếm và nâng cấp tiến hóa: **[TBD]**.

---

## 10. Boss

[CONFIRMED] Boss xuất hiện sau một số waves nhất định và mạnh hơn quái vật thông thường.

Các chi tiết sau vẫn **[TBD]**:

- Số wave trước khi Boss xuất hiện.
- Số lượng Boss trong một lượt chơi.
- Kích thước, ngoại hình và chủ đề Boss.
- Bộ chiêu thức, giai đoạn chiến đấu và cách báo hiệu đòn đánh.
- Phần thưởng khi đánh bại Boss.
- Điều kiện kết thúc lượt chơi sau Boss.

Không tạo Boss hoàn chỉnh trước khi có thiết kế riêng.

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

Danh sách và cách trình bày cuối cùng: **[TBD]**. Không cần hoàn thiện UI trước khi các mechanic liên quan chạy được.

---

## 12. AI nhận diện cử chỉ tay và kiến trúc Input

### 12.1. Định hướng

[LATER] Game sẽ tích hợp AI nhận diện cử chỉ tay qua webcam. Đây là phương thức điều khiển dự kiến, nhưng chưa chốt mapping cử chỉ cụ thể.

### 12.2. Nguyên tắc kiến trúc quan trọng

Không viết logic gameplay trực tiếp bên trong phần đọc webcam hoặc nhận diện cử chỉ.

Nên chia thành hai lớp:

1. **Input Provider:** cung cấp dữ liệu đầu vào từ bàn phím/chuột hoặc từ hệ thống nhận diện tay.
2. **Gameplay Controller:** nhận các hành động trừu tượng và thực hiện di chuyển, Grappling Hook hoặc kỹ năng.

Ví dụ các hành động trừu tượng có thể có:

- `Move`: hướng di chuyển.
- `Look`: hướng nhìn.
- `Grapple`: yêu cầu sử dụng hoặc hủy móc.
- `UseSkill`: yêu cầu kích hoạt một kỹ năng hoặc slot kỹ năng.

Đây là tên minh họa cho tầng giao tiếp, không phải mapping cử chỉ đã chốt.

### 12.3. Phát triển theo giai đoạn

- Đầu tiên: dùng bàn phím và chuột để kiểm thử gameplay.
- Sau khi cơ chế gameplay ổn định: xây hệ thống nhận diện tay độc lập.
- Cuối cùng: kết nối kết quả nhận diện với Input Provider của game.

Ngôn ngữ, thư viện nhận diện, giao thức truyền dữ liệu và danh sách cử chỉ: **[TBD]**.

---

## 13. Yêu cầu kỹ thuật và cấu trúc hệ thống

### 13.1. Engine và ngôn ngữ

**[TBD] Chưa chốt game engine và ngôn ngữ lập trình.** Unity 3D + C# là một phương án có thể cân nhắc, nhưng chưa được xem là quyết định chính thức.

Codex không được tự khởi tạo dự án theo một engine nếu người dùng chưa xác nhận engine hoặc repo hiện tại đã thể hiện rõ engine đang dùng.

### 13.2. Các module nên tách biệt

Tên lớp/tên file cụ thể phụ thuộc engine, nhưng trách nhiệm nên được tách theo nhóm:

- `PlayerController`: điều phối trạng thái và hành động của người chơi.
- `PlayerMovement`: di chuyển mặt đất và chuyển động cơ bản.
- `CameraController`: xoay và cấu hình camera góc nhìn thứ nhất.
- `GrappleSystem`: tìm điểm bám, kết nối, kéo và thu hồi móc.
- `AbilitySystem`: quản lý yêu cầu kích hoạt kỹ năng; chưa chứa kỹ năng do người dùng chưa thiết kế.
- `Health/Damage`: máu và xử lý sát thương dùng chung.
- `EnemyController/EnemyAI`: hành vi quái vật.
- `WaveManager`: quản lý các đợt quái.
- `ExperienceSystem`: nhận và quản lý EXP.
- `LevelSystem`: kiểm tra điều kiện lên cấp.
- `UpgradeSystem`: tạo và áp dụng lựa chọn nâng cấp.
- `HUD`: hiển thị thông tin gameplay.
- `InputProvider`: nhận đầu vào từ các thiết bị khác nhau.

Không bắt buộc phải tạo tất cả module ngay trong task đầu tiên. Chỉ tạo những gì cần thiết cho milestone đang làm.

### 13.3. Hiệu năng và khả năng mở rộng

Game hướng tới tình huống có nhiều enemy cùng hoạt động. Khi số lượng thực tế được xác định, cần kiểm thử hiệu năng và cân nhắc:

- Object pooling cho enemy, EXP và projectile nếu có.
- Giảm các phép tính AI không cần thiết mỗi frame.
- Tách dữ liệu cấu hình khỏi logic xử lý.
- Tránh tạo/xóa quá nhiều object liên tục trong gameplay.

Không tối ưu quá sớm khi chưa có số liệu; trước tiên cần prototype đúng chức năng.

---

## 14. Phạm vi phát triển theo milestone

Không triển khai toàn bộ game cùng lúc. Mỗi milestone phải chạy và kiểm thử được trước khi chuyển sang milestone tiếp theo.

### Milestone 0 – Chốt nền tảng dự án

- Xác nhận engine và ngôn ngữ.
- Kiểm tra repo và cấu trúc hiện tại.
- Tạo scene hoặc khu vực test trống.
- Ghi hướng dẫn chạy dự án.

**Điều kiện hoàn thành:** dự án mở và chạy được; có thể kiểm tra scene test.

### Milestone 1 – First-person Controller

- Camera góc nhìn thứ nhất.
- Di chuyển cơ bản bằng bàn phím.
- Xoay camera bằng chuột.
- Va chạm với mặt đất và vật cản cơ bản.

**Điều kiện hoàn thành:** người chơi di chuyển và quan sát ổn định trong khu vực test; không rơi xuyên sàn hoặc xuyên vật cản cơ bản.

### Milestone 2 – Grapple Pull

- Tạo điểm bám thử nghiệm.
- Nhận biết điểm bám hợp lệ.
- Phóng móc và hiển thị kết nối.
- Kéo nhân vật về điểm bám.
- Kết thúc kéo khi đến gần điểm bám.
- Xử lý trường hợp không có điểm bám hợp lệ.

**Điều kiện hoàn thành:** toàn bộ luồng Grapple Pull hoạt động ổn định và có thể kiểm thử lặp lại. Chưa cần Grapple Swing.

### Milestone 3 – Khung chiến đấu và enemy thử nghiệm

- Tạo hệ thống máu/sát thương dùng chung.
- Tạo enemy placeholder có thể tiếp cận người chơi.
- Dùng target dummy hoặc công cụ debug để kiểm tra sát thương.
- Chưa tạo bộ kỹ năng chính thức.

**Điều kiện hoàn thành:** có thể kiểm tra việc nhận sát thương, mất máu và tiêu diệt enemy bằng nguồn sát thương thử nghiệm.

### Milestone 4 – EXP và Level-up framework

- Enemy bị tiêu diệt phát sinh EXP.
- Người chơi nhận EXP.
- Kiểm tra điều kiện lên cấp.
- Hiển thị giao diện 3 lựa chọn nâng cấp mẫu dạng placeholder.
- Chọn một lựa chọn và xác nhận hệ thống áp dụng được dữ liệu nâng cấp thử nghiệm.

**Điều kiện hoàn thành:** luồng EXP → Level-up → chọn 1/3 → áp dụng nâng cấp hoạt động. Nội dung nâng cấp thật sẽ được bổ sung sau.

### Milestone 5 – Wave system

- Sinh enemy theo dữ liệu cấu hình.
- Theo dõi trạng thái wave.
- Tăng áp lực theo cấu hình.
- Có điểm chuyển tiếp giữa wave.

**Điều kiện hoàn thành:** chạy được nhiều wave liên tiếp và có thể chỉnh thông số mà không phải sửa logic chính.

### Milestone 6 – Combat content và Boss

Chỉ triển khai sau khi người dùng cung cấp thiết kế kỹ năng, quái vật và Boss cụ thể.

### Milestone 7 – AI Hand Tracking

- Chọn công nghệ nhận diện.
- Nhận dữ liệu từ webcam.
- Phân loại cử chỉ/chuyển động đã thống nhất.
- Chuyển kết quả thành input trừu tượng.
- Kiểm thử độ trễ, độ ổn định và tình huống nhận nhầm.

### Milestone 8 – Grapple Swing và hoàn thiện

- Mở rộng Grapple Pull thành Grapple Swing.
- Kiểm thử vật lý, va chạm và điều khiển.
- Hoàn thiện hình ảnh, âm thanh, HUD, cân bằng và tối ưu.

---

## 15. Các quyết định còn cần chốt

Những mục này không ngăn việc tạo tài liệu hoặc prototype nền tảng, nhưng cần quyết định trước khi triển khai tính năng tương ứng:

1. **Engine:** Unity, Godot hay engine khác.
2. **Movement:** có nhảy, chạy nhanh hoặc cơ chế di chuyển cơ bản nào khác không.
3. **Grapple Pull:** tầm móc, tốc độ kéo, hồi chiêu, cách hủy móc và loại bề mặt có thể móc.
4. **Combat:** cách tấn công cơ bản, cơ chế ngắm, danh sách và thiết kế kỹ năng Energy Hand.
5. **Enemy:** loại quái, hành vi, chỉ số và cách tấn công.
6. **Waves:** thời lượng, số lượng, nhịp sinh quái và quy tắc tăng độ khó.
7. **Progression:** công thức EXP, cấp độ, danh sách nâng cấp và quy tắc chọn 3.
8. **Boss:** thời điểm xuất hiện, hành vi và điều kiện đánh bại.
9. **Gesture control:** cử chỉ, mapping tay trái/tay phải, webcam và công nghệ AI.
10. **Run structure:** điều kiện thắng, thua, thời lượng và tiến trình giữa các lượt chơi.

---

## 16. Yêu cầu đầu tiên dành cho Codex

Khi bắt đầu làm việc với repo, Codex nên thực hiện theo chỉ dẫn sau:

> Đọc toàn bộ `GDD_Codex_v0.1.md`. Chưa triển khai toàn bộ game. Trước tiên, hãy kiểm tra repo hiện tại, xác định engine/ngôn ngữ/cấu trúc dự án và báo cáo những gì đang có. So sánh với GDD, chỉ ra các quyết định còn thiếu có ảnh hưởng trực tiếp đến task đầu tiên. Không tự quyết định các mục [TBD]. Sau khi người dùng giao milestone cụ thể, chỉ triển khai milestone đó, kiểm thử và báo cáo file đã thay đổi cùng cách chạy thử.

**Task triển khai đầu tiên được khuyến nghị:** Milestone 0 – xác định engine và kiểm tra repo. Sau khi hoàn thành mới bắt đầu Milestone 1 – First-person Controller.

---

## 17. Tóm tắt quyết định đã thống nhất

- Game thuộc hướng First-person Survivors-like / Roguelite.
- Môi trường 3D, phong cách 3D Pixel Art retro low-resolution.
- Chủ đề hình ảnh Technomagic, lấy cảm hứng từ nền văn minh ma thuật cổ đại đã biến mất bí ẩn.
- Tay trái sử dụng Grappling Hook để di chuyển.
- Grappling Hook phát triển theo lộ trình Grapple Pull trước, Grapple Swing sau.
- Tay phải là Energy Hand để chiến đấu và sử dụng kỹ năng.
- Người dùng tự thiết kế nội dung và hệ thống kỹ năng; không tự ý điền kỹ năng vào GDD.
- Quái vật xuất hiện theo wave, tiêu diệt quái vật để nhận EXP, lên cấp và chọn 1 trong 3 nâng cấp.
- Boss xuất hiện sau một số wave nhất định.
- AI nhận diện cử chỉ tay sẽ được tích hợp sau; trước mắt dùng input thông thường để kiểm thử gameplay.
- Engine, thông số cân bằng, thiết kế quái vật, kỹ năng và cử chỉ vẫn chưa chốt.
