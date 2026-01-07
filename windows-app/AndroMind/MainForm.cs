using AndroMind.ViewModels;
using AndroMind.Services;
using AndroMind.Models;
using Microsoft.Extensions.DependencyInjection;

namespace AndroMind;

public partial class MainForm : Form
{
    private readonly MainViewModel _viewModel;
    private readonly IDeviceManager _deviceManager;
    private readonly ILLMService _llmService;

    // UI Controls
    private Panel _headerPanel = null!;
    private Label _titleLabel = null!;
    private Label _statusLabel = null!;
    private Panel _mainPanel = null!;
    private RichTextBox _chatDisplay = null!;
    private Panel _inputPanel = null!;
    private TextBox _commandInput = null!;
    private Button _sendButton = null!;
    private Button _setupButton = null!;
    private ComboBox _deviceComboBox = null!;

    public MainForm(MainViewModel viewModel, IDeviceManager deviceManager, ILLMService llmService)
    {
        _viewModel = viewModel;
        _deviceManager = deviceManager;
        _llmService = llmService;
        
        InitializeComponent();
        SetupEventHandlers();
        
        // Initialize async
        _ = InitializeAsync();
    }

    private void InitializeComponent()
    {
        // Form properties
        this.Size = new Size(1000, 700);
        this.Text = "AndroMind - Android Automation";
        this.StartPosition = FormStartPosition.CenterScreen;
        this.MinimumSize = new Size(800, 600);

        // Header Panel
        _headerPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 60,
            BackColor = Color.FromArgb(45, 45, 48)
        };

        _titleLabel = new Label
        {
            Text = "🤖 AndroMind - Android Automation",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 14, FontStyle.Bold),
            Location = new Point(20, 20),
            AutoSize = true
        };

        _statusLabel = new Label
        {
            Text = "Starting up...",
            ForeColor = Color.Orange,
            Font = new Font("Segoe UI", 9),
            Location = new Point(20, 40),
            AutoSize = true
        };

        // Device selection
        _deviceComboBox = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Size = new Size(200, 25),
            Location = new Point(400, 18),
            Enabled = false
        };

        _setupButton = new Button
        {
            Text = "Setup Device",
            Size = new Size(100, 25),
            Location = new Point(620, 18),
            BackColor = Color.FromArgb(0, 120, 215),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Enabled = false
        };

        _headerPanel.Controls.AddRange(new Control[] { _titleLabel, _statusLabel, _deviceComboBox, _setupButton });

        // Main Panel
        _mainPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Padding = new Padding(20)
        };

        // Chat Display
        _chatDisplay = new RichTextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            BackColor = Color.FromArgb(248, 249, 250),
            BorderStyle = BorderStyle.None,
            Font = new Font("Segoe UI", 10),
            Margin = new Padding(0, 0, 0, 10)
        };

        // Input Panel
        _inputPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 50,
            BackColor = Color.White,
            Padding = new Padding(0, 10, 0, 0)
        };

        _commandInput = new TextBox
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 11),
            Margin = new Padding(0, 0, 10, 0),
            PlaceholderText = "Type your command here... (e.g., 'Open WhatsApp and send hello to John')"
        };

        _sendButton = new Button
        {
            Text = "Send",
            Dock = DockStyle.Right,
            Width = 80,
            BackColor = Color.FromArgb(0, 120, 215),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Enabled = false
        };

        _inputPanel.Controls.AddRange(new Control[] { _commandInput, _sendButton });
        _mainPanel.Controls.AddRange(new Control[] { _chatDisplay, _inputPanel });

        // Add to form
        this.Controls.AddRange(new Control[] { _headerPanel, _mainPanel });

        // Welcome message
        AddChatMessage("🤖 AndroMind", "Welcome to AndroMind! Your intelligent Android automation assistant.\n\nTo get started:\n1. Connect your Android device via USB\n2. Enable USB debugging in Developer Options\n3. Click 'Setup Device' to install the Portal app\n4. Start giving commands in natural language!", Color.Blue);
    }

    private void SetupEventHandlers()
    {
        _sendButton.Click += SendButton_Click;
        _setupButton.Click += SetupButton_Click;
        _commandInput.KeyDown += CommandInput_KeyDown;
        _deviceComboBox.SelectedIndexChanged += DeviceComboBox_SelectedIndexChanged;

        // Device manager events
        _deviceManager.DeviceConnected += DeviceManager_DeviceConnected;
        _deviceManager.DeviceDisconnected += DeviceManager_DeviceDisconnected;
        _deviceManager.PropertyChanged += DeviceManager_PropertyChanged;
    }

    private async Task InitializeAsync()
    {
        try
        {
            UpdateStatus("Checking ADB connection...", Color.Orange);
            
            var adbService = Program.Services.GetRequiredService<IAdbService>();
            var isAdbAvailable = await adbService.IsAdbAvailableAsync();
            
            if (!isAdbAvailable)
            {
                UpdateStatus("ADB not found. Please install Android SDK Platform Tools.", Color.Red);
                AddChatMessage("❌ Setup Required", "ADB (Android Debug Bridge) is not installed or not in PATH.\n\nPlease:\n1. Install Android Studio, or\n2. Download platform-tools from https://developer.android.com/studio/releases/platform-tools\n3. Add ADB to your system PATH", Color.Red);
                return;
            }

            UpdateStatus("Starting device scanning...", Color.Orange);
            await _deviceManager.StartDeviceScanningAsync();
            
            // Check LLM configuration
            if (!_llmService.IsConfigured)
            {
                AddChatMessage("⚠️ Configuration", "LLM service is not configured. Please set your OpenAI API key in environment variables (OPENAI_API_KEY) to enable AI features.", Color.Orange);
            }
            else
            {
                AddChatMessage("✅ AI Ready", $"Connected to {_llmService.CurrentProvider} for intelligent command processing.", Color.Green);
            }

            UpdateStatus("Ready - Waiting for device connection...", Color.Green);
        }
        catch (Exception ex)
        {
            UpdateStatus("Initialization failed", Color.Red);
            AddChatMessage("❌ Error", $"Failed to initialize: {ex.Message}", Color.Red);
        }
    }

    private void AddChatMessage(string sender, string message, Color senderColor)
    {
        if (_chatDisplay.InvokeRequired)
        {
            _chatDisplay.Invoke(() => AddChatMessage(sender, message, senderColor));
            return;
        }

        _chatDisplay.SelectionStart = _chatDisplay.TextLength;
        _chatDisplay.SelectionLength = 0;

        // Add timestamp
        _chatDisplay.SelectionColor = Color.Gray;
        _chatDisplay.AppendText($"[{DateTime.Now:HH:mm:ss}] ");

        // Add sender
        _chatDisplay.SelectionColor = senderColor;
        _chatDisplay.SelectionFont = new Font(_chatDisplay.Font, FontStyle.Bold);
        _chatDisplay.AppendText($"{sender}: ");

        // Add message
        _chatDisplay.SelectionColor = Color.Black;
        _chatDisplay.SelectionFont = new Font(_chatDisplay.Font, FontStyle.Regular);
        _chatDisplay.AppendText($"{message}\n\n");

        // Scroll to bottom
        _chatDisplay.SelectionStart = _chatDisplay.TextLength;
        _chatDisplay.ScrollToCaret();
    }

    private void UpdateStatus(string status, Color color)
    {
        if (_statusLabel.InvokeRequired)
        {
            _statusLabel.Invoke(() => UpdateStatus(status, color));
            return;
        }

        _statusLabel.Text = status;
        _statusLabel.ForeColor = color;
    }

    private async void SendButton_Click(object? sender, EventArgs e)
    {
        await ProcessCommandAsync();
    }

    private async void CommandInput_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter && !e.Shift)
        {
            e.Handled = true;
            await ProcessCommandAsync();
        }
    }

    private async Task ProcessCommandAsync()
    {
        var command = _commandInput.Text.Trim();
        if (string.IsNullOrEmpty(command)) return;

        _commandInput.Clear();
        _sendButton.Enabled = false;

        AddChatMessage("👤 You", command, Color.DarkBlue);

        try
        {
            if (_deviceManager.CurrentDevice == null)
            {
                AddChatMessage("❌ Error", "No device selected. Please connect and setup a device first.", Color.Red);
                return;
            }

            AddChatMessage("🤖 AndroMind", "Processing your command...", Color.Blue);

            if (!_llmService.IsConfigured)
            {
                AddChatMessage("❌ Error", "AI service is not configured. Please set your OpenAI API key.", Color.Red);
                return;
            }

            var deviceState = await _deviceManager.GetDeviceStateAsync();
            var response = await _llmService.ProcessCommandAsync(command, deviceState);

            AddChatMessage("🤖 AndroMind", response, Color.Blue);
        }
        catch (Exception ex)
        {
            AddChatMessage("❌ Error", $"Failed to process command: {ex.Message}", Color.Red);
        }
        finally
        {
            _sendButton.Enabled = true;
        }
    }

    private async void SetupButton_Click(object? sender, EventArgs e)
    {
        if (_deviceComboBox.SelectedItem is not string deviceId)
        {
            MessageBox.Show("Please select a device first.", "No Device Selected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _setupButton.Enabled = false;
        try
        {
            AddChatMessage("🔧 Setup", $"Setting up device {deviceId}...", Color.Orange);
            
            var success = await _deviceManager.SetupDeviceAsync(deviceId);
            
            if (success)
            {
                AddChatMessage("✅ Setup Complete", "Device setup completed successfully! You can now send commands.", Color.Green);
                _sendButton.Enabled = true;
            }
            else
            {
                AddChatMessage("❌ Setup Failed", "Device setup failed. Please check the device connection and try again.", Color.Red);
            }
        }
        finally
        {
            _setupButton.Enabled = true;
        }
    }

    private async void DeviceComboBox_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_deviceComboBox.SelectedItem is string deviceId)
        {
            await _deviceManager.SelectDeviceAsync(deviceId);
        }
    }

    private void DeviceManager_DeviceConnected(object? sender, DeviceEventArgs e)
    {
        this.Invoke(() =>
        {
            _deviceComboBox.Items.Add(e.Device.DeviceId);
            if (_deviceComboBox.Items.Count == 1)
            {
                _deviceComboBox.SelectedIndex = 0;
            }
            _deviceComboBox.Enabled = true;
            _setupButton.Enabled = true;
            
            AddChatMessage("📱 Device Connected", $"Device {e.Device.Name} connected successfully!", Color.Green);
        });
    }

    private void DeviceManager_DeviceDisconnected(object? sender, DeviceEventArgs e)
    {
        this.Invoke(() =>
        {
            _deviceComboBox.Items.Remove(e.Device.DeviceId);
            if (_deviceComboBox.Items.Count == 0)
            {
                _deviceComboBox.Enabled = false;
                _setupButton.Enabled = false;
                _sendButton.Enabled = false;
            }
            
            AddChatMessage("📱 Device Disconnected", $"Device {e.Device.Name} disconnected.", Color.Orange);
        });
    }

    private void DeviceManager_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(IDeviceManager.CurrentDevice))
        {
            this.Invoke(() =>
            {
                var hasDevice = _deviceManager.CurrentDevice != null;
                _sendButton.Enabled = hasDevice && _deviceManager.CurrentDevice?.IsPortalReady == true;
                
                if (hasDevice)
                {
                    UpdateStatus($"Connected to {_deviceManager.CurrentDevice!.Name}", Color.Green);
                }
            });
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _deviceManager?.Dispose();
        base.OnFormClosed(e);
    }
}