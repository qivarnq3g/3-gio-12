# Kịch bản demo cuối kỳ

Theo thông báo của giảng viên, mỗi nhóm có tối đa 5 phút chạy demo và 10 phút hỏi đáp, không cần slide. Tài liệu này là thứ tự demo và các ý trả lời đã thống nhất với báo cáo.

## Chuẩn bị trước buổi

- Máy Windows chạy demo: tải ZIP bản nộp ở [bản phát hành mới nhất](https://github.com/qivarnq3g/3-gio-12/releases/latest), giải nén sẵn, chạy thử một lần tới hẻm 12. Cắm sạc, bật âm thanh, tắt bộ gõ tiếng Việt, tắt thông báo.
- Mở game bằng thư mục lưu riêng để buổi demo bắt đầu từ đầu và không đè bản lưu thật:
  ```powershell
  $env:THREEGIO12_DATA_ROOT = "$env:TEMP\3gio12-demo"
  & "<thư mục giải nén>\3gio12.exe"
  ```
  Muốn vào thẳng sáng Đêm 2 thì chơi trước tới đó với một thư mục lưu khác, rồi lúc demo mở game bằng thư mục ấy và chọn Tiếp tục.
- Mở sẵn ba tab: website câu đố <https://3gio12.qivarn.id.vn>, trang quản trị <https://3gio12.qivarn.id.vn/admin/> đã đăng nhập, kho GitHub ở trang danh sách pull request.
- Trước buổi, chơi một lượt có chọn đồng ý gửi thống kê để bảng điều khiển có dữ liệu thật khi demo.
- Dự phòng: giữ ZIP của bản nộp trước trên máy, và một điện thoại phát mạng nếu mạng phòng học chậm.

## Năm phút demo

| Thời gian | Màn hình | Nói gì |
|---|---|---|
| 0:00 - 0:30 | Màn cảnh báo, menu | Game kinh dị góc nhìn thứ nhất ở khu nhà trọ Sài Gòn; người chơi nhặt được điện thoại của Ngân, một nữ sinh viên mất tích. Bản nộp có ba đêm đầu, máy chủ thống kê, trang quản trị và website câu đố. |
| 0:30 - 2:30 | Đêm 1, hẻm 12 lúc 20:56 | Chọn Chơi mới (bấm hai lần trong 4 giây). Đi vào hẻm, đi chậm và cúi người khi ngang qua người trong hẻm; giải thích họ nhìn theo nón 90 độ, tầm 8 m, nghe tiếng chạy, tường và xe che tầm nhìn. Nấp sau xe, cúi xuống giữ E để đặt máy dưới chiếc Cub đỏ. |
| 2:30 - 3:15 | Điện thoại của Ngân | Bấm 1 mở máy của Ngân, đọc tin nhắn; điện thoại hiện trên mô hình cầm tay. Nếu đã chuẩn bị bản lưu Đêm 2 thì chuyển sang một cảnh sáng Đêm 2. |
| 3:15 - 4:15 | Trang quản trị | Bảng điều khiển: số người chơi, số phiên, thời gian chơi, nơi bị bắt; xuất CSV; mục câu đố với mã băm hợp lệ và giới hạn lượt gửi sai. Game chỉ gửi thống kê khi người chơi đồng ý. |
| 4:15 - 5:00 | Website câu đố, GitHub | Blog của Ngân là một phần của câu đố ngoài game. Trên GitHub: mỗi việc một issue, pull request có người duyệt, kiểm thử máy chủ chạy tự động trên mỗi pull request. |

Nếu bị bắt ở hẻm thì nói luôn về luật bị bắt: lần đầu và lần hai đưa về chỗ nấp gần nhất kèm hậu quả, lần ba chơi lại từ đầu hẻm.

## Câu hỏi có thể gặp

| Câu hỏi | Ý trả lời |
|---|---|
| Kiến trúc gồm những gì? | Game Unity chạy offline. Máy chủ ASP.NET Core với PostgreSQL. Trang quản trị React. Caddy làm proxy ngược và tự cấp HTTPS. Cả ba chạy bằng Docker Compose trên một máy ảo Azure. |
| Thu thống kê có lộ danh tính không? | Không có tài khoản. Game hỏi đồng ý ở lần chạy đầu, từ chối thì không gửi gì. Sự kiện gom theo lô tối đa 100 và chỉ gắn mã cài đặt ngẫu nhiên. Rút đồng ý thì game xóa hàng đợi và máy chủ xóa dữ liệu của mã đó. |
| Bảo mật trang quản trị? | Mật khẩu băm bằng PBKDF2, phiên đăng nhập bằng cookie có thuộc tính bảo mật. Sai mật khẩu 5 lần liên tiếp thì tạm chặn 15 phút. Thông báo lỗi không cho biết email nào có tài khoản. |
| Kiểm thử thế nào? | 33 test case cho 14 yêu cầu chức năng. Máy chủ đạt 89/89 lượt kiểm, trang quản trị đạt 25/25. Game có các bài kiểm chạy trong Unity và lượt chơi tay trên bản Windows. Kết quả ở chương 3 và `docs/test-case.md`. |
| Lỗi khó nhất là gì? | Lỗi chỉ lộ khi triển khai: sau proxy, mọi người chơi cùng một địa chỉ IP nên một người vượt giới hạn có thể chặn cả nhóm. Nhóm bật đọc IP gốc từ tiêu đề chuyển tiếp của proxy. |
| Câu đố ngoài game hoạt động ra sao? | Ảnh trên trang `/drop/` là ảnh ghép với tệp ZIP mã hóa AES-256; giải bằng chìa trong két điện thoại sẽ ra ảnh bằng chứng. Máy chủ so mã SHA-256 của ảnh, giới hạn 5 lần gửi sai trong 60 phút. Luồng gửi từ game nằm ở các đêm sau, ngoài phạm vi bản nộp. |
| Nhóm phối hợp thế nào? | Mỗi việc một issue có người nhận và hạn. Mọi thay đổi vào nhánh chính qua pull request có người duyệt. Bốn mốc M1 đến M4 và lịch nước rút tới hạn nộp. |
| Kế hoạch khởi nghiệp? | Trước mắt chơi thử kín theo lời mời, miễn phí. Máy chủ hiện tốn khoảng 40,21 USD mỗi tháng. Game nhãn 18+. Chỉ bán khi đã hỏi luật sư về giấy phép. |
| Còn thiếu gì? | Chưa tổ chức được chơi thử kín với người ngoài nhóm. Chưa đo FPS trên máy cấu hình thấp. Luồng gửi bằng chứng từ game nằm ở các đêm sau. Bản macOS và Linux dựng từ commit cũ hơn bản nộp. |

## Câu hỏi về tính thực tế

Nhóm học trước kể giảng viên hỏi kỹ phần này: game làm theo thể loại có sẵn thì hơn ở đâu, có đăng lên nền tảng nào không, tìm người chơi, quảng bá và kiếm tiền thế nào. Cách trả lời: nói con số và việc đã làm trước; điều chưa có thì nói thẳng là chưa có và nhóm sẽ đo bằng gì. Số liệu khớp chương 4 của báo cáo. Ý ghi "đề xuất ngoài báo cáo" thì nói rõ là đề xuất.

| Câu hỏi | Ý trả lời |
|---|---|
| Game nhặt điện thoại đã có rồi, game nhóm hơn ở đâu? | Nhóm nhận khung "nhặt điện thoại của cô gái mất tích" đã có trước (Simulacra năm 2017, Sara Is Missing), nên không coi đó là điểm mới. Điểm khác có ba: bối cảnh nhà trọ Sài Gòn, tiếng Việt, tin nhắn sinh viên 2026; điện thoại đi cùng phần chơi 3D, vừa đọc máy của Ngân vừa phải nấp người theo dõi trong hẻm, còn Simulacra chỉ là màn hình điện thoại; câu đố kéo ra ngoài game trên một website thật. Nhóm chưa nói "hơn", vì chưa có người ngoài nhóm chơi thử. Đó là giả thuyết cần kiểm. |
| Sao không làm ma dân gian như nhiều game kinh dị Việt? | Ma dân gian (Thần Trùng, Ba Bị và các game khác) đã nhiều. Nhóm chọn nỗi sợ đời thường: người lạ theo dõi, điện thoại của người mất tích, và những thứ người chơi Việt nhận ra ngay như con hẻm, chiếc Cub, quán trà sữa. |
| Kiểm điểm khác biệt bằng cách nào? | Hệ thống thống kê đã chạy trên máy chủ thật: đếm người bắt đầu và hoàn thành từng đêm, chỗ bị bắt, lựa chọn, thời lượng phiên. Tiêu chí đi tiếp: ít nhất 15 người ngoài nhóm chơi thử, phần lớn chơi từ Đêm 1 tới Đêm 3, và người chơi tự gọi tên được một điểm khác biệt. Không đạt thì dừng ở mức đồ án. |
| Có đăng lên nền tảng game nào không? | Chưa. Hiện bản Windows phát trên GitHub để chơi thử kín, miễn phí. Kênh đề xuất là Steam vì game chạy trên máy tính: phí 100 USD mỗi game, chờ 30 ngày sau khi đóng phí, trang "sắp ra mắt" phải hiện ít nhất hai tuần. itch.io dễ đăng nhưng từ tháng 7/2025 gỡ nội dung người lớn khỏi tìm kiếm, game 18+ dễ bị chìm. |
| Sao chưa đăng Steam luôn? | Vướng pháp lý. Theo Nghị định 147/2024, game cung cấp cho người dùng ở Việt Nam phải do doanh nghiệp có giấy chứng nhận phát hành; sinh viên cá nhân không tự xin được. Nhóm chưa rõ game một người chơi có gửi thống kê có thuộc loại G2 không. Việc đầu tiên trước khi bán là hỏi luật sư. |
| Tìm người chơi và quảng bá thế nào? | Đề xuất ngoài báo cáo, theo thứ tự: (1) chơi thử kín với bạn bè và nhóm game trên Facebook để lấy phản hồi và số liệu; (2) gửi bản Đêm 1 cho các kênh YouTube, TikTok chuyên chơi game kinh dị, vì game kinh dị lan nhờ video người khác chơi; (3) website câu đố là kênh quảng bá có sẵn, câu đố khiến người chơi bàn và chia sẻ cách giải; (4) khi có trang Steam, đưa bản thử vào Steam Next Fest, sự kiện một tuần của Steam cho game sắp ra mắt có bản demo, tổ chức tháng 2, tháng 6 và tháng 10. |
| Kiếm tiền thế nào? | Bán một lần, giá giả định 45.000 đồng (lấy theo giá Obsessed: Night Shift), không quảng cáo, không bán vật phẩm, vì quảng cáo phá không khí game kinh dị. Phát hành theo chương: chương đầu là Đêm 1 đến Đêm 3; nhóm cân nhắc cho chơi thử Đêm 1 miễn phí. Steam giữ 30%, nhóm nhận 31.500 đồng mỗi bản. Chi phí đã biết trong 12 tháng khoảng 15,1 triệu đồng (máy chủ Azure 40,21 USD mỗi tháng và phí Steam), nên cần bán ít nhất 481 bản để hòa vốn, chưa tính thuế, lập doanh nghiệp và luật sư. |
| Có thực tế không, ai sẽ mua? | Nói thẳng: nhóm chưa có số liệu về số người chơi game kinh dị trên máy tính ở Việt Nam và chưa khảo sát giá. Kế hoạch không dự báo thành công; nó đặt điều kiện để quyết định đi tiếp hay dừng. Phần đã làm thật: máy chủ chạy trên Azure, trang quản trị hiện số liệu thật, khóa đăng nhập 15 phút đã đo trên máy chủ thật. |
| Đông người chơi thì máy chủ có chịu nổi không? | Game chạy offline. Máy chủ chỉ nhận thống kê theo lô và kiểm mã băm câu đố. Máy chủ chậm hay sập thì game vẫn chơi được, thống kê gửi lại khi có mạng. Đông hơn thì nâng cỡ máy ảo. |
| Bản quyền hình, tiếng, mô hình? | Danh mục `NGUON.md` ghi nguồn và giấy phép từng tài sản. Vài mô hình nhân vật chưa xác minh được giấy phép, phải thay trước khi bán. Giọng đọc và ảnh tạo trên máy của nhóm; điều khoản thương mại của công cụ chưa đọc. |
| Sau học phần nhóm có làm tiếp không? | Chưa quyết. Tháng 01/2027 nhóm xét tiêu chí ở trên. Nhóm cũng chưa thỏa thuận ai làm tiếp và chia lợi nhuận thế nào. |

Nguồn Steam Next Fest: <https://partner.steamgames.com/doc/marketing/upcoming_events/nextfest>. Các nguồn khác nằm trong chương 4 của báo cáo.
