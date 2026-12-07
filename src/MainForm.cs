namespace TextTyper;

public sealed class MainForm : Form
{
    private const int CountdownSeconds = 5;

    private readonly TextBox _textBox = new();
    private readonly NumericUpDown _delayBox = new();
    private readonly Button _startButton = new();
    private readonly Label _statusLabel = new();
    private volatile bool _formClosing;

    public MainForm()
    {
        Text = "تایپ‌کننده‌ی متن";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(560, 420);
        MinimumSize = new Size(400, 300);
        Font = new Font("Segoe UI", 9F);

        _textBox.Multiline = true;
        _textBox.ScrollBars = ScrollBars.Vertical;
        _textBox.AcceptsReturn = true;
        _textBox.AcceptsTab = true;
        _textBox.RightToLeft = RightToLeft.Yes;
        _textBox.Location = new Point(12, 12);
        _textBox.Size = new Size(536, 280);
        _textBox.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

        var delayLabel = new Label
        {
            Text = "تأخیر بین کاراکترها (میلی‌ثانیه):",
            AutoSize = true,
            Location = new Point(12, 316),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left
        };

        _delayBox.Minimum = 0;
        _delayBox.Maximum = 2000;
        _delayBox.Increment = 5;
        _delayBox.Value = 30;
        _delayBox.Location = new Point(250, 312);
        _delayBox.Size = new Size(80, 23);
        _delayBox.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;

        _startButton.Text = "شروع تایپ";
        _startButton.Location = new Point(408, 306);
        _startButton.Size = new Size(140, 36);
        _startButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        _startButton.Click += StartButton_Click;

        _statusLabel.Text = "متن را وارد کنید، سپس «شروع تایپ» را بزنید. برای توقف در هر لحظه Esc را فشار دهید.";
        _statusLabel.Location = new Point(12, 350);
        _statusLabel.Size = new Size(384, 40);
        _statusLabel.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

        Controls.AddRange(new Control[] { _textBox, delayLabel, _delayBox, _startButton, _statusLabel });
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _formClosing = true;
        base.OnFormClosing(e);
    }

    private async void StartButton_Click(object? sender, EventArgs e)
    {
        string text = _textBox.Text;
        if (text.Length == 0)
        {
            SetStatus("متنی برای تایپ وجود ندارد.");
            return;
        }

        _startButton.Enabled = false;
        _delayBox.Enabled = false;
        try
        {
            for (int remaining = CountdownSeconds; remaining > 0; remaining--)
            {
                if (IsStopRequested())
                {
                    SetStatus("لغو شد.");
                    return;
                }

                SetStatus($"{remaining} ثانیه تا شروع تایپ. پنجره‌ی مقصد را فعال کنید...");
                await Task.Delay(1000);
            }

            if (IsStopRequested())
            {
                SetStatus("لغو شد.");
                return;
            }

            SetStatus("در حال تایپ... برای توقف Esc را بزنید.");
            int delay = (int)_delayBox.Value;
            TypingResult result = await Task.Run(() => KeyboardTyper.Type(text, delay, IsStopRequested));
            SetStatus(DescribeResult(result));
        }
        finally
        {
            if (!IsDisposed)
            {
                _startButton.Enabled = true;
                _delayBox.Enabled = true;
            }
        }
    }

    private bool IsStopRequested() => _formClosing || KeyboardTyper.IsEscapePressed();

    private void SetStatus(string message)
    {
        if (!IsDisposed)
            _statusLabel.Text = message;
    }

    private static string DescribeResult(TypingResult result) => result.Status switch
    {
        TypingStatus.Completed => "تایپ با موفقیت تمام شد.",
        TypingStatus.StoppedByUser => "تایپ با Esc متوقف شد.",
        TypingStatus.TargetIsOwnWindow =>
            "پنجره‌ی فعال همین برنامه بود، پس تایپ متوقف شد. پنجره‌ی مقصد را فعال کنید و دوباره شروع کنید.",
        TypingStatus.SendFailed => "ارسال ورودی به سیستم انجام نشد: " + result.Error,
        _ => "وضعیت نامشخص."
    };
}
