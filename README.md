# 3 GIỜ 12

Game kinh dị 3D góc nhìn thứ nhất làm bằng Unity, kèm máy chủ thống kê ẩn danh, trang quản trị và website câu đố ngoài game. Đồ án thực tế Công nghệ phần mềm, UTH.

Game có nội dung kinh dị dành cho người từ 18 tuổi trở lên.

## Chơi thử

1. Tải tệp ZIP bản Windows ở [bản phát hành mới nhất](https://github.com/qivarnq3g/3-gio-12/releases/latest).
2. Giải nén ra một thư mục rồi mở `3gio12.exe`. Windows có thể hiện cảnh báo SmartScreen khi mở lần đầu; bấm "More info" rồi "Run anyway".
3. Nên tắt bộ gõ tiếng Việt (EVKey, UniKey) trong lúc chơi.

| Phím | Việc |
|---|---|
| W, A, S, D | Đi lại |
| Chuột | Nhìn quanh |
| Shift | Chạy |
| C | Cúi người |
| E | Tương tác; giữ E để đặt máy |
| 1, 2 | Mở điện thoại thứ nhất, điện thoại thứ hai |
| Esc | Tạm dừng |

Bản macOS và Linux dựng từ các commit cũ hơn, chỉ dùng để chơi thử: [macOS](https://github.com/qivarnq3g/3-gio-12/releases/tag/mac-preview-53d25cc), [Linux](https://github.com/qivarnq3g/3-gio-12/releases/tag/preview-2026-11-28).

## Hệ thống đang chạy

- Website câu đố: <https://3gio12.qivarn.id.vn>
- Trang quản trị: <https://3gio12.qivarn.id.vn/admin/>, cần tài khoản quản trị do nhóm cấp.
- Máy chủ chạy trên máy ảo Azure bằng Docker Compose; cách triển khai ở [docs/deploy-azure.md](docs/deploy-azure.md).

## Tài liệu

- Báo cáo cuối kỳ: nguồn ở [docs/report/](docs/report/), cách dựng bản Word và PDF ở [docs/report/README.md](docs/report/README.md).
- Thiết kế: [use case](docs/thiet-ke/luoc-do-use-case.md), [kiến trúc](docs/thiet-ke/kien-truc-he-thong.md), [lớp phần game](docs/thiet-ke/luoc-do-lop-game.md), [lớp phần máy chủ](docs/thiet-ke/luoc-do-lop-may-chu.md), [cơ sở dữ liệu](docs/thiet-ke/database-design.md), [trang quản trị](docs/thiet-ke/admin-ui-design.md), [câu đố ngoài game](docs/thiet-ke/cau-do-arg.md).
- Kiểm thử: [33 test case](docs/test-case.md), kết quả và bằng chứng ở [docs/qa/](docs/qa/).
- Quy ước đóng góp và dựng model: [CONTRIBUTING.md](CONTRIBUTING.md).

## Cấu trúc

| Thư mục | Nội dung | Phụ trách chính |
|---|---|---|
| `game/` | Project Unity 6.3 LTS | Phúc (gameplay), Quang (màn chơi, điện thoại), Tiên (3D nhân vật, đồ vật) |
| `server/` | Máy chủ ASP.NET Core + PostgreSQL | Quang |
| `admin/` | Trang quản trị React | Quang, Thắng |
| `arg-site/` | Website câu đố ngoài game | Thắng, Quang |
| `docs/` | Thiết kế, kế hoạch, báo cáo | Cả nhóm |

File gốc nặng (`.blend`, `.psd`, ảnh AI gốc) để trên Drive, không đưa vào repo.

## Phân công

| Người | Việc |
|---|---|
| Quang (nhóm trưởng) | Kịch bản đêm 1-3, 3D bối cảnh, web chính, kiến trúc hệ thống, lược đồ lớp phần web, quy trình nhóm, kế hoạch khởi nghiệp |
| Phúc | Gameplay Unity, ghép màn chơi, lược đồ lớp phần game |
| Tiên | 3D nhân vật và đồ vật, đưa vào Unity |
| Thắng | Điện thoại trong game, phụ web, kiểm thử, use case, tổ chức chơi thử |

## Cách làm việc

1. Mỗi việc là một issue, có người nhận và mốc hạn. Theo dõi trên bảng việc (GitHub Projects): Cần làm, Đang làm, Xong.
2. Không sửa thẳng `main`. Tạo nhánh từ issue, làm xong mở pull request, ít nhất một người khác duyệt rồi mới gộp.
3. Nhắc việc, giao hạn và báo vướng bằng bình luận gắn tên (@) trong issue hoặc pull request.
4. Có vướng mắc thì ghi bình luận vào issue, không chỉ nói qua Zalo, để còn dấu vết.

## Mốc nộp

- 16/11/2026 09:07: thuyết minh thiết kế (kiến trúc, use case, lược đồ lớp).
- 03/12/2026 09:07: dự án hoàn chỉnh (đêm 1-3 chơi được, máy chủ, trang quản trị, báo cáo, thuyết trình).

## Hướng dẫn chạy máy chủ & cơ sở dữ liệu

Dự án sử dụng PostgreSQL 17 và ASP.NET Core API. Cơ sở dữ liệu và cấu trúc bảng được đồng bộ tự động giữa tất cả thành viên qua EF Core Migrations được lưu trong Git.

### 1. Khởi động nhanh bằng Docker Compose

Lần đầu mở dự án trên máy cá nhân, sao chép file cấu hình môi trường:

```bash
# Windows PowerShell
Copy-Item .env.example .env

# macOS / Linux
cp .env.example .env
```

Khởi động cơ sở dữ liệu PostgreSQL và máy chủ API:

```bash
docker compose up -d --build
```

- **API máy chủ:** `http://localhost:8080` (kiểm tra `http://localhost:8080/health` trả về `{"status":"ok"}`).
- **PostgreSQL:** Chạy ở cổng `5432` (`localhost:5432`, db: `threetwelve`, user/pass: `threetwelve` / `threetwelve-dev`).
- Dữ liệu được lưu bền vững vào Docker volume `pgdata`.
- Khi máy chủ khởi động, nó tự động chạy mọi Migration để đồng bộ cấu trúc bảng và tự động tạo tài khoản quản trị đầu tiên (`admin@example.test` / `mat-khau-thu-dai-12`).

### 2. Nạp dữ liệu mẫu để kiểm thử Dashboard (#28)

Vì hệ thống mới dựng và game chưa gửi sự kiện thực tế, cơ sở dữ liệu ban đầu hoàn toàn rỗng (0 người chơi, 0 phiên). Để nạp dữ liệu mẫu mô phỏng người chơi chơi qua các đêm để kiểm thử Dashboard:

```bash
python tools/seed_telemetry.py
```

Lệnh này sẽ gửi 15 lượt người chơi với 135 sự kiện thống kê mẫu (Đêm 1-3, vị trí bị bắt, nhánh lựa chọn, các kết thúc) qua API `POST /api/v1/telemetry/batches`.

Để đưa cơ sở dữ liệu thử nghiệm cục bộ về trạng thái rỗng, chạy lệnh sau trong thư mục dự án. Lệnh xóa toàn bộ sự kiện trong bảng `telemetry_events` của PostgreSQL cục bộ.

```bash
docker compose exec postgres sh -c 'psql -v ON_ERROR_STOP=1 -U "$POSTGRES_USER" -d "$POSTGRES_DB" -c "TRUNCATE TABLE telemetry_events;"'
```

### 3. Chạy trang quản trị Admin (#27, #28)

```bash
cd admin
npm install
npm run dev
```

Mở trình duyệt: `http://localhost:5173/admin/` (đăng nhập bằng `admin@example.test` / `mat-khau-thu-dai-12`).

## Bản quyền

Kho này không phải mã nguồn mở. Nhóm giữ toàn quyền với mã nguồn, kịch bản, hình ảnh, âm thanh và bản build; không được sao chép hay dùng lại khi chưa được phép. Chi tiết ở [LICENSE](LICENSE). Tài sản của bên thứ ba theo giấy phép riêng, liệt kê ở [NGUON.md](game/Assets/Art/_Source/NGUON.md).
