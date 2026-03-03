using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using KnobsterVoice.V2.Application.Abstractions;
using Forms = System.Windows.Forms;

namespace KnobsterVoice.V2.Infrastructure.Tray;

public sealed class TrayIconService : ITrayIconService
{
    private readonly IUiDispatcher _uiDispatcher;
    private Forms.NotifyIcon? _notifyIcon;
    private Icon? _trayIcon;
    private TrayStatus _currentStatus = TrayStatus.Disconnected;
    private bool _isDisposed;

    public TrayIconService(IUiDispatcher uiDispatcher)
    {
        _uiDispatcher = uiDispatcher;
    }

    public void Initialize(Action onConnect, Action onDisconnect, Action onSettings, Action onEditor, Action onShowLog, Action onExit)
    {
        _uiDispatcher.Invoke(() =>
        {
            if (_notifyIcon is not null)
            {
                return;
            }

            _trayIcon = CreateBallIconForStatus(_currentStatus);

            var menu = new Forms.ContextMenuStrip();
            menu.Items.Add(CreateMenuItem("Connect", onConnect, null));
            menu.Items.Add(CreateMenuItem("Disconnect", onDisconnect, SystemIcons.Error.ToBitmap()));
            menu.Items.Add(CreateMenuItem("Settings", onSettings, null));
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add(CreateMenuItem("Editor", onEditor, null));
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add(CreateMenuItem("Show log", onShowLog, null));
            menu.Items.Add(CreateMenuItem("Exit", onExit, null));

            _notifyIcon = new Forms.NotifyIcon
            {
                Icon = _trayIcon,
                Text = "KnobsterVoice",
                Visible = true,
                ContextMenuStrip = menu
            };
        });
    }

    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _uiDispatcher.Invoke(() =>
        {
            if (_notifyIcon is not null)
            {
                _notifyIcon.Visible = false;
                _notifyIcon.ContextMenuStrip?.Dispose();
                _notifyIcon.Dispose();
                _notifyIcon = null;
            }

            _trayIcon?.Dispose();
            _trayIcon = null;
        });

        _isDisposed = true;
    }

    public void SetStatus(TrayStatus status)
    {
        if (_isDisposed)
        {
            return;
        }

        _uiDispatcher.Invoke(() =>
        {
            SetStatusInternal(status);
        });
    }

    private void SetStatusInternal(TrayStatus status)
    {
        _currentStatus = status;

        if (_notifyIcon is null)
        {
            return;
        }

        _trayIcon?.Dispose();
        _trayIcon = CreateBallIconForStatus(status);
        _notifyIcon.Icon = _trayIcon;
    }

    private static Forms.ToolStripMenuItem CreateMenuItem(string text, Action action, Bitmap? image)
    {
        var item = new Forms.ToolStripMenuItem(text)
        {
            Image = image,
            ImageScaling = Forms.ToolStripItemImageScaling.SizeToFit
        };
        item.Click += (_, _) => action();
        return item;
    }

    private static Icon CreateBallIconForStatus(TrayStatus status)
    {
        return status switch
        {
            TrayStatus.Searching => CreateBallIcon(Color.FromArgb(220, 210, 30), Color.FromArgb(130, 120, 20), Color.Black),
            TrayStatus.Connected => CreateBallIcon(Color.FromArgb(30, 180, 60), Color.FromArgb(20, 110, 40), Color.White),
            _ => CreateBallIcon(Color.FromArgb(220, 0, 0), Color.FromArgb(120, 0, 0), Color.White)
        };
    }

    private static Icon CreateBallIcon(Color fillColor, Color borderColor, Color letterColor)
    {
        using var bitmap = new Bitmap(64, 64, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using var graphics = Graphics.FromImage(bitmap);

        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(Color.Transparent);

        using var fillBrush = new SolidBrush(fillColor);
        using var borderPen = new Pen(borderColor, 3f);
        using var letterBrush = new SolidBrush(letterColor);
        using var letterFont = new Font("Segoe UI", 30f, FontStyle.Bold, GraphicsUnit.Pixel);
        using var letterFormat = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        };
        graphics.FillEllipse(fillBrush, 6, 6, 52, 52);
        graphics.DrawEllipse(borderPen, 6, 6, 52, 52);
        graphics.DrawString("K", letterFont, letterBrush, new RectangleF(7, 7, 50, 50), letterFormat);

        nint iconHandle = bitmap.GetHicon();
        try
        {
            using var icon = Icon.FromHandle(iconHandle);
            return (Icon)icon.Clone();
        }
        finally
        {
            DestroyIcon(iconHandle);
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(nint hIcon);
}