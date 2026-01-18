# 🛠 TECHNICAL CONSTRAINTS

## ⚙️ Core Runtime
- **Framework:** .NET 10 (Preview/Current).
- **Compiler:** Native AOT (Ahead-Of-Time).
- **Target OS:** Windows 10/11 x64.

## 🚫 Ràng buộc quan trọng (AOT Safe)
- **KHÔNG Reflection:** Tuyệt đối không sử dụng `System.Reflection` động.
- **KHÔNG Dynamic:** Tránh sử dụng kiểu `dynamic` và `ExpandoObject`.
- **NuGet Compatibility:** Chỉ sử dụng các thư viện hỗ trợ Trimming và AOT (ví dụ: `CommunityToolkit.Mvvm`).
- **Serialization:** Sử dụng `System.Text.Json` với Source Generators thay vì Newtonsoft.Json.

## 📦 Công nghệ tích hợp
- **UI:** WPF (Windows Presentation Foundation) hiện đại.
- **OCR:** Tesseract OCR (AOT compatible wrapper).
- **ADB:** Custom Socket-based ADB Client.