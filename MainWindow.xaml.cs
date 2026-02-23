using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Windows.Media;
using AIChat.Models;
using AIChat.Services;
using Microsoft.Win32;
using System.Windows.Threading;
using System.Runtime.InteropServices;

namespace AIChat
{
    public partial class MainWindow : Window
    {
        private readonly ConversationStorage _storage;
        private readonly AIChatService? _chatService;
        private readonly ScreenshotService? _screenshotService;
        private Conversation? _currentConversation;
        private ObservableCollection<PendingImage> _pendingImages = new ObservableCollection<PendingImage>();
        private bool _isMaximized = false;

        private const int  WM_SYSCOMMAND = 0x0112;
        private const int  SC_SIZE = 0xF000;
        private const int  WMSZ_LEFT = 1; 
        private const int  WMSZ_RIGHT = 2;
        private const int  WMSZ_TOP = 3;
        private const int  WMSZ_TOPLEFT = 4;
        private const int  WMSZ_TOPRIGHT = 5;
        private const int  WMSZ_BOTTOM = 6;
        private const int  WMSZ_BOTTOMLEFT = 7;
        private const int  WMSZ_BOTTOMRIGHT = 8;

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();
        
        // Auto-screenshot fields
        private System.Windows.Threading.DispatcherTimer? _screenshotTimer;
        private List<string> _screenshotBatch = new List<string>();
        private bool _isUserTyping = false;
        private bool _isAppFocused = false; // Start as false so it captures immediately

        public MainWindow()
        {
            InitializeComponent();
            _storage = new ConversationStorage();
            
            try
            {
                _chatService = new AIChatService();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error initializing AI service: {ex.Message}\n\nPlease set GEMINI_API_KEY or AI_API_KEY environment variable.", 
                    "Configuration Error", MessageBoxButton.OK, MessageBoxImage.Error);
                Application.Current.Shutdown();
                return;
            }

            LoadConversations();
            CreateNewConversation();
            
            // Initialize image thumbnails
            ImageThumbnailsItemsControl.ItemsSource = _pendingImages;
            
            // Add command binding for paste to handle images
            CommandManager.AddExecutedHandler(MessageTextBox, MessageTextBox_PasteExecuted);
            
            // Handle window size changes to update thumbnail sizes
            SizeChanged += MainWindow_SizeChanged;
            
            // Initialize screenshot service and auto-capture
            _screenshotService = new ScreenshotService();
            
            // Start auto-screenshot immediately - don't wait for Loaded
            InitializeAutoScreenshot();
            
            // Track window focus
            Activated += (s, e) => 
            { 
                _isAppFocused = true; 
                UpdateStatusBasedOnState();
            };
            Deactivated += (s, e) => 
            { 
                _isAppFocused = false; 
                UpdateStatusBasedOnState();
            };
            
            // Don't set focus on Load - let Activated event handle it
            // This allows screenshots to start immediately when app opens
            
            // Track typing - reset after 2 seconds of no typing
            var typingTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            typingTimer.Tick += (s, e) => 
            { 
                _isUserTyping = false; 
                typingTimer.Stop();
                UpdateStatusBasedOnState();
            };
            
            MessageTextBox.KeyDown += (s, e) => 
            { 
                _isUserTyping = true; 
                typingTimer.Stop();
                typingTimer.Start();
                UpdateStatusBasedOnState();
            };
            MessageTextBox.GotFocus += (s, e) => 
            { 
                
                UpdateStatusBasedOnState();
            };
            MessageTextBox.LostFocus += (s, e) => 
            { 
                _isUserTyping = false; 
                typingTimer.Stop();
                UpdateStatusBasedOnState();
            };
            
            // Initial status update
            UpdateStatusBasedOnState();
        }
        
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // Position window at bottom left of screen
            var workingArea = SystemParameters.WorkArea;
            
            // Position at bottom left (accounting for taskbar)
            Left = 0;
            Top = workingArea.Height - ActualHeight;
            
            // Ensure window is not off-screen
            if (Top < 0) Top = 0;
            if (Left < 0) Left = 0;
        }
        
        private void InitializeAutoScreenshot()
        {
            if (_screenshotTimer != null)
                return; // Already initialized
                
            _screenshotTimer = new System.Windows.Threading.DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(5)
            };
            _screenshotTimer.Tick += ScreenshotTimer_Tick;
            _screenshotTimer.Start();
            
            System.Diagnostics.Debug.WriteLine($"Auto-screenshot timer started. Initial state: _isAppFocused={_isAppFocused}, _isUserTyping={_isUserTyping}");
        }
        
        private async void ScreenshotTimer_Tick(object? sender, EventArgs e)
        {
            // Don't capture if app is focused or user is typing
            if (_isAppFocused || _isUserTyping || _screenshotService == null)
            {
                return;
            }
            
            try
            {
                var screenshotBase64 = _screenshotService.CaptureScreenshotAsBase64();
                _screenshotBatch.Add(screenshotBase64);
                
                System.Diagnostics.Debug.WriteLine($"Screenshot captured. Batch count: {_screenshotBatch.Count}");
                
                // When we have 5 screenshots, send them
                if (_screenshotBatch.Count >= 5)
                {
                    System.Diagnostics.Debug.WriteLine("Sending batch of 5 screenshots...");
                    await SendScreenshotBatch();
                }
            }
            catch (Exception ex)
            {
                // Log error for debugging
                System.Diagnostics.Debug.WriteLine($"Screenshot capture error: {ex.Message}");
            }
        }
        
        private async Task SendScreenshotBatch()
        {
            if (_screenshotBatch.Count == 0 || _chatService == null)
                return;
            
            var batch = _screenshotBatch.ToList();
            _screenshotBatch.Clear();
            
            // Create message with screenshots
            var message = new Message
            {
                Content = "try to give the answer or a tip to solve what you realize the user is doing without describing what is it doing.",
                IsUser = true,
                ImagesBase64 = batch
            };
            
            if (batch.Count > 0)
            {
                message.ImageBase64 = batch[0]; // For backward compatibility
            }
            
            if (_currentConversation == null)
                CreateNewConversation();
            
            // Add message to conversation for API context (but don't display the text in UI)
            _currentConversation!.Messages.Add(message);
            
            // Display only the images in chat (not the text prompt)
            var images = batch.Select(img => LoadImageFromBase64(img)).Where(img => img != null).Cast<BitmapImage>().ToList();
            var viewModel = new MessageViewModel
            {
                Content = "", // Empty content - don't show the prompt text
                IsUser = true,
                HasImage = images.Count > 0,
                ImageSource = images.FirstOrDefault(),
                Images = images
            };
            
            if (MessagesItemsControl.ItemsSource is ObservableCollection<MessageViewModel> messages)
            {
                messages.Add(viewModel);
            }
            else
            {
                MessagesItemsControl.ItemsSource = new ObservableCollection<MessageViewModel> { viewModel };
            }
            
            ScrollToBottom();
            
            // Send to API with full conversation context
            try
            {
                var aiResponse = await _chatService.SendMessageAsync(_currentConversation.Messages, batch);
                
                var aiMessage = new Message
                {
                    Content = aiResponse,
                    IsUser = false
                };
                
                _currentConversation.Messages.Add(aiMessage);
                
                var aiViewModel = new MessageViewModel
                {
                    Content = aiMessage.Content,
                    IsUser = false,
                    HasImage = false
                };
                
                if (MessagesItemsControl.ItemsSource is ObservableCollection<MessageViewModel> messagesList)
                {
                    messagesList.Add(aiViewModel);
                }
                
                ScrollToBottom();
                _storage.SaveConversation(_currentConversation);
                LoadConversations();
            }
            catch
            {
                // Silently ignore API errors
            }
        }
        
        private void MainWindow_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            // Update thumbnail sizes when window is resized
            UpdateThumbnailSizes();
        }
        
        private void UpdateThumbnailSizes()
        {
            // Update all pending images with new thumbnail size
            var newSize = CalculateThumbnailSize();
            foreach (var image in _pendingImages)
            {
                image.ThumbnailSize = newSize;
            }
        }
        
        private void MessageTextBox_PasteExecuted(object sender, ExecutedRoutedEventArgs e)
        {
            if (e.Command == ApplicationCommands.Paste)
            {
                
                Task.Delay(50).ContinueWith(_ =>
                {
                    Dispatcher.Invoke(() =>
                    {
                        CheckClipboardForImage();
                    });
                }, TaskScheduler.Default);
            }
        }
        
        private void CheckClipboardForImage()
        {
            if (Clipboard.ContainsImage())
            {
                var image = Clipboard.GetImage();
                if (image != null)
                {
                    AddImageFromBitmapSource(image);
                }
            }
            else if (Clipboard.ContainsFileDropList())
            {
                var files = Clipboard.GetFileDropList();
                foreach (string? file in files)
                {
                    if (!string.IsNullOrEmpty(file) && IsImageFile(file))
                    {
                        AddImageFromFile(file);
                    }
                }
            }
        }

        private void LoadConversations()
        {
            var conversations = _storage.LoadConversations();
            ConversationsListBox.ItemsSource = conversations.OrderByDescending(c => c.UpdatedAt);
        }

        private void CreateNewConversation()
        {
            _currentConversation = new Conversation
            {
                Title = "New Conversation",
                Messages = new List<Message>()
            };
            MessagesItemsControl.ItemsSource = new ObservableCollection<MessageViewModel>();
            MessageTextBox.Clear();
            _pendingImages.Clear();
            UpdateThumbnailsVisibility();
        }
        
        private void UpdateThumbnailsVisibility()
        {
            if (ThumbnailsBorder != null)
            {
                ThumbnailsBorder.Visibility = _pendingImages.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            }
        }
        
        private double CalculateThumbnailSize()
        {
            // Calculate thumbnail size based on window width and aspect ratio
            // Aim for thumbnails that are about 1/10th of window width, but max 120px, min 60px
            var windowWidth = ActualWidth;
            var baseSize = windowWidth / 10.0;
            var thumbnailSize = Math.Max(60, Math.Min(120, baseSize));
            
            // Adjust based on aspect ratio (wider windows = larger thumbnails)
            var aspectRatio = ActualWidth / Math.Max(ActualHeight, 1);
            if (aspectRatio > 1.5) // Wide window
            {
                thumbnailSize *= 1.2;
            }
            else if (aspectRatio < 1.0) // Tall window
            {
                thumbnailSize *= 0.8;
            }
            
            return Math.Max(60, Math.Min(120, thumbnailSize));
        }

        private void ConversationsListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ConversationsListBox.SelectedItem is Conversation conversation)
            {
                _currentConversation = conversation;
                DisplayMessages(conversation.Messages);
            }
        }

        private void DisplayMessages(List<Message> messages)
        {
            var viewModels = messages.Select(m =>
            {
                var images = new List<BitmapImage?>();
                
                // Get images from new multiple images list
                if (m.ImagesBase64 != null && m.ImagesBase64.Count > 0)
                {
                    images.AddRange(m.ImagesBase64.Select(img => LoadImageFromBase64(img)));
                }
                // Fallback to single image for backward compatibility
                else if (!string.IsNullOrEmpty(m.ImageBase64))
                {
                    images.Add(LoadImageFromBase64(m.ImageBase64!));
                }
                
                return new MessageViewModel
                {
                    Content = m.Content,
                    IsUser = m.IsUser,
                    HasImage = images.Count > 0,
                    ImageSource = images.FirstOrDefault(),
                    Images = images.Where(img => img != null).Cast<BitmapImage>().ToList()
                };
            }).ToList();

            MessagesItemsControl.ItemsSource = new ObservableCollection<MessageViewModel>(viewModels);
            ScrollToBottom();
        }

        private BitmapImage? LoadImageFromBase64(string base64)
        {
            try
            {
                var bytes = Convert.FromBase64String(base64);
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.StreamSource = new MemoryStream(bytes);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.EndInit();
                bitmap.Freeze();
                return bitmap;
            }
            catch
            {
                return null;
            }
        }


        private async void SendButton_Click(object sender, RoutedEventArgs e)
        {
            await SendMessage();
        }

        private async void MessageTextBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                if (Keyboard.Modifiers == ModifierKeys.Shift)
                {
                    // Shift+Enter creates a new line - don't handle it, let it through
                    return;
                }
                
                // Enter without Shift sends the message - prevent default behavior
                e.Handled = true;
                await SendMessage(); // Fire and forget async
            }
        }

        


        private async Task SendMessage()
        {
            var messageText = MessageTextBox.Text.Trim();
            if (string.IsNullOrEmpty(messageText) && _pendingImages.Count == 0)
                return;

            if (_currentConversation == null)
                CreateNewConversation();

            // Get all images
            var imagesBase64 = _pendingImages.Select(img => img.Base64).ToList();

            // Create user message with all images
            var userMessage = new Message
            {
                Content = messageText,
                IsUser = true,
                ImagesBase64 = imagesBase64
            };
            
            // For backward compatibility, also set the first image
            if (imagesBase64.Count > 0)
            {
                userMessage.ImageBase64 = imagesBase64[0];
            }

            _currentConversation!.Messages.Add(userMessage);
            UpdateConversationTitle();

            // Display user message with all images
            var userImages = _pendingImages.Select(img => LoadImageFromBase64(img.Base64)).Where(img => img != null).Cast<BitmapImage>().ToList();
            
            var userViewModel = new MessageViewModel
            {
                Content = userMessage.Content,
                IsUser = true,
                HasImage = userImages.Count > 0,
                ImageSource = userImages.FirstOrDefault(),
                Images = userImages
            };

            if (MessagesItemsControl.ItemsSource is ObservableCollection<MessageViewModel> messages)
            {
                messages.Add(userViewModel);
            }
            else
            {
                MessagesItemsControl.ItemsSource = new ObservableCollection<MessageViewModel> { userViewModel };
            }

            MessageTextBox.Clear();
            var imagesToSend = imagesBase64;
            _pendingImages.Clear();
            UpdateThumbnailsVisibility();
            SendButton.IsEnabled = false;
            MessageTextBox.IsEnabled = false;

            try
            {
                if (_chatService == null)
                {
                    MessageBox.Show("AI service is not initialized.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Get AI response with all images
                var aiResponse = await _chatService.SendMessageAsync(_currentConversation.Messages, imagesToSend);
                
                var aiMessage = new Message
                {
                    Content = aiResponse,
                    IsUser = false
                };

                _currentConversation.Messages.Add(aiMessage);

                var aiViewModel = new MessageViewModel
                {
                    Content = aiMessage.Content,
                    IsUser = false,
                    HasImage = false
                };

                if (MessagesItemsControl.ItemsSource is ObservableCollection<MessageViewModel> messagesList)
                {
                    messagesList.Add(aiViewModel);
                }

                ScrollToBottom();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error sending message: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                SendButton.IsEnabled = true;
                MessageTextBox.IsEnabled = true;
                _storage.SaveConversation(_currentConversation);
                LoadConversations();
            }
        }

        private void UpdateConversationTitle()
        {
            if (_currentConversation == null) return;

            if (_currentConversation.Messages.Count == 1 && string.IsNullOrEmpty(_currentConversation.Title) || _currentConversation.Title == "New Conversation")
            {
                var firstMessage = _currentConversation.Messages[0].Content;
                _currentConversation.Title = firstMessage.Length > 30 
                    ? firstMessage.Substring(0, 30) + "..." 
                    : firstMessage;
            }
        }

        private void UpdateStatusTextBlock(string status)
        {
            Dispatcher.Invoke(() =>
            {
                if (StatusTextBlock != null)
                {
                    StatusTextBlock.Text = status;
                }
            });
        }

        private void UpdateStatusBasedOnState()
        {
            if (_isAppFocused || _isUserTyping || _screenshotService == null)
            {
                UpdateStatusTextBlock("     Watching your screen... (let the app running during your work)");
            }
            else
            {
                UpdateStatusTextBlock("Watching your screen...");
            }
        }

        private void ScrollToBottom()
        {
            ChatScrollViewer.ScrollToEnd();
        }

        private void HandleImagePaste(IDataObject dataObject)
        {
            try
            {
                // Try to get image from clipboard directly (most reliable)
                if (Clipboard.ContainsImage())
                {
                    var image = Clipboard.GetImage();
                    if (image != null)
                    {
                        AddImageFromBitmapSource(image);
                    }
                }
                else if (dataObject.GetDataPresent(DataFormats.Bitmap))
                {
                    // Try to get as BitmapSource
                    var bitmapSource = dataObject.GetData(DataFormats.Bitmap) as BitmapSource;
                    if (bitmapSource != null)
                    {
                        AddImageFromBitmapSource(bitmapSource);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error pasting image: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AddImageFromFile(string filePath)
        {
            if (_chatService == null)
            {
                MessageBox.Show("AI service is not initialized.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            try
            {
                var base64 = _chatService.ConvertImageToBase64(filePath);
                var mimeType = _chatService.GetMimeType(filePath);
                var bitmap = new BitmapImage(new Uri(filePath));
                AddPendingImage(base64, bitmap, mimeType);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading  image: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }


        private void AddImageFromBitmapSource(BitmapSource bitmapSource)
        {
            try
            {
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(bitmapSource));
                
                using (var ms = new MemoryStream())
                {
                    encoder.Save(ms);
                    var bytes = ms.ToArray();
                    var base64 = Convert.ToBase64String(bytes);
                    AddPendingImage(base64, bitmapSource, "image/png");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error processing image: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AddPendingImage(string base64, ImageSource thumbnail, string mimeType)
        {
            var pendingImage = new PendingImage
            {
                Base64 = base64,
                Thumbnail = thumbnail as BitmapImage ?? CreateBitmapImageFromSource(thumbnail),
                ThumbnailSize = CalculateThumbnailSize(),
                MimeType = mimeType
            };
            
            _pendingImages.Add(pendingImage);
            UpdateThumbnailsVisibility();
        }

        private BitmapImage CreateBitmapImageFromSource(ImageSource source)
        {
            if (source is BitmapImage bi)
                return bi;
                
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(source as BitmapSource ?? new System.Windows.Media.Imaging.BitmapImage()));
            
            using (var ms = new MemoryStream())
            {
                encoder.Save(ms);
                ms.Position = 0;
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.StreamSource = ms;
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.EndInit();
                bitmap.Freeze();
                return bitmap;
            }
        }


        private bool IsImageFile(string filePath)
        {
            var extension = Path.GetExtension(filePath).ToLower();
            return extension == ".png" || extension == ".jpg" || extension == ".jpeg" || 
                   extension == ".bmp" || extension == ".gif" || extension == ".webp";
        }

        private void RemoveThumbnail_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is PendingImage image)
            {
                _pendingImages.Remove(image);
                UpdateThumbnailsVisibility();
            }
        }

        private void ImageButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Image files (*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.webp)|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.webp|All files (*.*)|*.*",
                Title = "Select Image"
            };

            if (dialog.ShowDialog() == true)
            {
                AddImageFromFile(dialog.FileName);
            }
        }

        private void NewConversationButton_Click(object sender, RoutedEventArgs e)
        {
            CreateNewConversation();
            ConversationsListBox.SelectedItem = null;
        }

        // Window Controls
        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void MaximizeButton_Click(object sender, RoutedEventArgs e)
        {
            if (_isMaximized)
            {
                WindowState = WindowState.Normal;
                MaximizeButton.Content = "🗖";
                _isMaximized = false;
                UpdateWindowCornerRadius(10);
            }
            else
            {
                WindowState = WindowState.Maximized;
                MaximizeButton.Content = "🗗";
                _isMaximized = true;
                UpdateWindowCornerRadius(0);
            }
        }

        private void UpdateWindowCornerRadius(double radius)
        {
            MainBorder.CornerRadius = new System.Windows.CornerRadius(radius);
            TitleBarBorder.CornerRadius = new System.Windows.CornerRadius(radius, radius, 0, 0);
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Window_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left && e.Source is FrameworkElement element)
            {
                // Don't drag if clicking on resize handles
                if (element.Tag?.ToString()?.StartsWith("Resize") == true || 
                    element.Name?.StartsWith("ResizeHandle") == true)
                {
                    return;
                }
                DragMove();
            }
        }
              
        
        private void ResizeTop_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                ResizeWindow(WMSZ_TOP);
            }
        }

        private void ResizeBottom_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                ResizeWindow(WMSZ_BOTTOM);
            }
        }

        private void ResizeLeft_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                ResizeWindow(WMSZ_LEFT);
            }
        }

        private void ResizeRight_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                ResizeWindow(WMSZ_RIGHT);
            }
        }

        private void ResizeTopLeft_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                ResizeWindow(WMSZ_TOPLEFT);
            }
        }

        private void ResizeTopRight_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if(e.LeftButton == MouseButtonState.Pressed)
            {
                ResizeWindow(WMSZ_TOPRIGHT);
            }
        }

        private void ResizeBottomLeft_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if(e.LeftButton == MouseButtonState.Pressed)
            {
                ResizeWindow(WMSZ_BOTTOMLEFT);
            }
        }

        private void ResizeBottomRight_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                ResizeWindow(WMSZ_BOTTOMRIGHT);
            }
        }
        
        private void ResizeWindow(int direction)
        {
            ReleaseCapture();
            var hwnd = new WindowInteropHelper(this).Handle;
            SendMessage(hwnd, WM_SYSCOMMAND, (IntPtr)(SC_SIZE | direction), IntPtr.Zero);
        }
    }
    
    // ViewModel for message display
    public class MessageViewModel
    {
        public string Content { get; set; } = string.Empty;
        public bool IsUser { get; set; }
        public bool HasImage { get; set; }
        public BitmapImage? ImageSource { get; set; } // For backward compatibility
        public List<BitmapImage> Images { get; set; } = new List<BitmapImage>(); // For multiple images
        public HorizontalAlignment Alignment => IsUser ? HorizontalAlignment.Right : HorizontalAlignment.Left;
    }

    // ViewModel for pending images
    public class PendingImage : System.ComponentModel.INotifyPropertyChanged
    {
        private double _thumbnailSize = 100;     
        public string Base64 { get; set; } = string.Empty;
        public BitmapImage? Thumbnail { get; set; }
        public string MimeType { get; set; } = "image/png";
        public double ThumbnailSize
        {
            get => _thumbnailSize;
            set
            {
                if (_thumbnailSize != value)
                {
                    _thumbnailSize = value;
                    OnPropertyChanged(nameof(ThumbnailSize));
                }
            }
        }
        
        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
        
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(propertyName));
        }
    }
    
    // Value Converter
    public class CountToVisibilityConverter : System.Windows.Data.IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value is int count)
                return count > 0 ? Visibility.Visible : Visibility.Collapsed;
            return Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
  
}
