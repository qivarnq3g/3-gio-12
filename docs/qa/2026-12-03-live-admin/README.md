# L1 — Kiểm admin/API trên máy chủ thật, 03/12/2026

Phúc kiểm lúc khoảng 00:28–00:34 (UTC+7), Apple M2/macOS, Google Chrome và API HTTPS tại `https://3gio12.qivarn.id.vn`. Theo [phân công của Quang tại #33](https://github.com/qivarnq3g/3-gio-12/issues/33#issuecomment-7352707869), ưu tiên trước #211. Nhánh tài liệu bắt đầu từ main `667b516`; chưa xác định commit máy chủ đang triển khai, không suy diễn phiên bản live từ commit tài liệu.

Kết quả HTTP được ghi từ yêu cầu thật trong [results.json](results.json), chỉ giữ trạng thái, điều kiện đối chiếu và giới hạn kiểm. Không đưa tài khoản, mật khẩu, UUID cài đặt, mã băm, nội dung lịch sử hoặc dữ liệu người chơi vào bằng chứng công khai. CSV gốc giữ riêng ngoài repo.

| Hàng | Kết quả và phạm vi |
|---|---|
| TC-22 | Chưa kiểm đủ: phiên được cấp hoạt động, tạo tài khoản thử 201, đăng nhập thử 200; sai 5 lần đều 401, mật khẩu đúng ngay sau đó vẫn 401. Lỗi giống email thử không tồn tại. Cả tài khoản thử và được cấp đều bị từ chối tự khóa/xóa (409). Chưa đo hết thời hạn 15 phút trước khi xóa tài khoản thử, nên chưa ghi Đạt toàn hàng. |
| TC-28 | Đạt qua API live: thêm SHA-256 của `tc-28` với ghi chú quy định, gửi được accepted; xóa rồi gửi với UUID mới được rejected. Sau 3 lần sai dưới cấu hình cũ, đổi giới hạn thành 3: lần kế tiếp bị 429. Lịch sử sắp xếp thời điểm/ID giảm dần. Đây là thao tác API có kiểm soát, không thay lượt chơi game hay kiểm thao tác biểu mẫu bằng tay. |
| TC-33 | Đạt qua API live: UUID mới gửi hash của `sai` 5 lần, cách nhau 3 giây, rejected và lượt còn lại 4, 3, 2, 1, 0. Lần thứ sáu gửi hash đúng trả 429, Retry-After 3584 giây và thông báo tiếng Việt chứa thời gian chờ. |
| TC-26 | Chưa kiểm đủ: summary/events đều 200, UTF-8 BOM hợp lệ; mở trực tiếp hai tệp bằng Apple Numbers, máy không có Excel. Summary có 4 cột, events có 19 cột. Số dòng summary khớp cấu trúc dashboard và người chơi/phiên/tổng thời gian khớp cùng khoảng 30 ngày kết thúc tại thời điểm kiểm. Events chỉ có tiêu đề, chưa có dữ liệu hoặc chữ tiếng Việt để xác minh nhập bảng tính và đối chiếu dữ liệu thực. Không đồng nhất số dòng summary với số người chơi vì mỗi dòng là một chỉ số. |
| TC-24 | Chưa kiểm đủ: lượt này trước 06:00. Theo yêu cầu, cần kiểm lại sau 06:00 khi Thắng/Tiên chơi ZIP chốt, đổi khoảng ngày và đối chiếu người chơi, phiên, thời gian, từng đêm, kết thúc, nơi bị bắt. Không tạo sự kiện giả. |

## Dọn dữ liệu và khôi phục

Ban đầu câu đố đang tắt, giới hạn 5 lần sai/60 phút. Để kiểm luồng, thêm mã thử rồi bật tạm. Khi kiểm xóa hash cuối cùng, cần thêm một hash hỗ trợ riêng vì API bảo vệ không cho xóa hash cuối khi câu đố bật. Cả hai hash do lượt kiểm tạo đều được xóa. Sau cùng, GET cấu hình xác nhận trạng thái tắt, giới hạn 5/60 và tập mã băm giống hệt ban đầu. Tài khoản thử đã xóa (204); tài khoản được cấp giữ phiên đăng nhập hợp lệ. Lịch sử gửi thử là dữ liệu kiểm thật, không phải telemetry game.

Ảnh dưới chụp giao diện live sau khôi phục; chỉ dùng chứng minh cấu hình cuối, không thay log HTTP cho các bước trước. Vùng lịch sử và nội dung có thể chứa định danh đã được ẩn trong DOM trước khi chụp, ảnh chỉ lấy vùng nội dung trang.

![Cấu hình live sau khôi phục: tắt, 5 lượt sai trong 60 phút](puzzle-restored.png)

#8 và #33 tiếp tục mở. Các hàng khác trong bảng test để Tiên cập nhật. Phần chưa kiểm ở TC-22/24/26 phải bổ sung bằng chứng thật trước khi chốt toàn bộ nghiệm thu.
