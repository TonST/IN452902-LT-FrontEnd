## Mô tả thay đổi
<!-- Mô tả ngắn gọn tính năng / lỗi đã xử lý và liên kết tới chủ đề IN4211 -->

## Checklist Code Review (IN4211)
- [ ] Tuân thủ Clean Architecture (Domain không phụ thuộc Infrastructure/Api)
- [ ] Tuân thủ SOLID & đặt tên rõ ràng
- [ ] Có Unit Test (xUnit / Moq) hoặc Integration Test (AAA) kèm theo
- [ ] Không lộ secrets / mật khẩu / connection string thật
- [ ] `dotnet test` và `npm run build` đều xanh 100%
