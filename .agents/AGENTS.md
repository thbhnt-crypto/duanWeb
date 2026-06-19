# Quy Tắc Làm Việc (Project Rules)

Khi làm việc trên dự án này, cần tuân thủ các quy tắc nghiêm ngặt sau đây:

1. **Cho phép rõ ràng**: Khi làm bất kỳ việc gì trong dự án, phải có lệnh hoặc được người dùng cho phép rõ ràng thì mới tiến hành.
2. **Hỏi khi chưa rõ**: Nếu có chỗ nào chưa rõ, thiếu thông tin, hoặc có nhiều cách xử lý khác nhau thì phải hỏi lại người dùng trước.
3. **Note yêu cầu trước**: Trước khi làm các chức năng lớn, chúng ta sẽ note yêu cầu trước, sau khi xong note mới lập kế hoạch công việc.
4. **Phê duyệt kế hoạch**: Sau khi có kế hoạch, chỉ khi người dùng đồng ý cho tiến hành thì mới bắt đầu sửa code.
5. **Không tự ý lan sang phần khác**: Không tự ý làm lan sang phần khác ngoài phạm vi được giao.
6. **4 Giao diện chính**: Dự án có 4 giao diện chính cần giữ đúng luồng:
   - Khách hàng (Customer)
   - Bếp (Kitchen)
   - Thu ngân (Cashier)
   - Admin
7. **Logic thực tế**: Khi làm giao diện hoặc chức năng, phải đảm bảo logic thực tế, các luồng liên kết chặt chẽ với nhau.
8. **Ưu tiên UI/UX**: Với giao diện người dùng, ưu tiên dễ nhìn, dễ dùng, đúng ảnh mẫu hoặc đúng ý người dùng mô tả.
9. **Báo cáo lỗi nghiệp vụ**: Nếu phát hiện lỗi hoặc điểm bất hợp lý trong luồng nghiệp vụ, phải báo người dùng biết thay vì tự quyết âm thầm.
10. **Báo cáo sau khi hoàn thành**: Sau khi làm xong phải kiểm tra lại và báo rõ đã làm gì, còn gì chưa làm nếu có.

---

# Quy Trình Làm Việc (Work Process)

Chúng ta sẽ thực hiện công việc theo từng bước sau để đảm bảo chất lượng và đúng tiến độ:

1. **Bạn nêu yêu cầu**: Bạn mô tả chức năng, giao diện, lỗi, hoặc gửi ảnh mẫu.
2. **Mình ghi note yêu cầu**: Mình tóm tắt lại các ý cần làm để tránh hiểu sai.
3. **Làm rõ thông tin**: Nếu có chỗ chưa rõ, mình hỏi lại bạn trước.
4. **Chốt phạm vi**: Xác định làm phần nào trước, phần nào để sau. Ví dụ: khách hàng, thu ngân, admin, bếp.
5. **Lên plan công việc**: Mình lập danh sách các việc cần làm, thứ tự làm, luồng nghiệp vụ và các file/khu vực có thể bị ảnh hưởng.
6. **Chờ bạn duyệt**: Mình chưa sửa code cho tới khi bạn nói rõ như “oke tiến hành”, “làm đi”, “bắt đầu”.
7. **Tiến hành thực hiện**: Mình đọc lại phần liên quan, sửa đúng phạm vi đã duyệt, không tự ý lan sang phần khác.
8. **Kiểm tra sau khi làm**: Build/test/chạy giao diện nếu cần, kiểm tra lỗi hiển thị và logic.
9. **Báo kết quả**: Mình nói rõ đã làm xong gì, kiểm tra ra sao, có lỗi hay phần nào chưa hoàn tất không.
10. **Bạn xem lại**: Nếu bạn thấy cần chỉnh thêm, chúng ta tiếp tục note yêu cầu mới rồi lặp lại quy trình.
