# ℹ️ ABOUT PROJECT: ADB CAPTURE V2

## 📱 Tầm nhìn
Xây dựng một công cụ hỗ trợ Automation và Capture màn hình giả lập Android (ADB) siêu nhẹ, khởi động tức thì và không phụ thuộc vào .NET Runtime của người dùng.

## 🏗 Cấu trúc Solution (.NET 10)
- **ADBCapture.App (WPF):** Giao diện chính, tối ưu hóa Native AOT.
- **ADBCapture.Core:** Logic xử lý hình ảnh, tọa độ và OCR.
- **ADBCapture.AdbHandler:** Module tương tác trực tiếp với ADB Server.

## 🎯 Giá trị cốt lõi
- **Portable:** File .exe duy nhất, không cần cài đặt môi trường.
- **Speed:** Tốc độ phản hồi dưới 10ms cho các thao tác click/capture.
- **Stability:** Quản lý tài nguyên chặt chẽ, không leak memory khi capture liên tục.