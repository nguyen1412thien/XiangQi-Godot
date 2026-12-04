# Mốc Web và tình trạng nghiệm thu

Mốc nguồn là `XiangQi-Web@9b746482f6c01b5ad093c34998eb1955a044250a`, trùng commit nêu trong yêu cầu. Cây làm việc Web sạch. `XiangQi-Server@7e43b0fb2aa8d6a721add5d39b75470f315bd58a` có thay đổi cục bộ ở `pvp_rooms.py` và `server.py` để thêm trạng thái và endpoint xin hòa. Giao diện Web tại mốc này không có thao tác xin hòa. `reference.json` giữ trạng thái Git và SHA-256 của tệp theo dõi trong cả hai repo. Server và Web gốc giữ nguyên.

`web/index.html` tải đúng một CSS ứng dụng, bảy tệp JS hỗ trợ và `app.js`. `ai-worker.js` được nạp khi chạy AI. Menu và danh sách kiểm tra lúc khởi động chỉ nhận Classic, Pixel, PaperMap, Nulltale và Forest. Diorama được tải nhưng giá trị theme ngoài danh sách bị đặt về Classic, và menu không cung cấp Diorama, Hán Sở hoặc Pixelhouse. Cấp 10 là Chí Tôn (Bot). Gemini thuộc luồng Coach.

## Tái lập

Chạy `bash XiangQi-Godot/Verification/run-reference.sh` từ thư mục cha. Script dùng Chrome cài trên máy qua Playwright Core, giải nén commit Web vào thư mục tạm, tạo vùng lưu riêng và khởi động lớp server gốc trên loopback. Có thể ghi đè đường dẫn Chrome bằng `CHROME_PATH`. Script cần Node, npm, Python 3, Git và cổng loopback 18766 trống.

- `web-baseline/` có 21 ảnh startup và modal. Bốn viewport chính có modal Cài đặt và Ván đã lưu. Có thêm cặp kiểm tra 720/721, 900/901, 1024/1025 và cao 500/501 khi mô phỏng cảm ứng.
- `web-matrix/` có 120 ảnh ở 1280×720. Hai hướng bàn dùng cùng thế sau nước Pháo đầu `P2-5` trong baseline Web đã ghim và nước Mã Đen, phục hồi từ fixture HTTP `/api/state`.
- `web-interactions/` có 32 ảnh từ bốn viewport chính, bao gồm 4 ảnh ở đầu ván Local, gồm chọn, đi, replay về đầu, đầu hàng, lỗi vào phòng và phòng đang chờ. Chuột hoặc cảm ứng mô phỏng được dùng trên bàn. Một số nút mở panel và đổi chế độ được kích hoạt qua DOM. HTTP PvP chạy với server cô lập. SSE bị ngắt trong fixture để tránh treo thu mẫu.
- `web-timeline/` có 26 ảnh Classic và Forest. Script tạm dừng animation slide để lấy mẫu tại 0%, 22%, 50%, 82% và 99,9%, rồi gọi finish để ghi impact. Có ảnh ăn quân giữa đường và impact, hover, kéo và thả hợp lệ hoặc sai. Đo đạc kèm keyframe và hình chữ nhật quân. Hiệu ứng môi trường và animation CSS vẫn chạy theo đồng hồ renderer.
- `web-audio/` có 16 WAV float 32-bit, mono, 48 kHz. Chrome chạy các hàm gốc trong OfflineAudioContext với seed 1009 cho từng mẫu. JSON chứa peak, RMS trên cửa sổ 1 giây và mốc đầu/cuối khi biên độ vượt 0,0001. Chưa ghi từ thiết bị đầu ra. Trong các theme hiện hành, app chọn profile wood và Forest gọi thêm tiếng chạm đá riêng. Profile stone được lấy mẫu trực tiếp để đối chiếu hàm.
- `rules-fixtures.json` có 58 thế và 3.947 kết quả nước đi hợp lệ cho cả hai phe, gồm FEN hiện tại, FEN sau nước, ký pháp WXF và trạng thái chiếu. Fixture được sinh từ engine Web hiện tại; ảnh baseline vẫn dùng commit Web đã ghim. Có fixture riêng cho lộ mặt, quân ghim, ngòi Pháo, chân Mã, mắt Tượng, Tốt qua sông và chiếu bí.

Ảnh dùng Chrome 157.0.8103.38 trên macOS, DPR 1, vùng `vi-VN`, múi giờ Asia/Ho_Chi_Minh, thời gian Date cố định và seed Math.random 1009. Các tệp measurements ghi viewport thực tế, con trỏ coarse, kết quả tải font, CSS và DOM box. Google Fonts vẫn do trình duyệt tải. Chưa khóa phiên bản file font, baseline ký tự, giấy phép hay kết quả thiếu font.

Ví dụ startup Classic, bounding box của chính SVG bàn theo CSS pixel:

| Viewport | X | Y | Rộng | Cao |
| --- | ---: | ---: | ---: | ---: |
| 1280×720 | 152,75 | 286 | 345,5 | 383,875 |
| 1440×900 | 116,25 | 287,0625 | 498,5 | 553,875 |
| 390×844 | 17 | 224,2266 | 356 | 395,5469 |
| 844×390 | 327,9063 | 136 | 188,1875 | 209,0938 |

## Tình trạng

| Kiểm tra | Kết quả |
| --- | --- |
| Logic | 64 test C# qua. Khớp tập nước đi theo thứ tự, ký pháp WXF, FEN, trạng thái chiếu và khai cuộc trên 58 fixture. Đã kiểm thứ tự commit, snapshot, đầu hàng Local và lặp chiếu/đuổi/hòa. |
| Build | Build qua với .NET SDK 10.0.401 và Godot 4.7.2 Mono, 0 lỗi và 0 cảnh báo. |
| Import và headless | Editor import và khởi động scene chính đều qua. |
| Ảnh và animation | Ảnh ghép và diff Classic Local đã ghi tại cả bốn viewport. Xem số đo bên dưới. Chưa có timeline chiếu/chiếu bí từ thao tác, frame chuyển theme hoặc ma trận cắt 14 quân qua mọi viewport. |
| Audio | Có WAV Web offline. Chưa đo đầu ra vật lý, timing âm thanh theo impact và A/B Godot. |
| PvP | Có ảnh lỗi và đang chờ bằng HTTP fixture. Chưa kiểm SSE, clock-only, mất mạng, rematch và tương tác hai client. |

Bước khóa mốc Web **chưa đạt**. Ma trận nằm trong `matrix.csv`. Project Godot có ván Local chơi được. Mức khớp Web tổng thể **chưa đạt**.

## Đối chiếu Classic Local

Ảnh Web dùng frame đầu ván hai người, Classic và Thư pháp. Ảnh Godot dùng scene chính qua renderer Compatibility trên Apple M2, xác minh kích thước từ ảnh viewport. Mỗi tỷ lệ đếm pixel có ít nhất một kênh RGB khác, trên toàn màn hình.

| Viewport | Điểm ảnh khác | Tỷ lệ | Trạng thái |
| --- | ---: | ---: | --- |
| 1280×720 | 436.980 / 921.600 | 47,4154% | chưa đạt |
| 1440×900 | 632.945 / 1.296.000 | 48,8383% | chưa đạt |
| 390×844 | 229.536 / 329.160 | 69,7339% | chưa đạt |
| 844×390 | 222.066 / 329.160 | 67,4645% | chưa đạt |

Nguyên nhân thấy trong ảnh ghép gồm header và thanh điều khiển thiếu chế độ và cài đặt, chat chưa có tương tác, kích thước và vị trí bàn khác, panel cảm ứng bị xếp theo bố cục Godot hiện tại, viền và bóng quân chưa khớp CSS. Các tỷ lệ trên gộp toàn bộ khác biệt, chưa tách đóng góp của từng vùng. Web chụp trên Chrome DPR 1. Godot ghi ra ảnh viewport có số pixel đúng kích thước đích, trên màn hình macOS scale 2. Chưa khóa cùng trình raster font.

Chạy lại bằng `python3 Verification/capture-godot-classic.py` từ thư mục project sau khi build. Công cụ cần Pillow và dùng ảnh `web-interactions/*-local-startup.png`. Kết quả trong `godot-classic/` gồm ảnh Godot, ảnh ghép Web trái/Godot phải, diff RGB và log renderer.

Smoke test headless đã chạy scene và gửi input qua viewport. Các bước click, kéo hợp lệ/sai, khóa input trong replay, đầu hàng, ván mới, resize và tap mô phỏng đều qua. Chưa xác minh input trên thiết bị cảm ứng thật hoặc timeline frame-by-frame. Ván Local có bước replay thủ công và tự động. Các phần AI, Coach, Elo, lưu/khôi phục, PvP, audio, bốn theme còn lại và mười một lựa chọn chữ còn lại chưa triển khai.
