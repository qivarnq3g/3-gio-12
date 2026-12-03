# Test case cho 14 yêu cầu chức năng

Cập nhật kết quả #8 ngày 02/12/2026 bởi Phúc. Yêu cầu chức năng (YC) đánh số theo mục 1.4 của docs/thiet-ke/thuyet-minh.md. Kết quả dưới đây phân biệt kiểm tự động trên mã nguồn, kiểm tay ZIP và kiểm máy chủ triển khai; không ghi Đạt cho mục chưa thực hiện.

**Nguồn kiểm tự động:** 523d7a1644fb7af694301f57c01ad77a4d94e2f6, cùng commit Git tag của [ZIP tham chiếu windows-tong-hop-2026-12-02](https://github.com/qivarnq3g/3-gio-12/releases/tag/windows-tong-hop-2026-12-02). Đây chưa phải xác nhận ZIP chốt theo yêu cầu mới 08586ec ở #140.

**Máy chạy:** Apple M2/macOS, .NET 10.0.201 + PostgreSQL Docker, Node 24.15.0. [E1/E2/E3 và giới hạn](qa/2026-12-02-test-results/README.md).

**Lượt mở ZIP trên Windows, 02/12/2026 (Tiên):** `3gio12-windows-tong-hop.zip`, commit `523d7a1644fb7af694301f57c01ad77a4d94e2f6`. SHA-256 của tệp tải về khớp Release (`994bf8a9e3a699874fda15d6b9448c28e8991c0a709586a6412b591ecc5bf746`). Đã giải nén và mở `3gio12.exe` với thư mục dữ liệu thử riêng. Game hiện cảnh báo nội dung rồi tới màn hỏi gửi thống kê; lượt kiểm dừng tại màn này, trước khi vào Đêm 1. Log khởi động ghi 9 cảnh báo NavMesh, chưa xác nhận lỗi kẹt tiến độ.

**Chưa kiểm trong lượt #33:** Chơi xuyên Đêm 1–3, tắt báo thức, mở/cất điện thoại, ráp kệ, bật đèn, mua cơm, Thoát/Tiếp tục và bộ gõ tiếng Việt. Chưa kiểm ZIP chốt `08586ec` theo #140 và chưa xác minh sự kiện trên máy chủ triển khai.

## 1. Cách chạy

| Nhóm | Lệnh | Máy cần |
|---|---|---|
| Máy chủ | `dotnet test` trong `server/` | Docker Desktop đang chạy (test dùng PostgreSQL trong container) |
| Trang quản trị | `npm test` trong `admin/` | Node.js |
| Game, bài kiểm trong Unity | `Unity.exe -batchmode -projectPath game -executeMethod <Lớp>.<Hàm> -logFile <tệp>` | Máy chạy được Unity; dùng `THREEGIO12_DATA_ROOT` trỏ thư mục tạm để không đè dữ liệu lưu thật |
| Game, kiểm tay | Chơi bản dựng Windows | Bản chơi thử mới nhất |

Cặp bài `SaveProgressRegression.Write` và `.Read` chạy hai lần, mỗi lần một tiến trình Unity, cùng một thư mục dữ liệu thử.

## 2. Test case của game

| Mã | YC | Cách kiểm | Các bước | Kết quả mong đợi | Kết quả |
|---|---|---|---|---|---|
| TC-01 | 1 | Tay | Đi và chạy trong phòng, đi vào tường và cửa đóng; cúi để đi dưới vật thấp rồi thử đứng khi còn bên dưới; nhìn vào cửa, bấm E để mở, đi qua rồi đóng | Không xuyên tường hay cửa đóng; còn dưới vật thấp thì giữ cúi; thấy gợi ý E khi nhìn cửa; đứng giữa lối cửa thì không đóng được | Chưa kiểm — cần lượt Windows/máy chủ thật của #33. |
| TC-02 | 1 | Tự động | `PlayerTestSmoke.Run`; `CameraMotionRegression.Run` | Bài kiểm thoát mã 0 | Chưa kiểm — chưa chạy đủ các bài Unity đã nêu trên nguồn 523d7a1. |
| TC-03 | 1 | Tay và tự động | Bật bộ gõ tiếng Việt (EVKey, kiểu Telex), mở game, giữ W rồi nhấn thêm A, S hoặc D. Tự động: `VietnameseKeysRegression.Run` | Nhân vật đi đúng hướng, không kẹt phím. Ghi chú: issue #60 báo lỗi này và đang mở; kết quả test phải ghi rõ đã thử với bản dựng nào | Chưa kiểm EVKey/UniKey trên Windows; không suy ra từ kiểm logic. |
| TC-04 | 2 | Tay | Chơi Đêm 1 từ đầu tới hết: nhặt vật chứng, đi qua các khu vực, qua các checkpoint | Hoàn thành được Đêm 1; vật chứng đã nhặt xuất hiện trong sổ tay; khu vực mới mở đúng lúc theo kịch bản | Chưa kiểm — cần lượt Windows/máy chủ thật của #33. |
| TC-05 | 2 | Tự động | `NightOneSmoke.Run`, `NightOneWalkSmoke.Run` | Thoát mã 0; lần lượt NIGHT_ONE_RUNTIME_VALIDATION_PASSED và NIGHT_ONE_WALK_REVIEW_PASSED | Chưa kiểm — chưa chạy đủ các bài Unity đã nêu trên nguồn 523d7a1. |
| TC-06 | 3 | Tay | Bấm 1 để mở điện thoại thứ nhất, 2 để chuyển sang điện thoại thứ hai; đọc tin nhắn, xem ảnh, nghe ghi âm; trả lời bằng một lựa chọn | Tin nhắn hiện đúng lô và đúng giờ; lựa chọn được ghi nhận; điện thoại đang mở thì nhân vật và camera đứng yên | Chưa kiểm — cần lượt Windows/máy chủ thật của #33. |
| TC-07 | 3 | Tay | Chơi cùng một đoạn hai lần, mỗi lần chọn khác nhau ở một câu trả lời quan trọng | Diễn biến hoặc câu thoại sau đó khác nhau đúng theo kịch bản | Chưa kiểm — cần lượt Windows/máy chủ thật của #33. |
| TC-08 | 3 | Tự động | `BatchBReplyRegression.Run` | Thoát mã 0 | Chưa kiểm — chưa chạy đủ các bài Unity đã nêu trên nguồn 523d7a1. |
| TC-09 | 4 | Tay | Làm theo 5 bước "Chơi thử trước khi duyệt" trong `docs/game/stealth-and-chase.md`: bị phát hiện, chạy tới chỗ nấp, đứng yên ngoài tầm nhìn 8 giây, bị bắt đủ ba lần | Thoát được khi đứng yên đủ 8 giây ngoài tầm nhìn; bị bắt lần 1 và 2 thì về chỗ nấp gần nhất kèm hình phạt; lần 3 reset về đầu hẻm; không bị bắt sau khi đã đặt máy | Chưa kiểm — cần lượt Windows/máy chủ thật của #33. |
| TC-10 | 4 | Tự động | `StealthRegression.Run` | Thoát mã 0 | Chưa kiểm — chưa chạy đủ các bài Unity đã nêu trên nguồn 523d7a1. |
| TC-11 | 5 | Tay | Chơi mới, đi tới phòng 7 và nhắn tin, đợi hơn 2 giây, thoát; mở lại và chọn "Tiếp tục" | Vị trí, góc nhìn, tin nhắn, đồng hồ giữ nguyên như lúc thoát | Chưa kiểm — cần lượt Windows/máy chủ thật của #33. |
| TC-12 | 5 | Tay | Chọn "Chơi lại từ checkpoint"; chọn "Chơi mới" và xác nhận; chọn "Xóa tiến độ" và xác nhận rồi mở lại | Chơi lại về snapshot của checkpoint; chơi mới bắt đầu lại Đêm 1; sau khi xóa không còn mục "Tiếp tục" nhưng cài đặt vẫn còn | Chưa kiểm — cần lượt Windows/máy chủ thật của #33. |
| TC-13 | 5 | Tự động | `SaveProgressRegression.Write` rồi `SaveProgressRegression.Read` | Log có `SAVE_STORAGE_CASES_PASSED`, `SAVE_WRITE_PROCESS_PASSED`, `SAVE_READ_PROCESS_PASSED` | Chưa kiểm — chưa chạy đủ các bài Unity đã nêu trên nguồn 523d7a1. |
| TC-14 | 5 | Tay, trên dữ liệu thử | Làm hỏng tệp lưu chính, mở game; làm hỏng cả tệp dự phòng, mở lại | Hỏng tệp chính thì dùng bản dự phòng; hỏng cả hai thì báo lỗi và cho chọn chơi mới. Không thử trên dữ liệu lưu thật | Chưa kiểm — cần lượt Windows/máy chủ thật của #33. |
| TC-15 | 6 | Tay | Chạy game lần đầu trên máy chưa có dữ liệu; chọn từ chối gửi thống kê; chơi một lúc; xem máy chủ | Game hỏi đồng ý ở lần chạy đầu; từ chối thì máy chủ không nhận sự kiện nào của máy đó | Chưa kiểm đủ — Windows 523d7a1 hiện câu hỏi gửi thống kê ở lần mở đầu; chưa chọn từ chối và chưa đối chiếu máy chủ. |
| TC-16 | 6 | Tay, cần máy chủ chạy bằng Docker | Đồng ý gửi, chơi qua một checkpoint, xem sự kiện trên trang quản trị; rút đồng ý trong Cài đặt | Sau khi rút, hàng đợi trên máy bị xóa và máy chủ xóa mọi sự kiện của mã cài đặt đó | Chưa kiểm — cần lượt Windows/máy chủ thật của #33. |
| TC-17 | 6 | Tự động | `TelemetryDeleteTests` (máy chủ); `OnlineServicesRegression.Run` (game, đã có trên main) | Thoát mã 0 | Chưa kiểm đủ — TelemetryDeleteTests đạt (E1); OnlineServicesRegression chưa chạy trong lượt này. |
| TC-18 | 7 | Tay, cần máy chủ chạy bằng Docker | Đạt kết thúc "Về nhà", mở mục "Gửi bằng chứng", chọn tệp đúng; lặp lại với tệp sai | Tệp đúng thì nhận mã mở khóa và mở kết thúc thật; tệp sai báo số lượt còn lại; tệp không rời khỏi máy (chỉ gửi mã băm) | Ngoài phạm vi game N1–3 (#156); phần API xem TC-32. |
| TC-19 | 8 | Tay | Trong Cài đặt đổi âm lượng, độ nhạy chuột (0,02 đến 0,30), chất lượng đồ họa, bật rồi tắt cảnh báo nội dung; lưu; mở lại game | Âm thanh và độ nhạy đổi ngay; thiết lập còn nguyên sau khi mở lại; xóa tiến độ không xóa cài đặt | Chưa kiểm — cần lượt Windows/máy chủ thật của #33. |
| TC-20 | 8 | Tự động | `AntialiasingSettingRegression.Run`; phần cài đặt trong `SaveProgressRegression` | Thoát mã 0 | Chưa kiểm — chưa chạy đủ các bài Unity đã nêu trên nguồn 523d7a1. |

: Test case của game (YC 1 đến 8)

## 3. Test case của máy chủ và trang quản trị

| Mã | YC | Cách kiểm | Các bước | Kết quả mong đợi | Kết quả |
|---|---|---|---|---|---|
| TC-21 | 9 | Tự động | `AdminAuthTests`, `AdminAccountsTests` (máy chủ); `npm test` (`App.test.tsx`) | Mọi bài kiểm đạt | Đạt tự động — AdminAuthTests/AdminAccountsTests và nhóm đăng nhập/tài khoản E2 (E1/E2). |
| TC-22 | 9 | Tay | Đăng nhập đúng; đăng nhập sai mật khẩu 5 lần liên tiếp rồi thử mật khẩu đúng; tạo tài khoản mới; thử khóa hoặc xóa chính mình | Sai 5 lần thì bị chặn 15 phút kể cả khi nhập đúng; thông báo lỗi không lộ email nào có tài khoản; không khóa hoặc xóa được chính mình | Đạt (API máy chủ thật) — 03/12/2026, Mac/Chrome: tạo/đăng nhập tài khoản thử; sai 5 lần bị chặn cả khi mật khẩu đúng, lỗi giống email không tồn tại. Lượt đo 15 phút: các mốc 0/60/600/890 giây trả 401, mốc 905 giây trả 200 (mốc đo sau lần sai thứ năm và nghỉ 3 giây). Không tự khóa/xóa được cả tài khoản thử và được cấp (409). Đã xóa tài khoản thử; phiên được cấp còn 200. [L1 và thời gian đo](qa/2026-12-03-live-admin/README.md). |
| TC-23 | 10 | Tự động | `AdminDashboardTests.Dashboard_returns_metrics_matching_ingested_events` | Số liệu dashboard khớp sự kiện đã gửi | Đạt tự động — nhóm AdminDashboardTests, gồm số liệu sau nạp sự kiện (E1). |
| TC-24 | 10 | Tay | Gửi vài sự kiện từ game, mở dashboard, đổi khoảng thời gian | Hiện số người chơi, số phiên, thời gian chơi, số người bắt đầu và hoàn thành từng đêm, kết thúc, nơi bị bắt; lọc theo thời gian đúng | Chưa kiểm đủ — 03/12/2026 lúc 10:33–10:35, Mac/Chrome, máy chủ thật: đã có sự kiện; dashboard/CSV khớp ở hai khoảng ngày, các thẻ số liệu và tiến độ đêm khớp API khi đổi bộ lọc 7/90/30 ngày. Thiếu session_ended, ending_reached, player_caught và dữ liệu đủ cả 3 đêm; chưa xác minh nguồn ZIP chốt. [L1 và ảnh đã ẩn số liệu](qa/2026-12-03-live-admin/README.md). |
| TC-25 | 11 | Tự động | `AdminDashboardTests.Export_summary_returns_csv_with_utf8_bom`, `Export_events_returns_csv_with_utf8_bom`, `Export_unknown_dataset_answers_400` | Mọi bài kiểm đạt | Đạt tự động — ba ca xuất CSV đã nêu (E1). |
| TC-26 | 11 | Tay | Xuất CSV số liệu tổng hợp và CSV sự kiện, mở bằng Excel | Chữ tiếng Việt hiển thị đúng; số dòng khớp dashboard | Chưa kiểm đủ — 03/12/2026 lúc 10:33–10:35: hai CSV live có dữ liệu, UTF-8 BOM hợp lệ; mở bằng Apple Numbers, số hàng/cột khớp tệp CSV. Tính lại chỉ số từ events và đối chiếu mọi dòng summary với dashboard cùng khoảng đều khớp. Nội dung chỉ có ASCII, chưa có chữ tiếng Việt để kiểm tiêu chí hiển thị. [L1](qa/2026-12-03-live-admin/README.md). |
| TC-27 | 12 | Tự động | `AdminPuzzlesTests` | Mọi bài kiểm đạt | Đạt tự động — AdminPuzzlesTests (E1). |
| TC-28 | 12 | Tay | Thêm một mã băm hợp lệ rồi gửi qua API kiểm bằng chứng (luồng game ngoài phạm vi N1–3); xóa mã băm rồi gửi lại; hạ giới hạn lượt gửi; xem lịch sử gửi | Mã vừa thêm được chấp nhận, xóa rồi thì bị từ chối; giới hạn mới áp dụng cho lần gửi kế tiếp; lịch sử hiện mới nhất trước | Đạt (API máy chủ thật) — 03/12/2026, Mac/Chrome: thêm mã thử → accepted; xóa → rejected; hạ giới hạn 5 xuống 3 sau 3 lần sai → lần kế tiếp 429; lịch sử mới nhất trước. Đã xóa toàn bộ mã thử, trả trạng thái tắt và giới hạn 5/60 về ban đầu. [L1 và ảnh](qa/2026-12-03-live-admin/README.md). |
| TC-29 | 13 | Tự động | `TelemetryBatchTests`, `TelemetryRateLimitTests` | Mọi bài kiểm đạt (gồm: lô tối đa 100 sự kiện, sự kiện trùng chỉ lưu một lần, sự kiện sai bị loại riêng, thân yêu cầu trên 256 KiB trả 413) | Đạt tự động — TelemetryBatchTests/TelemetryRateLimitTests (E1). |
| TC-30 | 13 | Tay | Tắt mạng, chơi một đoạn, bật mạng lại | Sự kiện nằm trong hàng đợi và được gửi sau khi có mạng; việc chơi không bị ảnh hưởng khi mất mạng | Chưa kiểm — cần lượt Windows/máy chủ thật của #33. |
| TC-31 | 13 | Tay, xem cơ sở dữ liệu | Mở bảng `telemetry_events` sau khi gửi thử | Các cột đúng như `docs/thiet-ke/database-design.md`; không có tên, email hay địa chỉ IP của người chơi | Chưa kiểm — cần lượt Windows/máy chủ thật của #33. |
| TC-32 | 14 | Tự động | `PuzzleSubmissionTests` | Mọi bài kiểm đạt (gồm: đúng thì nhận mã mở khóa và không tốn lượt, sai thì tốn một lượt, hết lượt thì trả 429 kể cả khi tệp đúng) | Đạt tự động — PuzzleSubmissionTests, gồm giới hạn lượt gửi (E1). |
| TC-33 | 14 | Tay | Gửi bằng chứng sai 5 lần liên tiếp rồi gửi bằng chứng đúng | Lần thứ sáu bị chặn và báo thời gian chờ; mặc định 5 lần sai trong 60 phút; quản trị viên đổi được | Đạt (API máy chủ thật) — 03/12/2026, 5 lần sai cách nhau 3 giây: rejected, lượt còn lại 4→0; lần thứ sáu gửi đúng trả 429, Retry-After 3584 giây và thông báo thời gian chờ. Cấu hình 5 lần/60 phút, đổi giới hạn đã kiểm ở TC-28. [L1](qa/2026-12-03-live-admin/README.md). |

: Test case của máy chủ và trang quản trị (YC 9 đến 14)

## 4. Độ phủ

Bảng 4.1 cho biết mỗi YC có bao nhiêu test case, và loại kiểm.

| YC | Số test case | Có bài tự động | Có kiểm tay |
|---|---|---|---|
| 1 | 3 | Có | Có |
| 2 | 2 | Có | Có |
| 3 | 3 | Có | Có |
| 4 | 2 | Có | Có |
| 5 | 4 | Có | Có |
| 6 | 3 | Có | Có |
| 7 | 1 | Chưa có bài riêng cho phần game; phần máy chủ nằm ở TC-32 | Có |
| 8 | 2 | Có | Có |
| 9 | 2 | Có | Có |
| 10 | 2 | Có | Có |
| 11 | 2 | Có | Có |
| 12 | 2 | Có | Có |
| 13 | 3 | Có | Có |
| 14 | 2 | Có | Có |

: Độ phủ test case theo yêu cầu chức năng

## 5. Phạm vi và điều chưa kiểm

- E1: 89/89 bài máy chủ đạt; E2: 25/25 bài giao diện quản trị đạt, build production đạt. Các kết quả chỉ thuộc commit 523d7a1 và môi trường trong hồ sơ E1/E2.
- 6 test case tự động đã có đủ kết quả theo các bài nêu trong hàng: TC-21, TC-23, TC-25, TC-27, TC-29, TC-32. TC-17 mới đạt phần máy chủ, chưa đủ cả hàng.
- TC-18 ngoài phạm vi chơi N1–3 theo #156; vẫn kiểm API ở TC-32. Chưa kiểm tay Windows, trình duyệt nối máy chủ thật hay đầy đủ thao tác của các hàng còn lại.
- Đã đọc nguồn: BatchBReplyRegression kiểm nhánh tin B theo trạng thái đã trả lời/gọi; NightOneWalkSmoke kiểm đi cầu thang, tạm dừng và điện thoại trên NightOneGraybox, không chơi trọn N1; CameraMotionRegression chỉ kiểm độ ổn định landing dip theo bước thời gian, không phủ hết YC 1. Đọc mã không được tính là đã chạy bài.
- OnlineServicesRegression đã có trên main; đánh giá transport/rút đồng ý cần nhánh Windows, không lấy kết quả Mac thay thế.
- Khi có lượt #33, cập nhật đúng tên ZIP chốt, commit, ngày, người chạy và điểm đã tới. Không chuyển Chưa kiểm thành Đạt chỉ dựa vào việc sửa lỗi đã gộp.
