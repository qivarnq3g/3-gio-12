# Slide thuyết trình

Nguồn slide là `slides.md`; `tools/build_slides.py` dựng thành `docs/slide/build/3-gio-12.pptx`. Sửa nội dung ở `slides.md`, không sửa tệp `.pptx` (nó bị bỏ qua khỏi Git và sẽ bị ghi đè khi dựng lại).

```bash
pip install python-pptx pillow lxml
python tools/build_slides.py
```

Cú pháp (thẻ, ô số liệu, sơ đồ luồng, ảnh) ở đầu `tools/build_slides.py`. Mỗi slide có chuyển cảnh mờ; các phần tử xuất hiện lần lượt khi vào slide. Lời dẫn cho người trình bày viết ở dòng bắt đầu bằng `>` (thành ghi chú, không hiện trên màn hình).

## Ảnh trong slide

| Ảnh | Nguồn | Ghi chú |
|---|---|---|
| `anh/dien-thoai-ngan.png` | Ảnh chụp từ game (`docs/game/may-ngan-night01.png`) | Thật |
| `anh/cong-an-phuong.jpg` | Ảnh chụp trong Unity của trụ sở công an phường | Thật |
| `anh/website-cau-do.png` | Chụp `arg-site/index.html` bằng Edge không giao diện | Thật |
| `anh/hem-3am.png` | `game/Assets/Art/Backgrounds/hem-3am.png`: ảnh tham chiếu bối cảnh tạo bằng AI | Dùng làm nền bìa và slide cuối; slide bìa ghi rõ; không phải ảnh trong game |
| `docs/thiet-ke/**.png` | Sơ đồ theo ngôn ngữ mô hình hóa thống nhất (UML) của nhóm | Cần `git lfs pull` |

Chưa dùng ảnh Đêm 2 và Đêm 3 từ nhánh của Phúc vì đó là giao diện tạm cho bản thô. Khi giao diện điện thoại hoàn chỉnh, chụp lại và thay vào slide 2 hoặc 3.

## Việc còn thiếu trước khi trình bày

| Việc | Người | Hạn |
|---|---|---|
| Tổng hợp kết quả chạy ca kiểm thử và chơi thử kín. Bổ sung slide theo mẫu `slide-bo-sung.md` khi có kết quả đã ghi nhận | Thắng, Quang | 01/12 |
| Thay ảnh chụp game bằng ảnh đẹp hơn nếu có (bản chơi thử mới) | Thắng hoặc Phúc | 30/11 |
| Phân người trình bày từng slide và tập canh giờ | Cả nhóm | 02/12 |

Slide triển khai dùng kết quả kiểm ngày 01/12/2026 ở mục 3.6 và chi phí ở bảng 4.3 của báo cáo. Số liệu ở slide quy trình lấy theo toàn kho mã nguồn ngày 01/12/2026.

Các lệnh dưới đây đếm lại mục công việc (issue), yêu cầu gộp (pull request) và lần ghi thay đổi (commit).

```bash
gh issue list --state all --limit 300 --json state | python -c "import json,sys,collections; print(collections.Counter(i['state'] for i in json.load(sys.stdin)))"
gh pr list --state all --limit 300 --json state | python -c "import json,sys,collections; print(collections.Counter(i['state'] for i in json.load(sys.stdin)))"
git rev-list --count origin/main
```

Ảnh `.png` và `.jpg` trong kho mã nguồn do phần mở rộng Git Large File Storage (Git LFS) quản lý. Chạy `git lfs pull` trước khi dựng để slide có đủ ảnh.
