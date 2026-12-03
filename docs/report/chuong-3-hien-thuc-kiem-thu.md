# Hiện thực và kiểm thử

Ghi chú cho nhóm (script dựng bỏ đoạn này): mỗi mục có người phụ trách ghi trong chú thích HTML ngay dưới tiêu đề (script không đưa chú thích vào bản Word). Mục nào còn dòng "Phần này đang được soạn." là chưa có người viết; script báo số mục như vậy khi dựng. Viết hết mục của mình trước 30/11 để Quang ghép và Tiên rà.

## 1. Môi trường và công cụ

<!-- Người viết: Quang. Đã viết; cập nhật nếu công cụ đổi. -->

Bảng 3.1 liệt kê công cụ nhóm dùng cho từng thành phần.

| Thành phần | Công cụ |
|---|---|
| Game | Unity 6.3 LTS (6000.3.26f1) với URP, ngôn ngữ C#; dựng model 3D bằng Blender |
| Máy chủ | ASP.NET Core trên .NET 10, Entity Framework Core, PostgreSQL 17 |
| Trang quản trị | React và TypeScript, dựng bằng Vite |
| Website câu đố | Trang HTML tĩnh |
| Đóng gói và triển khai | Docker Compose, Caddy làm proxy ngược và cấp chứng chỉ HTTPS |
| Quản lý mã và việc | Git và GitHub: issue, pull request, GitHub Actions |

: Công cụ theo từng thành phần

Nhóm làm việc theo quy trình sau. Mỗi việc là một issue, có người phụ trách và mốc thời gian (M1 đến M4). Mọi thay đổi mã vào nhánh chính phải qua pull request và có người khác trong nhóm duyệt. Với phần máy chủ và trang quản trị, GitHub Actions chạy kiểm thử tự động ở mỗi pull request và mỗi lần gộp vào nhánh chính. Quy tắc làm việc chi tiết nằm ở phụ lục.

## 2. Hiện thực game

<!-- Người viết: Phúc. Gồm: điều khiển nhân vật; điện thoại trong game; ẩn nấp và truy đuổi; lưu tiến độ và cài đặt; Đêm 1, 2, 3; gửi thống kê và bằng chứng. Gợi ý nguồn: docs/game/*.md, docs/kich-ban/dem-1.md, dem-2.md, dem-3.md. -->

### Tổ chức phần chơi và trạng thái

Phần game được xây dựng bằng Unity và C#, sử dụng Universal Render Pipeline để hiển thị môi trường 3D [@unity-manual]. Cảnh chơi chính là `NightOneRealistic`, chứa hẻm, nhà xe, nhà trọ và các vị trí tương tác. Các đêm dùng chung cảnh thay vì chuyển sang những bản đồ thử nghiệm tách rời. Cách tổ chức này giúp giữ quan hệ giữa vị trí trong kịch bản, vật thể hiển thị và đường đi của người chơi.

Mã điều khiển, trạng thái và giao diện được tách theo trách nhiệm như bảng 3.2. Khi người chơi thực hiện một hành động, bộ điều phối kiểm tra điều kiện, cập nhật dữ liệu tiến độ rồi đồng bộ lại thế giới và giao diện. Chẳng hạn, mua kệ chưa làm xuất hiện ngay một chiếc kệ hoàn chỉnh: trạng thái mua đồ cho phép bước lắp ráp, còn số bước đã hoàn thành quyết định tầng nào được hiển thị.

| Khối | Thành phần tiêu biểu | Trách nhiệm |
|---|---|---|
| Điều khiển và tương tác | `FirstPersonPlayer`, `WorldInteractable` | Di chuyển, góc nhìn, tư thế, chọn vật thể trong tầm với và chuyển quyền điều khiển cho giao diện |
| Điều phối truyện | `NightOneDirector`, các trạng thái của từng đêm | Điều kiện hành động, đồng hồ, lựa chọn, checkpoint và chuyển giai đoạn |
| Giao diện | `PhonePrototype`, `HudKit`, `PauseMenu` | Điện thoại, mục tiêu, lời nhắc tương tác, lựa chọn và quản lý phiên chơi |
| Nhân vật quan sát | `NightObserver` | Phát hiện, nghi ngờ, truy đuổi và tìm kiếm theo lịch của kịch bản |
| Lưu và dịch vụ trực tuyến | `NightPersistence`, `LocalJsonStore`, `OnlineServices` | Khôi phục tiến độ, cài đặt, hồ sơ, thống kê và bằng chứng |

: Phân chia trách nhiệm của các thành phần game

Tại thời điểm chốt bản nháp ngày 27/11/2026, phần điều khiển, Đêm 1 và dịch vụ trực tuyến đã có trên nhánh chính; phần Đêm 2 và Đêm 3 đang ở các nhánh tích hợp chờ duyệt. Nội dung dưới đây mô tả mã đã hiện thực, không khẳng định bản phát hành đã chơi liên tục đủ ba đêm. Kết quả kiểm thử và bản dựng cuối cùng được cập nhật riêng ở mục 5.

### Điều khiển nhân vật và tương tác với đồ vật

Nhân vật sử dụng `CharacterController` để di chuyển và xử lý va chạm. Unity Input System cung cấp các thao tác đi, nhìn, chạy, cúi và tương tác. Phím 1 mở máy Ngân, phím 2 mở máy của Sinh viên; Esc cất điện thoại hoặc mở menu tạm dừng tùy trạng thái. Bản cấu hình input được sao chép khi chạy, tránh sửa trực tiếp tài nguyên dùng chung của dự án.

Khi cúi, game thay đổi cả chiều cao vùng va chạm và vị trí camera. Trước khi đứng dậy, game kiểm tra khoảng trống phía trên để tránh xuyên trần hoặc vật cản. Tương tác được chọn bằng tia từ camera theo hướng nhìn, có giới hạn khoảng cách; tia phải gặp đối tượng tương tác trước khi gặp tường. Lớp của nhân vật và tay được loại khỏi phép kiểm để không tự chắn tia.

Mở điện thoại hoặc một giao diện truyện sẽ nhường quyền điều khiển, nhưng không nhất thiết dừng thế giới. Ngược lại, menu tạm dừng dừng thời gian mô phỏng và âm thanh. Khi ứng dụng mất focus, game tự tạm dừng; người chơi phải tiếp tục trước khi di chuyển lại. Việc tách hai cơ chế này tránh tình trạng vừa chọn tin nhắn vừa vô tình đi khỏi vị trí đang đứng.

### Điện thoại và giao diện trong game

Điện thoại là nơi người chơi đọc tin, xem nội dung đã lưu và lựa chọn cách trả lời. `PhonePrototype` dùng UI Toolkit, liên kết với bộ điều khiển qua sự kiện đổi điện thoại. Bộ điều phối truyện quyết định lúc nào được mở từng máy và nội dung nào được xem, thay vì để giao diện tự quyết định tiến độ.

Giao diện mục tiêu, phụ đề và lựa chọn của các đêm dùng `HudKit` để thống nhất phông chữ, kích thước, vùng cuộn và cách co giãn theo màn hình. Trạng thái tin đã xem, lựa chọn và tin chờ được lưu cùng tiến độ. Khi máy bị tắt, tin có thể được giữ trong hàng đợi để xuất hiện đúng khi người chơi bật máy lại.

Ở Đêm 3, camera của máy Sinh viên tạo ảnh PNG từ một camera riêng. Game kiểm tra tia ngắm có trúng phần vải ở mặt lưng máy Ngân hay không để phân biệt ảnh bằng chứng với ảnh thường. Mặt trước và thân máy vẫn che khuất tia; phần ốp trong và vùng tương tác vô hình không được coi là vật cản của phép kiểm này. Dữ liệu ảnh được lưu thành tệp riêng, còn bản lưu giữ mã ảnh và trạng thái liên quan. Đây là ảnh dùng trong diễn biến truyện; không đồng nhất với tệp bằng chứng của câu đố ngoài game.

### Ẩn nấp, phát hiện và truy đuổi

`NightObserver` điều khiển các trạng thái bình thường, nghi ngờ, truy đuổi, tìm kiếm và không hoạt động. Một nhân vật chỉ phản ứng khi đang hiện diện theo lịch của kịch bản. Khả năng nhìn thấy phụ thuộc khoảng cách, góc nhìn và tia kiểm tra vật cản; tường hoặc xe có thể che người chơi. Độ chú ý còn chịu tác động của chạy, cúi và vùng sáng tối.

Các nhân vật cần di chuyển sử dụng `NavMeshAgent`. Khi mất dấu, nhân vật tìm quanh vị trí nhìn thấy lần cuối thay vì biết chính xác vị trí hiện tại của người chơi. Tiếng chạy có thể thu hút người gần nhất; tiếng hô truyền sự chú ý cho những nhân vật đủ điều kiện ở gần. Người chơi phải đứng yên trong chỗ nấp, ngoài tầm nhìn liên tục trong khoảng thời gian quy định để cắt dấu; chỉ đi qua vùng tối không được tính như đã ẩn nấp thành công.

Hậu quả bị bắt tuân theo kịch bản Đêm 1. Hai lần đầu đưa người chơi về chỗ ẩn gần nhất và tăng bất lợi; lần thứ ba đặt lại màn mở đầu. Cơ chế này khác với tự lưu tiến độ: checkpoint phục vụ phục hồi theo luật của màn chơi, còn bản tự lưu phục vụ đóng và mở ứng dụng. Đêm 2 có tình huống né cô Liên ở cổng; Đêm 3 không thêm truy đuổi ngoài kịch bản.

### Lưu tiến độ và cài đặt

`NightPersistence` thu thập dữ liệu từ bộ điều phối vào `NightSaveData`: tiến độ truyện, snapshot checkpoint, vị trí và góc nhìn, tư thế, điện thoại đang mở, đồng hồ cùng trạng thái nhân vật quan sát. Trên nhánh tích hợp, dữ liệu Đêm 2 và Đêm 3 được bổ sung vào trạng thái chung để các lựa chọn có thể đi qua bước chuyển đêm.

Game chỉ chụp trạng thái tại thời điểm ổn định. Những đoạn đang chuyển cảnh, tua thời gian hoặc xử lý bị bắt không được lưu ở giữa chừng, vì một coroutine đang chạy không thể được khôi phục chỉ từ tệp dữ liệu. Khi đọc lại, game kiểm tra cấu trúc, giá trị và ánh xạ đối tượng trước khi sửa thế giới. Bản lưu có dữ liệu không hợp lệ phải bị từ chối thay vì áp dụng một phần.

`LocalJsonStore` ghi JSON vào tệp tạm, hoàn tất ghi rồi thay tệp chính, đồng thời giữ một thế hệ dự phòng hợp lệ. Phiên bản định dạng và checksum SHA-256 hỗ trợ phát hiện tệp hỏng; checksum không được dùng như cơ chế chống gian lận. Nếu bản chính lỗi, hệ thống thử bản dự phòng và hiển thị tình trạng cho người chơi. Cài đặt âm lượng, độ nhạy, chất lượng đồ họa và cảnh báo nội dung được lưu riêng với tiến độ, nên chơi mới không đồng nghĩa mất các lựa chọn cài đặt.

### Hiện thực diễn biến ba đêm

Đêm 1 do `NightOneDirector` điều phối: màn lẻn vào nhà xe, đặt điện thoại, quay ra hẻm, đưa xe về và sinh hoạt trong phòng 7. Các hành động thay đổi biến truyện, tin nhắn, sổ tay và checkpoint. Tình huống giữ hay bỏ điện thoại, ngủ hay thức và phản hồi tin nhắn được giữ để sử dụng ở các đêm tiếp theo.

Buổi sáng Đêm 2 được tổ chức thành các bước báo thức, ăn sáng, đi mua đồ, trở về, qua cổng, trả lời số phòng, lắp kệ và thử đèn. Tuyến xe lưu tiến trình, tốc độ, điều kiện dừng đèn đỏ và số công-tơ-mét. Các tương tác bổ sung khi chạy được gắn vào model hoặc điểm đánh dấu đã có trong cảnh. Nhóm đồ Đêm 2 không hiển thị sớm ở Đêm 1; kệ hiện theo từng tầng đã ráp và đèn chỉ hiện ở bước phù hợp. Nếu thiếu model cần thiết, bước chuyển bị chặn trước khi sửa tiến độ; game không tạo khối thô thay thế để đi tiếp.

Buổi tối Đêm 2 bổ sung lô tin nhắn, đi mua cơm, nhận trà sữa, xem máy Ngân và quyết định ngủ hay thức. Đêm 3 tiếp tục với tuyến đổ xăng, liên lạc với cô Hòa, ảnh mặt lưng máy, mã Máy tính, pin yếu và cáp sạc. Các nhánh nộp máy hoặc giữ máy được phân biệt trong trạng thái. Nhánh nộp máy sử dụng quầy tiếp dân thật trong cảnh; tương tác thành công phát sự kiện kết thúc “Kẻ gánh tội”. Nếu giữ máy, kết thúc buổi chơi Đêm 3 vẫn chỉ là kết thúc đêm, không tự biến thành kết thúc “Về nhà”.

### Thống kê ẩn danh và bằng chứng ngoài game

Bộ điều phối phát sự kiện nghiệp vụ; `OnlineServices` phụ trách hồ sơ, lựa chọn đồng ý, hàng đợi và gửi tới máy chủ. Người chơi chưa đồng ý thì không gửi thống kê. Khi rút đồng ý, game xóa hàng đợi và yêu cầu máy chủ xóa dữ liệu của mã cài đặt; lỗi mạng được xử lý theo chính sách thử lại. Trong hiện thực hiện tại, thống kê chỉ được hỗ trợ trên Windows, phù hợp hợp đồng máy chủ.

Quyền gửi bằng chứng ngoài game được ghi vào hồ sơ khi nhận sự kiện kết thúc “Về nhà”, kể cả khi người chơi từ chối thống kê. Game chỉ tính và gửi mã băm SHA-256 của tệp được chọn, không tải nguyên tệp lên máy chủ. Phản hồi chấp nhận lưu cờ mở kết thúc vào hồ sơ; mã điều phối phải đọc cờ đó trước khi cho phép kết thúc tương ứng. Việc mở kết thúc và ghi nhận thống kê là hai trách nhiệm tách biệt.

Phạm vi bản nộp chỉ gồm ba đêm đầu, trong khi đường truyện tới kết thúc “Về nhà” còn thuộc các đêm sau. Vì vậy, các móc sự kiện và điều kiện hồ sơ đã có không đồng nghĩa người chơi đã đi được tới toàn bộ kết thúc theo cốt truyện. Nhóm quyết định giữ nguyên mạch truyện và không thêm lối tắt: trong bản nộp, mục gửi bằng chứng không xuất hiện và kết thúc thật nằm ngoài phạm vi. Luồng này được kiểm bằng `OnlineServicesRegression` (máy chủ giả: bằng chứng bị từ chối, được chấp nhận, lỗi máy chủ) và bài kiểm API của máy chủ; chưa có lượt chạy trọn từ game tới máy chủ thật.

## 3. Mô hình 3D và đồ vật

<!-- Người viết: Tiên. Gồm: quy trình Blender sang Unity, phong cách hình ảnh, danh sách model và đồ vật đã dựng, ảnh Solid cạnh ảnh thật. Thắng bổ sung phần môi trường (hẻm, nhà trọ, phòng 7, quán cơm, công an phường). Nguồn: game/Assets/Art/_Source/NGUON.md, CONTRIBUTING.md. -->

### Phong cách hình ảnh và nguồn mô hình

Trò chơi chọn phong cách tả thực để hẻm, nhà trọ và các đồ vật sinh hoạt có tỷ lệ và chất liệu quen thuộc khi nhìn từ góc nhìn thứ nhất. Nhóm dựng hình theo kích thước thực, dùng ảnh vân quét cho các bề mặt như bê tông, tường sơn và kim loại, rồi dùng vật liệu URP Lit để xử lý độ nhám và phản xạ trong cảnh. Các vật như điện thoại, xe máy và đồ dùng trong phòng được giữ những chi tiết cần thiết khi người chơi đến gần hoặc tương tác.

Nhóm tự dựng các mô hình cần khớp với bố cục và tương tác, đồng thời dùng tài sản quét CC0 của Poly Haven và một số mô hình Sketchfab có giấy phép CC BY. Với xe Cub, nhóm bỏ logo và chữ của hãng, chỉnh chiều dài về 1,80 m, tách các bộ phận và dựng lại hai bánh khi lưới giảm bị méo. Mô hình tạo bằng AI được dùng cho một số đồ tĩnh trong tủ kính, chẳng hạn khay sườn nướng. Nhóm hàn đỉnh trùng, giảm lưới của khay còn 2.999 tam giác và chỉnh lại kích thước, gốc tọa độ và ảnh vân trong Blender.

### Quy trình từ Blender sang Unity

1. **Dựng và chuẩn hóa trong Blender 5.2.** Nhóm dùng đơn vị mét, đặt gốc đồ vật tại điểm tiếp xúc sàn và dựng bối cảnh theo tọa độ của khối thô. Cửa và các bộ phận cần chuyển động được tách riêng, với gốc đặt tại trục quay tương ứng. Trước khi xuất, nhóm áp phép xoay và tỷ lệ, trải UV và gán vật liệu theo tên `M_...`.
2. **Xuất FBX.** Nhóm chỉ xuất các đối tượng cần dùng, chọn hướng trước `-Z` và trục lên `Y`, áp bộ hiệu chỉnh và giữ ảnh vân ngoài FBX. Tệp Blender gốc được lưu trên Drive của nhóm, còn mô hình đã xuất được đặt trong các thư mục đồ vật, bối cảnh hoặc nhân vật của Unity.
3. **Nhập và kiểm tra trong Unity.** `ModelImportRules` đặt tỷ lệ nhập bằng 1, bỏ camera và đèn, tắt hoạt ảnh cho đồ vật và bối cảnh, rồi ghép vật liệu theo tên. `ArtPipelineCheck` kiểm tra phép biến đổi ở gốc, vị trí đáy, UV và vật liệu. Khi dựng cảnh tả thực, các bề mặt được ánh xạ sang vật liệu URP Lit với ảnh vân tương ứng.

### Mô hình và đồ vật tiêu biểu

| Nhóm | Mô hình và đồ vật đã thực hiện | Cách sử dụng |
|---|---|---|
| Vật dụng phòng 7 | Chậu lưỡi hổ, nệm và gối, ba lô đóng và mở, kệ nhựa bốn tầng, đèn bàn kẹp | Kệ tách từng tầng để hiển thị theo tiến độ lắp. Bóng đèn là bộ phận riêng để điều khiển lúc bật đèn. |
| Xe và đồ trước nhà | Xe Cub và xe Cub có người lái mặc áo mưa, các mẫu xe đỗ, cột điện, cửa xếp, dốc bê tông và cao su | Xe Cub giữ dáng và chi tiết bánh khi nhìn gần. Cửa xếp có khung và cánh trượt riêng. |
| Đồ dùng mua bán | Xe bánh mì, hộp kiện kệ, bàn nhựa thấp, ly trà sữa, bếp ga, nồi cơm điện và các khay món | Nhóm bổ sung tủ kính, ổ bánh và thẻ quét mã cho xe bánh mì. Khay món được đặt trong tủ kính quán cơm. |

: Mô hình và đồ vật tiêu biểu đã thực hiện

### Đối chiếu mô hình với ảnh chụp

Ảnh Solid cho thấy hình dáng của đèn kẹp khi bỏ qua màu và ảnh vân. Ảnh chụp đặt cạnh mô hình giúp đối chiếu các đặc điểm của đèn tay cân bằng, gồm chao đèn, các thanh tay đòn và lò xo. Nhóm dùng ngàm chữ C cho phiên bản đặt tại phòng 7.

![Mô hình đèn kẹp ở chế độ Solid (trái) và ảnh chụp đèn tay cân bằng (phải)](figures/den-kep-solid-doi-chieu.png)

Ảnh chụp “Two balanced-arm lamps” của TonyTheTiger trên Wikimedia Commons được thu nhỏ và xoay theo hướng hiển thị gốc. Phần ảnh chụp trong hình được chia sẻ theo giấy phép CC BY-SA 3.0. [Ảnh gốc](https://commons.wikimedia.org/wiki/File:Two_balanced-arm_lamps.jpg) · [Giấy phép](https://creativecommons.org/licenses/by-sa/3.0/)

Quy ước xuất và nhập mô hình được ghi trong [hướng dẫn đóng góp](https://github.com/qivarnq3g/3-gio-12/blob/main/CONTRIBUTING.md#model-3d). Thông tin tác giả, nguồn và giấy phép của từng tài sản được ghi trong [danh mục nguồn tài sản](https://github.com/qivarnq3g/3-gio-12/blob/main/game/Assets/Art/_Source/NGUON.md).

### Môi trường ba đêm

Toàn bộ không gian chơi nằm trong một cảnh tả thực, gồm một con hẻm ở Sài Gòn và đoạn đường lớn đầu hẻm. Ba đêm dùng lại cùng cảnh và chỉ mở thêm khu vực theo diễn biến, để người chơi nhận ra những chỗ quen khi trở lại. Bảng 3.4 liệt kê các khu vực và đêm sử dụng.

| Khu vực | Model chính | Đêm | Ghi chú |
|---|---|---|---|
| Hẻm | `env_alley`, `env_street_details` | 1, 2, 3 | Mặt tiền nhà ống, khám thờ Ông Địa, cột điện có công tơ, cửa xếp, kệ dép, quảng cáo sơn tường |
| Nhà trọ và nhà xe | `env_boarding_house`, `env_garage` | 1, 2, 3 | Sảnh tầng trệt, hành lang ba tầng; nhà xe có tôn, xà gồ, bảng tiêu lệnh chữa cháy |
| Phòng 7 | `env_room7`, nệm trải sàn, kệ nhựa, đèn kẹp | 1, 2, 3 | Phòng của Linh ở tầng 3, cửa là đối tượng riêng để mở, đóng |
| Đường lớn | `env_main_road`, `env_street_fronts`, `env_street_tree` | 1, 2, 3 | Vỉa hè gạch terrazzo, dốc dắt xe bê tông và cao su, cây đường phố |
| Tiệm gia dụng, quán cơm | `env_homeware_shop`, `env_rice_shop` | 2 | Hộp kệ nhựa ở tiệm gia dụng; bếp ga, nồi cơm và chồng đĩa sau quầy quán cơm |
| Cây xăng | `env_gas_station` | 3 | Một điểm trên đường đi của Đêm 3 |
| Công an phường | `env_police_station`, quầy tiếp nhận | 3 | Cổng sắt, tường vàng, bảng nền đỏ; tên phường hư cấu |

: Khu vực trong cảnh và đêm sử dụng

## 4. Hiện thực máy chủ, trang quản trị và website câu đố

<!-- Người viết: Quang và Thắng. Đã viết phần máy chủ; Thắng bổ sung trang quản trị (React) và website câu đố nếu cần chi tiết hơn. -->

Máy chủ cung cấp 18 đường dẫn API, được đặc tả bằng OpenAPI [@openapi] trong hợp đồng giữa game và máy chủ. API chia thành ba nhóm: nhận thống kê ẩn danh và xóa dữ liệu khi người chơi rút đồng ý; kiểm tra bằng chứng câu đố; quản trị (đăng nhập, tài khoản, bảng điều khiển, xuất CSV, quản lý câu đố).

Nhóm áp dụng một số quy tắc thiết kế khi hiện thực:

- Thống kê gửi theo lô tối đa 100 sự kiện; máy chủ bỏ sự kiện trùng theo mã sự kiện và trả riêng các sự kiện sai thay vì loại cả lô.
- Bằng chứng câu đố chỉ gửi mã băm SHA-256, tệp không rời máy người chơi. Số lần gửi sai được giới hạn theo mã cài đặt (mặc định 5 lần trong 60 phút), đã hết lượt thì máy chủ từ chối kể cả khi mã băm đúng.
- Máy chủ không lưu địa chỉ IP hay thông tin định danh của người chơi; địa chỉ IP chỉ dùng trong bộ nhớ để giới hạn tần suất.
- Đăng nhập quản trị dùng cookie phiên có thuộc tính bảo mật; sai mật khẩu 5 lần liên tiếp thì tạm chặn 15 phút.

Phần máy chủ có 10 lớp kiểm thử tích hợp với 66 phương thức kiểm thử chạy trên PostgreSQL thật trong container; trang quản trị có kiểm thử riêng bằng Vitest. Hai bộ này chạy tự động trong GitHub Actions.

### Trang quản trị

Trang quản trị là ứng dụng một trang viết bằng React và TypeScript, dựng bằng Vite, được proxy ngược phục vụ ở đường dẫn `/admin/`. Trang có năm màn hình: đăng nhập, bảng điều khiển, quản lý câu đố (danh sách và chi tiết từng câu đố), quản lý tài khoản và hồ sơ của người đang đăng nhập. Mọi màn hình trừ đăng nhập nằm sau lớp kiểm tra phiên; khi máy chủ trả mã `401` vì phiên hết hạn hoặc tài khoản bị khóa, trang tự quay về màn hình đăng nhập.

Bảng điều khiển tổng hợp thống kê ẩn danh trong khoảng ngày người quản trị chọn: tổng người chơi, tổng phiên, tổng và trung bình thời gian chơi; số người bắt đầu, hoàn thành, rời bỏ từng đêm (không tính chơi lại); các khu vực người chơi hay bị bắt hoặc thoát game theo từng đêm; các lựa chọn và tỷ lệ các kết thúc. Bảng cho tải hai tệp CSV mã UTF-8 có BOM để mở thẳng bằng Excel: số liệu tổng hợp và toàn bộ sự kiện thô. Màn hình câu đố cho sửa cấu hình, thêm hoặc xóa mã băm đáp án và xem các lần gửi bằng chứng kèm kết quả. Màn hình tài khoản cho thêm tài khoản, đổi tên hiển thị, khóa hoặc mở lại, đặt lại mật khẩu và xóa tài khoản; màn hình hồ sơ cho người đang đăng nhập đổi mật khẩu của mình.

Kiểu dữ liệu TypeScript của trang được sinh tự động từ tệp OpenAPI của hợp đồng mỗi lần chạy, kiểm thử hay build. Vì vậy khi hợp đồng API đổi mà trang chưa sửa theo, bước build báo lỗi ngay thay vì để lỗi lọt ra lúc chạy. Bộ kiểm thử Vitest của trang có 25 trường hợp, kiểm luồng đăng nhập và tạm chặn khi sai nhiều lần, cùng các thao tác chính của từng màn hình (đổi mật khẩu, quản lý tài khoản, bảng điều khiển khi lỗi hoặc chưa có dữ liệu, thêm và xóa mã băm đáp án).

### Website câu đố

Website câu đố là trang HTML tĩnh, đóng vai blog cá nhân “Góc nhỏ của Bống” của nhân vật Ngân, gồm trang chủ, trang giới thiệu, bốn bài viết từ 28/9 đến 2/11/2026 và trang lưu trữ tệp `/drop/`. Nội dung bài viết khớp kịch bản: lời hẹn ngày 3/12 với Linh, chuyện bé Na, buổi hoàng hôn bên sông Sài Gòn và những ngày đếm ngược. Ảnh minh họa và ảnh bằng chứng đều do nhóm tạo, không dùng ảnh thật của người khác.

Câu đố nối game với website theo bốn bước. Người chơi mở phần trong của két trên điện thoại Ngân trong game để lấy tệp ghi âm và chìa giải mã. Tệp ghi âm nghe như một lần thử micro, nhưng phổ âm của nó chứa chữ `/drop` ở dải 7 đến 14 kHz, chỉ thấy khi mở bằng phần mềm xem phổ như Audacity. Trang `/drop/` có một ảnh hoàng hôn, thực chất là ảnh ghép với tệp ZIP mã hóa AES-256; giải nén bằng chìa trong két sẽ được ảnh bằng chứng dép chỉ đỏ và tờ tìm trẻ. Trong luồng đầy đủ, game chỉ gửi mã băm SHA-256. Máy chủ đối chiếu với cấu hình và trả mã mở kết thúc khi khớp. Bản nộp ba đêm chưa mở luồng gửi bằng chứng trong game.

Tệp ghi âm được đặt trong `StreamingAssets` để Unity giữ nguyên từng byte, vì khi Unity nén âm thanh, chữ ở tần số cao có thể mất. Gói bằng chứng được dựng lại bằng script từ các tệp nguồn cố định, nên mã băm của ảnh bằng chứng không đổi giữa các lần dựng và khớp với cấu hình trên máy chủ.

## 5. Kiểm thử

<!-- Người viết: Thắng. Gồm: bộ test case 33 mục ở docs/test-case.md (bản nháp ở pull request của Quang), kết quả chạy từng test case (ngày, phiên bản, người chạy), tổng hợp lỗi tìm được và đã sửa, kết quả chơi thử kín. Chỉ ghi kết quả đã chạy thật. -->

### Bộ test case

Nhóm viết 33 test case cho 14 yêu cầu chức năng, lưu ở `docs/test-case.md`. Mỗi yêu cầu có ít nhất một test case. Test case TC-01 đến TC-20 dành cho game, TC-21 đến TC-33 dành cho máy chủ và trang quản trị. Mỗi test case thuộc một trong ba cách kiểm:

- **Tự động trong Unity:** gọi một hàm kiểm tra của Editor ở chế độ `-batchmode`. Hàm thoát mã 0 và ghi một dòng đánh dấu như `NIGHT_ONE_RUNTIME_VALIDATION_PASSED` khi đạt. Các bài đọc hoặc ghi dữ liệu lưu chạy với biến môi trường `THREEGIO12_DATA_ROOT` trỏ vào thư mục tạm, để không đè dữ liệu lưu thật.
- **Tự động cho máy chủ và trang quản trị:** `dotnet test` chạy các lớp kiểm thử tích hợp trên PostgreSQL trong container, còn `npm test` chạy kiểm thử Vitest của trang quản trị. GitHub Actions chạy hai bộ này ở mỗi pull request và mỗi lần gộp vào nhánh chính.
- **Kiểm tay:** chơi bản dựng Windows theo các bước ghi trong test case.

### Kết quả kiểm thử tự động

Bảng 3.5 ghi các lần chạy có kết quả lưu lại trên GitHub, gồm bình luận trong các pull request và kết quả GitHub Actions. Các bài trong Unity chạy bằng Unity 6000.3.26f1 trên Windows, do Thắng chạy. Ngày 02/12, Phúc chạy lại bộ kiểm thử máy chủ và trang quản trị trên macOS ở commit `523d7a1`; từ commit này tới commit dựng bản nộp, mã của hai phần này không đổi.

| Bài kiểm | Test case | Ngày, phiên bản | Kết quả |
|---|---|---|---|
| Máy chủ: `dotnet test`, 89 lượt kiểm đạt | TC-17, 21, 23, 25, 27, 29, 32 | 25/11, `3157b0f` (GitHub Actions) | Đạt |
| Trang quản trị: `npm test` | TC-21 | 26/11, `e382152` (GitHub Actions) | Đạt |
| Máy chủ: `dotnet test`, 89 lượt kiểm đạt, không bỏ qua lượt nào | TC-17, 21, 23, 25, 27, 29, 32 | 02/12, `523d7a1` (macOS) | Đạt |
| Trang quản trị: `npm test`, 25 lượt kiểm đạt; `npm run build` | TC-21 | 02/12, `523d7a1` (macOS) | Đạt |
| `NightOneSmoke.Run` | TC-05 | 01/12, `c9447e8` | Đạt |
| `NightOneReviewRegression.Run` | Đêm 1 | 01/12, `c9447e8` | Đạt |
| `NightTwoMorningRegression.Write`, `.Read` | Đêm 2 | 01/12, `c9447e8` | Đạt |
| `BoardingStairwellRegression.Run` | Cầu thang nhà trọ | 01/12, `47c5193` | Đạt |
| `NightTwoEveningRegression.Run` (bắt buộc model thật) | Đêm 2 | 01/12, `6dda66a` | Đạt |
| `NightPhoneUiRegression.Run` | TC-06 | 01/12, `6dda66a` | Đạt, chụp đủ 11 ảnh màn hình điện thoại |
| `AntialiasingSettingRegression.Run` | TC-20 | 01/12, `6dda66a` | Đạt |
| `AudioSubtitleSettingRegression.Run` | TC-19 | 01/12, `6dda66a` | Đạt |
| `PauseMenuSessionRegression.Run` | Menu tạm dừng | 01/12, `6dda66a` | Đạt |
| `SaveProgressRegression.Write`, `.Read` | TC-13, TC-20 | 01/12, `6dda66a` rồi `5432f4c` | Lần đầu `.Read` không đạt; sau khi sửa bài kiểm thì đạt |

: Kết quả các bài kiểm thử tự động đã chạy

Lần chạy đầu của `SaveProgressRegression.Read` báo lỗi `AI timers/lights lost`. Nhóm tìm ra nguyên nhân nằm ở bài kiểm, không phải ở game. Một bản sửa lỗi lái xe ở Đêm 2 đã thêm luật cho người theo dõi trở về chỗ cũ khi người chơi đã qua phần mở đầu, nhưng bản lưu mẫu của bài kiểm vẫn đặt người chơi trong phòng với người theo dõi đang tìm kiếm. Nhóm sửa bài kiểm theo luật mới bằng một pull request riêng, sau đó cả hai bước ghi và đọc đều đạt.

Các bài `NightOneWalkSmoke.Run`, `CameraMotionRegression.Run`, `VietnameseKeysRegression.Run`, `BatchBReplyRegression.Run`, `StealthRegression.Run` và `OnlineServicesRegression.Run` có trong repo nhưng chưa có kết quả chạy được lưu lại trong đợt này, nên chưa ghi vào bảng.

### Kết quả kiểm tay

Bản dựng nộp cuối kỳ dựng từ commit `d86efaa` ngày 03/12 bằng Unity 6000.3.26f1, phát hành ở `windows-quang-140-pr221-d86efaa`. Bản này gộp nhánh tổng hợp ngày 02/12 vào nhánh chính: thay mẫu cô Liên, bỏ bộ tay góc nhìn thứ nhất và giữ các bản sửa đã có trên nhánh chính. Mã SHA-256 tính trên máy dựng khớp với mã GitHub tính cho tệp đã tải lên. Mở ở chế độ cửa sổ, game chạy 90 giây, vào tới Đêm 1 và ghi được sự kiện đặt máy ở nhà xe, không phát sinh exception nào. Các bản dựng trước, từ commit `1bee92c` ngày 03/12 và `1de9bed` ngày 01/12, cũng đã được mở tới Đêm 1. Trên bản dựng kiểm tổng `kiem-tong-2026-12-02`, game chạy 60 giây không phát sinh exception nào. Với chức năng gửi thống kê, bản dựng trỏ tới máy chủ triển khai gửi sự kiện `n1.parking` lên máy chủ và nhận HTTP 200, sau đó rút đồng ý và nhận HTTP 204 khi máy chủ xóa dữ liệu của hồ sơ thử. Đây mới là một phần của TC-16, chưa kiểm phần xem sự kiện trên trang quản trị.

Các test case kiểm tay còn lại chưa chạy đủ theo các bước trong `docs/test-case.md`. Lượt chơi liền từ Đêm 1 tới hết Đêm 3 trên bản dựng nộp đang làm.

Ngoài Windows, nhóm có thêm hai bản dựng chơi thử. Bản Linux dựng từ commit `8c5348a` được chạy trên một máy Arch Linux thật ngày 30/11: game vào được Đêm 1 ở hẻm 12, bảng số liệu F3 ghi 58 FPS, tường, cửa cuốn và xe máy hiện đúng vật liệu. Lỗi mô hình hiện thành khối màu hồng ở bản Linux đầu tháng 11 không còn xuất hiện sau bản sửa thiết lập đồ họa ngày 04/11; nhóm chưa xác nhận nguyên nhân gốc qua nhật ký của bản lỗi. Bản macOS dựng từ commit `53d25cc` là một bản chung cho cả máy Mac chip Intel và chip Apple. Ngày 01/12, bản này được tải lại từ trang phát hành, đối chiếu SHA-256 thấy khớp, rồi chạy trên một máy Mac chip M2 có 8 GB RAM: qua màn cảnh báo, vào menu, vào hẻm Đêm 1, đổi chất lượng đồ họa từ mức cao xuống mức thấp và thoát bình thường. Ở mức thấp với độ phân giải 1280x720, năm lần đo, mỗi lần 10 giây, cho trung vị 77,3 FPS.

Ngày 03/12, nhóm kiểm trang quản trị và API kiểm bằng chứng trên máy chủ thật bằng một tài khoản quản trị riêng cho lượt kiểm. Thêm một mã băm thử thì bằng chứng tương ứng được chấp nhận, xóa mã rồi gửi lại thì bị từ chối; hạ giới hạn lượt gửi sai có hiệu lực ngay ở lần gửi kế tiếp, và lịch sử gửi xếp lần mới nhất lên trước (TC-28). Gửi bằng chứng sai 5 lần liên tiếp thì lần thứ sáu bị chặn với mã 429 kèm thời gian chờ (TC-33). Đăng nhập sai mật khẩu 5 lần thì lần nhập đúng ngay sau đó vẫn bị chặn, thông báo lỗi giống hệt khi nhập một email không có tài khoản, và tài khoản không tự khóa hoặc tự xóa được chính mình; nhóm chưa chờ hết 15 phút để kiểm lúc hết chặn (TC-22). Hai tệp CSV xuất ra có BOM UTF-8 hợp lệ và số liệu tổng hợp khớp bảng điều khiển, nhưng tệp sự kiện chưa có dữ liệu để kiểm chữ tiếng Việt (TC-26). Sau lượt kiểm, cấu hình câu đố được trả về như ban đầu và tài khoản thử đã bị xóa.

### Lỗi tìm được và đã sửa

Nhóm theo dõi lỗi bằng issue trên GitHub. Mỗi lỗi một issue, kèm tọa độ trên bảng F3 và ảnh chụp. Tính đến đêm 02/12 có 41 issue lỗi (gắn nhãn `loại: lỗi` hoặc có tiêu đề bắt đầu bằng `[Lỗi]`), đã đóng 36. Năm issue còn mở:

- Ráp kệ ở Đêm 2, dây sạc trong phòng 7 và quán cơm ở Đêm 2: bản sửa đã ở nhánh chính, đang chờ kiểm trên bản dựng nộp.
- Bộ gõ tiếng Việt làm kẹt phím di chuyển và FPS thấp trong cảnh tả thực: chưa có kết quả kiểm lại.

Khi đối chiếu commit của bản dựng nộp với các bản phát hành trước, nhóm phát hiện bản sửa lỗi người chơi bị kẹt sau khi xuống xe ở Đêm 2 và Đêm 3 chỉ nằm trên nhánh riêng dùng để dựng một bản tổng hợp, chưa qua pull request. Nhóm đưa phần mã và vật liệu của bản sửa vào nhánh chính bằng một pull request riêng, giữ nguyên cảnh của nhánh chính, trước khi dựng lại bản nộp.

### Chơi thử kín

Buổi chơi thử kín với người ngoài nhóm chưa tổ chức được, nên chưa có biên bản. Các bản chơi thử `preview-2026-11-25` và `preview-2026-11-28` đã phát hành để chuẩn bị cho buổi này.

### Giới hạn

Bản dựng nộp mới được mở thử trên một máy Windows. Chưa đo FPS trên máy cấu hình thấp, chưa kiểm luồng gửi bằng chứng câu đố từ game tới máy chủ thật (TC-18), và chưa thử với bộ gõ tiếng Việt đang bật (TC-03). Bản Linux chưa thử chế độ đồ họa dự phòng, còn bản macOS dựng từ một commit cũ hơn bản nộp và chưa thử trên máy Mac chip Intel.

## 6. Triển khai

<!-- Người viết: Quang. Cập nhật sau khi máy ảo Azure được tạo và chạy: tên miền thật, kết quả 7 bước kiểm ở docs/deploy-azure.md. -->

Máy chủ, trang quản trị và website câu đố chạy trên một máy ảo Linux bằng Docker Compose với ba container: proxy ngược Caddy, máy chủ API và PostgreSQL. Chỉ Caddy mở cổng 80 và 443 ra ngoài; Caddy tự xin chứng chỉ HTTPS, phục vụ trang quản trị ở đường dẫn `/admin/` và website câu đố ở đường dẫn gốc, rồi chuyển các yêu cầu `/api/` sang máy chủ API. Nhóm chọn Azure làm nhà cung cấp máy ảo.

Khi chuẩn bị triển khai, nhóm phát hiện một lỗi chỉ xuất hiện sau proxy: mã giới hạn tần suất lấy địa chỉ IP trực tiếp từ kết nối, nên sau Caddy mọi người chơi mang cùng một địa chỉ và một người vượt giới hạn có thể chặn cả nhóm. Nhóm xử lý bằng cách bật đọc địa chỉ IP gốc từ tiêu đề chuyển tiếp của proxy trong cấu hình Compose; cách này an toàn vì máy chủ API không mở cổng ra ngoài.

Hệ thống được triển khai tại `https://3gio12.qivarn.id.vn` trên máy ảo Azure `vm-3gio12` (`Standard_B2als_v2`, Ubuntu) ở khu vực `koreacentral`. Ngày 01/12/2026, kết quả kiểm bằng Docker Compose cho thấy hai container `api` và `caddy` đã chạy 19 giờ, còn `postgres` đang chạy và ở trạng thái `healthy`. Máy có 4 GB RAM, trong đó khoảng 3 GB khả dụng. Website câu đố trả HTTP 200 qua HTTPS với chứng chỉ hợp lệ do Let's Encrypt (YE1) cấp, hết hạn ngày 28/02/2027. Đường dẫn `/admin/` trả HTTP 200 cho trang quản trị. Theo cấu hình định tuyến, người chưa đăng nhập được chuyển đến màn hình đăng nhập. API `/api/admin/auth/me` trả HTTP 401 khi yêu cầu không có cookie phiên.

API thống kê trả HTTP 200 cho lô thử gồm một sự kiện. Phản hồi xác nhận một sự kiện được chấp nhận, không có sự kiện trùng hoặc bị từ chối. Yêu cầu xóa thống kê cho mã cài đặt thử được gửi ngay sau đó và trả HTTP 204. Ngày 03/12, nhóm kiểm thêm đăng nhập, quản lý câu đố và xuất CSV sau đăng nhập trên máy chủ thật; kết quả ở mục 5. Nhóm chưa kiểm giới hạn tần suất theo địa chỉ IP từ hai mạng khác nhau, luồng chạy trọn từ game tới máy chủ thật và việc khởi động lại máy ảo.
