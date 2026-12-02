# Màn hình chính Máy Ngân Đêm 2–3 (#178)

Nguồn kiểm: `491bfc0`, dựng trên nhánh PR #188 (`7d9b3d1`) theo phân công. Unity 6000.3.26f1 / Apple M2 / RAM 8 GB / macOS 15.7.4. Các lượt dùng THREEGIO12_DATA_ROOT mới riêng, không dùng bản lưu cá nhân.

## Đối chiếu giao diện

| Đêm 1 — PhonePrototype hiện có | Đêm 2 — màn hình chính mới |
|---|---|
| ![Đêm 1](n1-phone.png) | ![Đêm 2](n2-home.png) |

Dùng lại ảnh nền `Scenes/phong-tro`, icon Tíc/Nimbo và bố cục bốn cột; các app khác dùng ô bo góc và nét trắng theo kiểu DrawIcon. Nội dung app vẫn là các HUD hiện có, chưa chuyển toàn bộ N2/N3 sang UI Toolkit. Máy của bạn và màn buổi sáng N2 ngoài phạm vi lưới mới này.

Mở Máy Ngân buổi tối N2 hoặc N3 vào màn hình chính; chuột hoặc mũi tên/WASD chọn app, Enter mở. Bấm “Màn hình chính”/thanh dưới máy hoặc Backspace để về; Máy tính dùng Home để về, giữ Backspace xóa. Esc vẫn cất máy. A/D trong app giữ phím tắt chuyển mục cũ. N3 buổi sáng chỉ có app Tin nhắn được phép như trước.

- [Câu hỏi dài xuống dòng trong cột trả lời](n2-evening-messages.png)
- [Bộ nhớ](n2-storage.png)
- [Màn hình chính N3, gồm pin](n3-home.png)
- [Dãy số](n3-stranger.png), [Trang cá nhân](n3-profile.png)

## Kiểm giao diện

`NightPhoneUiRegression.Run`, Editor có đồ họa: `PHONE_UI_REVIEW_INPUT_DEVICE PhoneUiReviewKeyboard owned=True`, `NIGHT_PHONE_UI_KEYBOARD_CAPTURE_PASSED`, exit 0. Mở rộng bài hiện có để kiểm:

- Các bước chọn câu trả lời số phòng của #188: Enter khi chưa chọn không gửi, mũi tên chỉ chọn, Space không gửi, Enter sau chọn mới gửi.
- N2 mở màn hình chính; mũi tên + Enter mở Bộ nhớ, giữ tác động sawStorage. Chỉ mở home không đánh dấu tin nhắn đã đọc. Backspace về home, mở Tin nhắn không tự gửi Q6.
- Chuột Input System mô phỏng mở app Ảnh (sawPhotos), bấm thanh dưới máy về home; đóng/mở lại vẫn vào home.
- N3 mở home; chọn Dãy số bằng phím không tự bỏ chặn. Enter trong app mới bỏ chặn; D đổi sang Trang cá nhân như trước.

Các lượt phát triển kiểm chuột trước đó thất bại; bản cuối lấy kích thước/tọa độ từ Update của runtime thay vì Screen ở EditorApplication.update trên Retina. Log FAIL giữ riêng, không đổi thành PASS. Thiết bị chuột kiểm được tháo khi kết thúc, bàn phím Windows mượn của hook không bị tháo.

Ảnh là Game View từ bài kiểm có seed trạng thái, không phải chơi tay hoặc video xuyên ba đêm. Clock/đoạn phụ đề ở N3 có thể còn từ báo thức do chuyển trạng thái nhanh; không dùng ảnh để xác nhận diễn biến tự nhiên. Chưa thử Windows/IME hoặc chuột vật lý. Log còn lỗi SearchDatabase khởi động đã biết.

## Hồi quy truyện trên cùng mã

| Bài | Kết quả |
|---|---|
| NightTwoEveningRegression.Run, REQUIRE_EVENING_MODELS=1 | NIGHT_TWO_EVENING_REAL_MODELS_CONFIRMED_NO_FIXTURES; NIGHT_TWO_EVENING_PASSED; exit 0 |
| NightThreeEndingRegression.Run | NIGHT_THREE_REAL_DESK_INTERACTION_PASSED; NIGHT_THREE_ENDING_REGRESSION_PASSED; exit 0 |

Hai lượt này dùng batchmode/nographics và dữ liệu riêng. Lượt Evening thông thường trước đó cũng đạt, nhưng chỉ lượt bật REQUIRE_EVENING_MODELS xác nhận không thêm fixture. Các kiểm có seed không thay lượt chơi tay Windows của Thắng/#140 hoặc kiểm tải lại bản Mac #127.

## Đồng bộ main ngày 01/12

Đã ghép `main@1de9bed` (gồm #186–#188, #191, #193 và #189) ở `44368f5`, không xung đột. #192 không còn phải chờ các PR nền. NightPhoneUiRegression.Run có đồ họa đạt NIGHT_PHONE_UI_KEYBOARD_CAPTURE_PASSED, exit 0; NightTwoEveningRegression.Run với REQUIRE_EVENING_MODELS=1 đạt NIGHT_TWO_EVENING_REAL_MODELS_CONFIRMED_NO_FIXTURES và NIGHT_TWO_EVENING_PASSED, exit 0. Hai lượt dùng dữ liệu mới riêng. Bài Evening mới còn kiểm sự hiện diện các khay món ăn đã thêm trên main.

Bảy ảnh trong thư mục này đã thay bằng lượt UI trên 44368f5, không phải lượt chơi tay. Kết quả Ending ở bảng trên vẫn thuộc 491bfc0, chưa chạy lại Ending trên bản đồng bộ. Chưa xác nhận Windows/IME/chuột vật lý.
