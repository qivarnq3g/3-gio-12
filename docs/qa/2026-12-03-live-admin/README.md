# L1 — Kiểm admin/API trên máy chủ thật, 03/12/2026

Phúc kiểm từ khoảng 00:28, bổ sung đo khóa tài khoản tới khoảng 00:54 (UTC+7), Apple M2/macOS, Google Chrome và API HTTPS tại `https://3gio12.qivarn.id.vn`. Theo [phân công của Quang tại #33](https://github.com/qivarnq3g/3-gio-12/issues/33#issuecomment-7352707869), ưu tiên trước #211. Nhánh tài liệu bắt đầu từ main `667b516`; chưa xác định commit máy chủ đang triển khai, không suy diễn phiên bản live từ commit tài liệu.

Kết quả HTTP được ghi từ yêu cầu thật trong [results.json](results.json), chỉ giữ trạng thái, điều kiện đối chiếu và giới hạn kiểm. Không đưa tài khoản, mật khẩu, UUID cài đặt, mã băm, nội dung lịch sử hoặc dữ liệu người chơi vào bằng chứng công khai. CSV gốc giữ riêng ngoài repo.

| Hàng | Kết quả và phạm vi |
|---|---|
| TC-22 | Đạt qua API live: phiên được cấp hoạt động, tạo/đăng nhập tài khoản thử đạt; sai 5 lần bị chặn kể cả khi mật khẩu đúng, lỗi giống email không tồn tại. Cả tài khoản thử và được cấp bị từ chối tự khóa/xóa (409). Lượt đo bổ sung xác nhận còn khóa trước 15 phút và đăng nhập được sau 15 phút; đã xóa tài khoản thử (204). |
| TC-28 | Đạt qua API live: thêm SHA-256 của `tc-28` với ghi chú quy định, gửi được accepted; xóa rồi gửi với UUID mới được rejected. Sau 3 lần sai dưới cấu hình cũ, đổi giới hạn thành 3: lần kế tiếp bị 429. Lịch sử sắp xếp thời điểm/ID giảm dần. Đây là thao tác API có kiểm soát, không thay lượt chơi game hay kiểm thao tác biểu mẫu bằng tay. |
| TC-33 | Đạt qua API live: UUID mới gửi hash của `sai` 5 lần, cách nhau 3 giây, rejected và lượt còn lại 4, 3, 2, 1, 0. Lần thứ sáu gửi hash đúng trả 429, Retry-After 3584 giây và thông báo tiếng Việt chứa thời gian chờ. |
| TC-26 | Chưa kiểm đủ: lượt bổ sung 10:33–10:35 đã xuất dữ liệu thật, mở hai CSV bằng Apple Numbers, số hàng/cột khớp tệp CSV. Tính lại chỉ số từ events và đối chiếu mọi dòng summary với dashboard cùng khoảng đều khớp; UTF-8 BOM hợp lệ. Dữ liệu chỉ có ASCII, chưa có chữ tiếng Việt để xác minh tiêu chí hiển thị. Không đồng nhất số dòng summary với số người chơi vì mỗi dòng là một chỉ số. |
| TC-24 | Chưa kiểm đủ: đã kiểm lại sau 06:00, đối chiếu dữ liệu hiện có và các bộ lọc ngày. Thiếu sự kiện kết thúc phiên, kết thúc game, bị bắt và dữ liệu đủ cả 3 đêm; chưa xác minh mã cài đặt thuộc ZIP chốt. Không tạo sự kiện giả. |

Lượt đối chiếu bổ sung lúc 00:40: [export-audit.json](export-audit.json) dùng cùng mốc kết thúc cho dashboard và CSV, với hai khoảng hôm nay theo UTC+7 và 30 ngày. Tính lại chỉ số từ các dòng CSV và đối chiếu mọi dòng summary; kết quả khớp trên tập sự kiện rỗng. Điều này chỉ xác nhận xuất/lọc không lỗi khi rỗng, không xác nhận cách tổng hợp dữ liệu chơi thật hay chữ tiếng Việt. [filter-ui.json](filter-ui.json) ghi yêu cầu HTTP 200 phát sinh khi bấm các bộ lọc 7/90/30 ngày trên giao diện và các ngày đang hiển thị sau cùng. Đã trả bộ lọc về 30 ngày. TC-24/26 vẫn Chưa kiểm đủ.

## Bổ sung TC-22: đo đủ thời hạn khóa

[tc22-timed.json](tc22-timed.json) ghi lượt mới bằng tài khoản thử riêng. Mật khẩu đúng trả 401 tại các mốc khoảng 0, 60, 600 và 890 giây; mốc 905 giây trả 200. Mốc đo bắt đầu sau phản hồi lần sai thứ năm và khoảng nghỉ 3 giây, nên hai lần cuối tương ứng khoảng 14 phút 53 giây và 15 phút 08 giây sau phản hồi. Đây là xác minh thời hạn 15 phút trong khoảng thăm dò, không phải đo chính xác tới mili giây. Sau thành công, đã đăng xuất và xóa tài khoản thử (204); phiên được cấp vẫn trả 200. Lượt đầu chỉ đo chặn tức thời, lượt bổ sung này hoàn tất phần còn thiếu.

## Bổ sung TC-24/26 sau 06:00

Sau khi người dùng đăng nhập lại, lúc 10:33–10:35 đã có dữ liệu trên máy chủ. [post0600-audit.json](post0600-audit.json) đối chiếu dashboard với CSV ở hai khoảng hôm nay theo UTC+7 và 30 ngày, cùng mốc kết thúc cố định. Đếm người chơi duy nhất, phiên bắt đầu, thời gian từ phiên kết thúc, tiến độ đêm không chơi lại, nơi bị bắt/thoát, kết thúc và lựa chọn từ CSV rồi đối chiếu dashboard và mọi dòng summary. Các mục hiện có khớp. Những nhóm thiếu sự kiện chỉ khớp rỗng, không được coi là nghiệm thu tính toán trên dữ liệu có sự kiện đó.

[post0600-ui.json](post0600-ui.json) xác nhận các thẻ chỉ số và tiến độ đêm trên giao diện khớp API ở bộ lọc 7/90/30 ngày. Hai CSV mới đã mở bằng Apple Numbers; số hàng kể cả tiêu đề và số cột khớp CSV nguồn. CSV chỉ chứa chữ/mã ASCII. Hợp đồng telemetry hiện dùng mã loại sự kiện, khu vực, lựa chọn và kết thúc dạng ASCII; chưa có mẫu tiếng Việt trong tệp xuất để kiểm yêu cầu hiển thị. Không thay đổi CSV nguồn hay gửi sự kiện giả để tạo bằng chứng.

Cần dữ liệu thật có `session_ended`, `ending_reached`, `player_caught`, đủ các đêm và xác nhận nguồn từ ZIP chốt để hoàn tất TC-24. TC-26 còn cần Quang xác nhận cách áp dụng tiêu chí tiếng Việt cho CSV chỉ chứa mã ASCII, hoặc một mẫu xuất thực phù hợp. Cả hai hàng giữ Chưa kiểm đủ.

Ảnh chỉ chứng minh trang lọc/số liệu đã mở sau khi có dữ liệu; trước khi chụp đã ẩn thanh tài khoản, mọi số liệu, bảng và thanh tỷ lệ trong DOM. Không dùng ảnh này để công khai dữ liệu người chơi hay thay thế đối chiếu trong JSON.

![Dashboard live sau 06:00, đã ẩn thông tin tài khoản và số liệu](post0600-dashboard-redacted.png)

## Dọn dữ liệu và khôi phục

Ban đầu câu đố đang tắt, giới hạn 5 lần sai/60 phút. Để kiểm luồng, thêm mã thử rồi bật tạm. Khi kiểm xóa hash cuối cùng, cần thêm một hash hỗ trợ riêng vì API bảo vệ không cho xóa hash cuối khi câu đố bật. Cả hai hash do lượt kiểm tạo đều được xóa. Sau cùng, GET cấu hình xác nhận trạng thái tắt, giới hạn 5/60 và tập mã băm giống hệt ban đầu. Tài khoản thử đã xóa (204); tài khoản được cấp giữ phiên đăng nhập hợp lệ. Lịch sử gửi thử là dữ liệu kiểm thật, không phải telemetry game.

Ảnh dưới chụp giao diện live sau khôi phục; chỉ dùng chứng minh cấu hình cuối, không thay log HTTP cho các bước trước. Vùng lịch sử và nội dung có thể chứa định danh đã được ẩn trong DOM trước khi chụp, ảnh chỉ lấy vùng nội dung trang.

![Cấu hình live sau khôi phục: tắt, 5 lượt sai trong 60 phút](puzzle-restored.png)

#8 và #33 tiếp tục mở. Các hàng khác trong bảng test để Tiên cập nhật. Phần chưa kiểm ở TC-24/26 phải bổ sung bằng chứng thật trước khi chốt toàn bộ nghiệm thu.
