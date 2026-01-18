using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Shapes;
using ADBCapture.App.Native;
using ADBCapture.ViewModels;

namespace ADBCapture.App;

/// <summary>
/// Main window with Mica backdrop and crop overlay interaction.
/// </summary>
public partial class MainWindow : Window
{
    private MainViewModel ViewModel => (MainViewModel)DataContext;
    
    private Point _cropStartPoint;
    private bool _isDragging;
    
    public MainWindow()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }
    
    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        // Apply Mica backdrop
        ApplyMicaBackdrop();
        
        // Auto-refresh devices on startup
        if (ViewModel.RefreshDevicesCommand.CanExecute(null))
        {
            ViewModel.RefreshDevicesCommand.Execute(null);
        }
    }
    
    private void ApplyMicaBackdrop()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != IntPtr.Zero)
        {
            WindowBackdrop.ApplyMica(hwnd, useDarkMode: true);
        }
    }
    
    // ============ Crop Overlay Handlers ============
    
    private void CropCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (ViewModel.CapturedImage is null) return;
        
        _cropStartPoint = e.GetPosition(CropCanvas);
        _isDragging = true;
        CropCanvas.CaptureMouse();
        
        // Initialize crop rectangle
        Canvas.SetLeft(CropRect, _cropStartPoint.X);
        Canvas.SetTop(CropRect, _cropStartPoint.Y);
        CropRect.Width = 0;
        CropRect.Height = 0;
        CropRect.Visibility = Visibility.Visible;
        
        ViewModel.IsCropEnabled = true;
    }
    
    private void CropCanvas_MouseMove(object sender, MouseEventArgs e)
    {
        if (!_isDragging) return;
        
        var currentPoint = e.GetPosition(CropCanvas);
        
        // Calculate rectangle bounds
        double x = Math.Min(_cropStartPoint.X, currentPoint.X);
        double y = Math.Min(_cropStartPoint.Y, currentPoint.Y);
        double width = Math.Abs(currentPoint.X - _cropStartPoint.X);
        double height = Math.Abs(currentPoint.Y - _cropStartPoint.Y);
        
        // Update visual
        Canvas.SetLeft(CropRect, x);
        Canvas.SetTop(CropRect, y);
        CropRect.Width = width;
        CropRect.Height = height;
        
        // Convert to image coordinates
        UpdateCropCoordinates(x, y, width, height);
    }
    
    private void CropCanvas_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isDragging) return;
        
        _isDragging = false;
        CropCanvas.ReleaseMouseCapture();
        
        // If too small, hide
        if (CropRect.Width < 5 || CropRect.Height < 5)
        {
            CropRect.Visibility = Visibility.Collapsed;
            ViewModel.IsCropEnabled = false;
            ViewModel.CropWidth = 0;
            ViewModel.CropHeight = 0;
        }
        
        // Record tap if recording and crop was tiny (click)
        if (ViewModel.IsRecording && CropRect.Width < 10 && CropRect.Height < 10)
        {
            // Calculate tap coordinates
            var clickPoint = e.GetPosition(CropCanvas);
            
            double canvasWidth = CropCanvas.ActualWidth;
            double canvasHeight = CropCanvas.ActualHeight;
            double imageWidth = ViewModel.CaptureWidth;
            double imageHeight = ViewModel.CaptureHeight;
            
            if (imageWidth > 0 && imageHeight > 0)
            {
                double scale = Math.Min(canvasWidth / imageWidth, canvasHeight / imageHeight);
                double displayWidth = imageWidth * scale;
                double displayHeight = imageHeight * scale;
                double offsetX = (canvasWidth - displayWidth) / 2;
                double offsetY = (canvasHeight - displayHeight) / 2;
                
                double imageX = (clickPoint.X - offsetX) / scale;
                double imageY = (clickPoint.Y - offsetY) / scale;
                
                if (imageX >= 0 && imageX <= imageWidth && imageY >= 0 && imageY <= imageHeight)
                {
                    ViewModel.RecordTap(imageX, imageY);
                }
            }
        }
    }
    
    private void UpdateCropCoordinates(double x, double y, double width, double height)
    {
        if (ViewModel.CapturedImage is null) return;
        
        // Get the actual image display size
        double canvasWidth = CropCanvas.ActualWidth;
        double canvasHeight = CropCanvas.ActualHeight;
        
        double imageWidth = ViewModel.CaptureWidth;
        double imageHeight = ViewModel.CaptureHeight;
        
        if (imageWidth <= 0 || imageHeight <= 0) return;
        
        // Calculate scale (Uniform stretch)
        double scaleX = canvasWidth / imageWidth;
        double scaleY = canvasHeight / imageHeight;
        double scale = Math.Min(scaleX, scaleY);
        
        // Calculate offset (centered image)
        double displayWidth = imageWidth * scale;
        double displayHeight = imageHeight * scale;
        double offsetX = (canvasWidth - displayWidth) / 2;
        double offsetY = (canvasHeight - displayHeight) / 2;
        
        // Convert screen coords to image coords
        ViewModel.CropX = (x - offsetX) / scale;
        ViewModel.CropY = (y - offsetY) / scale;
        ViewModel.CropWidth = width / scale;
        ViewModel.CropHeight = height / scale;
        
        // Clamp to image bounds
        ViewModel.CropX = Math.Max(0, Math.Min(imageWidth, ViewModel.CropX));
        ViewModel.CropY = Math.Max(0, Math.Min(imageHeight, ViewModel.CropY));
    }
}
