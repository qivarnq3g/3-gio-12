# Tương tác khi chuyển đêm — #167, #168, #170

Nguồn kiểm: `7373a21`, trên main `8c5348a`; Unity 6000.3.26f1, Apple M2, macOS 15.7.4. Các thư mục THREEGIO12_DATA_ROOT riêng, không dùng bản lưu người chơi.

## Lỗi và sửa

NightOneDirector bỏ qua thao tác N1 khi InNightTwo, nhưng NightInteraction vẫn trả caption và giữ collider. Vì vậy các volume cũ vẫn có thể chặn cơ thể hoặc tia nhìn trước khi người chơi nhìn tới điểm tương tác N2, như Start street trước xe bánh mì; Move bag vẫn ở chỗ cũ dù ba lô đã dời.

Khi N2/N3 bắt đầu hoặc nạp lại, NightInteraction trả prompt rỗng và tắt collider gắn trực tiếp trên các volume N1. Lưu trạng thái enabled trước khi tắt và khôi phục khi chơi lại/nạp N1, không bật bừa collider vốn bị tắt. Giữ nguyên collider NightRoomDoor: nó là cửa vật lý còn dùng cho khóa N3; chỉ prompt N1 trên cửa bị ẩn. Không tắt collider bối cảnh hoặc model thật.

Điểm nệm và một số anchor N1 chỉ có BoxCollider, không có renderer. Bind mới của N2 lấy kích thước BoxCollider theo transform (kể cả khi collider N1 đã bị tắt), tránh thu điểm tương tác mới thành khối 0,18 m ở tâm.

## Bài kiểm có ý nghĩa

`NightTransitionInteractionRegression.Run` mở NightOneRealistic, không tạo model thay thế. Bài kiểm:

- Dời ba lô trong N1, sang N2; prompt N1 đều rỗng và volume N1 được tắt, vị trí Move bag cũ không còn collider đó trong OverlapBox.
- Điểm nệm N2 còn kích thước thực; ray theo camera/reach/mask chạm MorningInteraction trên xe bánh mì thật, HandleInput làm chuyển Breakfast → ToStore.
- Flush/Continue N2 và N3 không bật lại volume cũ.
- Cửa vật lý N3 vẫn enabled và không phải trigger khi khóa.
- Chơi mới phục hồi các trạng thái enabled N1 và prompt nệm N1.

Bài có seed điều kiện vào đêm/vị trí để kiểm riêng lifecycle vật lý và đường tương tác; không thay cho chơi tay xuyên ba đêm hoặc video của Thắng/#140. Lỗi khung điện thoại #166 và model phòng #169 nằm ngoài thay đổi này.

## Kết quả

Năm lượt trên `7373a21`, batchmode/nographics, đều **exit 0**:

| Bài | Marker |
|---|---|
| NightTransitionInteractionRegression.Run | NIGHT_TRANSITION_INTERACTIONS_PASSED |
| NightTwoMorningRegression.Write / Read — hai tiến trình | NIGHT_TWO_WRITE_PASSED / NIGHT_TWO_READ_PASSED |
| NightTwoEveningRegression.Run | NIGHT_TWO_EVENING_PASSED |
| NightThreeEndingRegression.Run | NIGHT_THREE_ENDING_REGRESSION_PASSED |

Morning/Evening bật cờ bắt buộc model thật, không fixture. Lượt quầy N3 dùng FBX thật. Log có lỗi SearchDatabase khởi động đã có trên main. Chưa chạy bản sửa này trên Windows hoặc xác nhận bằng video toàn tuyến.
