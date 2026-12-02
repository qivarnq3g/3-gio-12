# Kết luận

Ghi chú cho nhóm (script dựng bỏ đoạn này): Quang viết bản đầy đủ sau 01/12 khi đã biết kết quả kiểm thử và triển khai. Dưới đây là khung; mục nào chưa biết kết quả thì giữ "Phần này đang được soạn." chứ không ghi suy đoán.

## 1. Kết quả đạt được

Bản nộp có ba đêm đầu chơi được trên Windows. Người chơi có thể chơi ngoại tuyến và không cần tài khoản. Cảnh ba chiều tả thực dùng chung cho ba đêm gồm hẻm, nhà xe, nhà trọ, quán cơm và trụ sở công an phường. Người chơi di chuyển ở góc nhìn thứ nhất, mở cửa, tương tác với đồ vật, tìm manh mối và ẩn nấp khi bị truy đuổi. Đêm 1 mở đầu ở nhà xe; Đêm 2 tiếp tục với sinh hoạt ở khu trọ và các chuyến đi mua đồ; Đêm 3 có tình huống chụp mặt lưng máy Ngân và lựa chọn nộp hoặc giữ máy. Các cơ chế này thực hiện yêu cầu 1, 2 và 4.

Người chơi dùng cả máy Ngân và điện thoại của nhân vật chính để đọc tin nhắn, xem ảnh, nghe ghi âm và chọn câu trả lời. Game ghi lại lựa chọn và dùng chúng để điều chỉnh diễn biến sau đó. Game tự lưu tiến độ trên máy, cho phép tiếp tục, chơi lại từ điểm lưu hoặc xóa tiến độ. Âm lượng, độ nhạy chuột, chất lượng đồ họa và cảnh báo nội dung được lưu riêng. Đây là phần hiện thực của yêu cầu 3, 5 và 8.

Game cho phép người chơi đồng ý, từ chối hoặc rút lại sự đồng ý gửi thống kê. Giao diện lập trình ứng dụng (API) của máy chủ nhận sự kiện ẩn danh theo lô, loại sự kiện trùng và xử lý yêu cầu xóa theo mã cài đặt (yêu cầu 6 và 13). Trang quản trị có chức năng đăng nhập, quản lý tài khoản, xem thống kê theo khoảng thời gian, xuất tệp giá trị phân tách bằng dấu phẩy và quản lý câu đố (yêu cầu 9 đến 12).

Website câu đố là nhật ký hư cấu của Ngân, có trang tải tệp chứa dữ liệu mã hóa. Máy chủ đã có API đối chiếu mã băm và giới hạn số lần gửi sai (yêu cầu 14). Phần gửi từ game (yêu cầu 7) đã có mã xử lý, nhưng người chơi chưa thể sử dụng trong phạm vi ba đêm đầu.

Máy chủ, trang quản trị và website câu đố đã được triển khai tại [https://3gio12.qivarn.id.vn](https://3gio12.qivarn.id.vn) trên máy ảo Azure. Đợt kiểm ngày 01/12/2026 xác nhận cả ba dịch vụ đang chạy, website có chứng chỉ hợp lệ và trang quản trị truy cập được. Máy chủ chấp nhận một sự kiện trong lô thử và trả mã 204 cho yêu cầu xóa dữ liệu thử. Nhóm đã soạn 33 ca kiểm thử cho 14 yêu cầu chức năng, gồm kiểm thủ công và tự động.

## 2. Hạn chế

Phạm vi bản nộp dừng ở Đêm 3. Đường truyện tới kết thúc “Về nhà” thuộc các đêm sau. Do đó, mục gửi bằng chứng chưa xuất hiện trong bản nộp và người chơi chưa thể mở kết thúc thật.

Một số thay đổi cuối về nhân vật phụ tả thực và tối ưu hiệu năng mới được kiểm tra biên dịch. Thành viên phụ trách còn phải kiểm trong Unity để xác nhận hình ảnh, hoạt ảnh và hành vi khi chơi. Cảnh tả thực từng được ghi nhận có hiện tượng giật. Nhóm chưa có số đo tốc độ khung hình trên bản nộp Windows để đánh giá mức cải thiện. Windows là nền tảng nộp chính. Các bản dựng macOS và Linux phục vụ chơi thử.

Bộ test case đã ghi kết quả theo ngày, phiên bản và người chạy cho phần kiểm tự động và phần quản trị trên máy chủ thật; lượt chơi tay xuyên ba đêm trên bản Windows và bảng điều khiển với dữ liệu chơi thật còn chờ kết quả. Đợt kiểm trên Azure còn thiếu giới hạn tần suất từ hai mạng, luồng từ game đến máy chủ thật và khả năng tự khôi phục dịch vụ sau khi khởi động lại máy ảo.

## 3. Hướng phát triển

Nhóm làm tiếp Đêm 4 đến Đêm 7 sau học phần và phát hành theo chương, nếu kết quả chơi thử đạt tiêu chí ở chương 4. Điều kiện đi tiếp, rủi ro pháp lý và chi phí được phân tích ở chương 4.
