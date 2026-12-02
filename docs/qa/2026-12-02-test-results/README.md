# Bằng chứng kiểm #8 / #33 — 02/12/2026

Nguồn chạy chính xác: `523d7a1644fb7af694301f57c01ad77a4d94e2f6`, worktree riêng sạch trước/sau chạy. Phúc chạy trên Apple M2/macOS; không chạy Windows, không dùng ZIP Windows để suy ra kết quả kiểm tay. Các tệp JSON là bản trích tên bài/kết quả từ TRX và JSON reporter; mã băm bản gốc được giữ để đối chiếu. Không đưa stdout chứa cấu hình hay đường dẫn máy vào repo.

| Bằng chứng | Thực hiện | Kết quả | Phạm vi |
|---|---|---|---|
| E1 — [server](server-results.json) | .NET SDK 10.0.201; dotnet test; PostgreSQL 17-alpine qua Testcontainers/Docker | 89/89 Passed, 0 bỏ qua, exit 0 | API trong test host và DB container; không phải máy chủ triển khai thật |
| E2 — [admin](admin-results.json) | npm ci; Node 24.15.0; Vitest 5.0.5; npm test | 25/25 Passed, 0 bỏ qua, exit 0; npm run build exit 0 | React/jsdom với fetch mô phỏng; không phải kiểm trình duyệt nối backend thật |
| E3 — [ZIP tham chiếu](https://github.com/qivarnq3g/3-gio-12/releases/tag/windows-tong-hop-2026-12-02) | Đọc metadata release và Git tag | Tag trỏ đúng 523d7a1; asset 3gio12-windows-tong-hop.zip, SHA-256 metadata GitHub: 994bf8a9e3a699874fda15d6b9448c28e8991c0a709586a6412b591ecc5bf746 | Chưa tải/chạy ZIP trong lượt này; #140 còn yêu cầu bản từ 08586ec |

Node mặc định 24.11.0 phát cảnh báo engine ở npm ci; kiểm và build thực tế đã dùng Node 24.15.0 cài riêng qua npm exec, không đổi package-lock hay Node toàn máy.

## Còn chờ cho #33

- Kết nối máy Windows và ZIP chốt/commit theo #140. Máy Mac hiện tại không có máy ảo Windows dùng được.
- Chơi mới N1→N3, báo thức Enter, mở/cất máy, ráp đủ kệ, bật đèn, mua cơm/quay về, thoát và Tiếp tục. Kiểm hình ảnh NPC/khay món ăn và EVKey/UniKey thật.
- Kiểm dịch vụ trực tuyến trên máy chủ thật: đồng ý/rút đồng ý, dashboard/CSV/quản trị câu đố, giới hạn API. Không lấy E1/E2 thay nghiệm thu triển khai.
- Ghi tên ZIP/commit, ngày, người chạy, điểm đã tới, ảnh/log và lỗi thực tế. Ưu tiên báo kẹt game tại #33.

Chưa đóng #8 hoặc #33. Luồng gửi bằng chứng từ game ngoài phạm vi bản nộp N1–3 theo #156; API vẫn được kiểm ở E1. Các marker Unity được Thắng báo trên bản 6dda66a/5432f4c là bằng chứng nguồn khác, chưa dùng để đánh Đạt cho commit 523d7a1 trong lượt này.
