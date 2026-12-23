using System.Diagnostics;
using Slaktforskning.Models;
using Slaktforskning.Services;
using Slaktforskning.Theme;

namespace Slaktforskning.Forms;

internal sealed class CollectionCopyForm : Form
{
    private readonly string _sourceRoot;

    private readonly CollectionCopyPlanner _planner = new();

    private readonly CopyDestinationValidator _validator = new();

    private readonly CollectionCopyService _copyService = new();

    private readonly DesktopShortcutService _shortcutService = new();

    // ==================================================
    // Controls
    // ==================================================

    private readonly TextBox _destination = new()
    {
        Dock = DockStyle.Fill
    };

    private readonly Button _browseButton =
        CreateButton("Välj...");

    private readonly Button _validateButton =
        CreateButton("Kontrollera destination");

    private readonly Button _startButton =
        CreateButton("Starta kopiering");

    private readonly Button _cancelButton =
        CreateButton("Avbryt");

    private readonly Button _openButton =
        CreateButton("Öppna lokal samling");

    private readonly Button _closeButton =
        CreateButton("Stäng");

    private readonly CheckBox _desktopShortcut = new()
    {
        Text = "Skapa en genväg på skrivbordet",
        AutoSize = true
    };

    private readonly Label _storageInformation = new()
    {
        AutoSize = true,
        Text = "Destinationen har inte kontrollerats."
    };

    private readonly TextBox _validationInformation = new()
    {
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Vertical,
        Dock = DockStyle.Fill,
        Height = 85,
        BackColor = Color.White
    };

    private readonly Label _currentStage = new()
    {
        AutoSize = true,
        Text = "Ingen kopiering pågår."
    };

    private readonly Label _currentFile = new()
    {
        Dock = DockStyle.Fill,
        Height = 25,
        AutoEllipsis = true
    };

    private readonly Label _overallLabel = new()
    {
        AutoSize = true,
        Text = "Kopierad datamängd"
    };

    private readonly Label _fileLabel = new()
    {
        AutoSize = true,
        Text = "Aktuell fil / verifiering"
    };

    private readonly ProgressBar _overallProgress = new()
    {
        Dock = DockStyle.Fill,
        Height = 25,
        Minimum = 0,
        Maximum = 100
    };

    private readonly ProgressBar _fileProgress = new()
    {
        Dock = DockStyle.Fill,
        Height = 25,
        Minimum = 0,
        Maximum = 100
    };

    private readonly Label _speedInformation = new()
    {
        AutoSize = true
    };

    private readonly TextBox _summary = new()
    {
        Dock = DockStyle.Fill,
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Vertical,
        Height = 100,
        BackColor = Color.White
    };

    private readonly System.Windows.Forms.Timer _timer = new()
    {
        Interval = 100
    };

    // ==================================================
    // State
    // ==================================================

    private bool _busy;

    private bool _copying;

    private string? _validatedDestination;

    private CopyDestinationValidationResult? _validation;

    private CancellationTokenSource? _cancellation;

    private CollectionCopyProgress? _latestProgress;

    private CollectionCopyResult? _lastResult;

    // ==================================================
    // Constructor
    // ==================================================

    public CollectionCopyForm(string sourceRoot)
    {
        _sourceRoot = sourceRoot;

        Text = "Kopiera samlingen till datorn";

        Size = new Size(900, 850);

        MinimumSize = new Size(680, 600);

        StartPosition = FormStartPosition.CenterParent;

        AutoScaleMode = AutoScaleMode.Dpi;

        ShowInTaskbar = false;

        BackColor = Palette.Cream;

        ForeColor = Palette.Navy;

        Font = new Font("Segoe UI", 11);

        BuildLayout();

        ConnectEvents();

        string systemDrive =
            Path.GetPathRoot(
                Environment.SystemDirectory)
            ?? @"C:\";

        _destination.Text = Path.Combine(
            systemDrive,
            "Slaktforskning");

        UpdateControls();
    }

    // ==================================================
    // Layout
    // ==================================================

    private void BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(18)
        };

        root.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 100));

        root.RowStyles.Add(
            new RowStyle(SizeType.Percent, 100));

        root.RowStyles.Add(
            new RowStyle(SizeType.AutoSize));

        Controls.Add(root);

        // Scrollable content

        var scroll = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true
        };

        root.Controls.Add(scroll, 0, 0);

        var content = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 1,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink
        };

        content.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 100));

        scroll.Controls.Add(content);

        void AddRow(Control control, int? height = null)
        {
            int row = content.RowCount++;

            content.RowStyles.Add(
                height.HasValue
                    ? new RowStyle(
                        SizeType.Absolute,
                        height.Value)
                    : new RowStyle(
                        SizeType.AutoSize));

            content.Controls.Add(control, 0, row);
        }

        // Heading

        AddRow(new Label
        {
            Text = "Kopiera samlingen till datorn",
            Font = new Font("Georgia", 21),
            AutoSize = true,
            ForeColor = Palette.Navy,
            Margin = new Padding(0, 0, 0, 10)
        });

        AddRow(new Label
        {
            Text =
                "Skapa en lokal kopia av samlingen så att " +
                "programmen kan användas utan USB-minnet.\n" +
                "Den ursprungliga samlingen ändras inte.",
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 12)
        });

        AddRow(new Label
        {
            Text = $"Källa: {_sourceRoot}",
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 12)
        });

        AddRow(new Label
        {
            Text = "Destination:",
            AutoSize = true
        });

        // Destination selection

        var destinationPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 2
        };

        destinationPanel.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 100));

        destinationPanel.ColumnStyles.Add(
            new ColumnStyle(SizeType.AutoSize));

        destinationPanel.Controls.Add(
            _destination, 0, 0);

        destinationPanel.Controls.Add(
            _browseButton, 1, 0);

        AddRow(destinationPanel);

        AddRow(_validateButton);

        AddRow(_storageInformation);

        AddRow(_validationInformation, 90);

        AddRow(_desktopShortcut);

        // Actions

        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = false
        };

        actions.Controls.Add(_startButton);

        actions.Controls.Add(_cancelButton);

        AddRow(actions);

        // Divider

        AddRow(new Panel
        {
            BackColor = Palette.Gold,
            Height = 2,
            Dock = DockStyle.Top,
            Margin = new Padding(0, 12, 0, 12)
        });

        // Progress

        _currentStage.Font = new Font(
            "Segoe UI",
            11,
            FontStyle.Bold);

        AddRow(_currentStage);

        AddRow(_currentFile, 30);

        AddRow(_overallLabel);

        AddRow(_overallProgress, 30);

        AddRow(_fileLabel);

        AddRow(_fileProgress, 30);

        AddRow(_speedInformation);

        AddRow(new Label
        {
            Text = "Resultat",
            AutoSize = true,
            Font = new Font(
                "Georgia",
                14),
            Margin = new Padding(0, 12, 0, 4)
        });

        AddRow(_summary, 110);

        // Footer

        var footer = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 2
        };

        footer.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 50));

        footer.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 50));

        _openButton.Anchor = AnchorStyles.Left;

        _closeButton.Anchor = AnchorStyles.Right;

        footer.Controls.Add(_openButton, 0, 0);

        footer.Controls.Add(_closeButton, 1, 0);

        root.Controls.Add(footer, 0, 1);

        CancelButton = _closeButton;
    }

    // ==================================================
    // Events
    // ==================================================

    private void ConnectEvents()
    {
        _destination.TextChanged += (_, _) =>
            InvalidateValidation();

        _browseButton.Click += (_, _) =>
            BrowseDestination();

        _validateButton.Click += async (_, _) =>
            await ValidateDestinationAsync();

        _startButton.Click += async (_, _) =>
            await StartCopyAsync();

        _cancelButton.Click += (_, _) =>
            RequestCancellation();

        _openButton.Click += (_, _) =>
            OpenLocalCollection();

        _closeButton.Click += (_, _) =>
            Close();

        _timer.Tick += (_, _) =>
            ApplyPendingProgress();

        FormClosing += OnCopyFormClosing;
    }

    // ==================================================
    // Destination selection
    // ==================================================

    private void BrowseDestination()
    {
        using var dialog = new FolderBrowserDialog
        {
            Description =
                "Välj den katalog där släktforskningssamlingen " +
                "ska placeras. En ny underkatalog med namnet " +
                "Slaktforskning skapas.",

            UseDescriptionForTitle = true,

            ShowNewFolderButton = true
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        _destination.Text = Path.Combine(
            dialog.SelectedPath,
            "Slaktforskning");
    }

    private void InvalidateValidation()
    {
        _validation = null;

        _validatedDestination = null;

        _storageInformation.Text =
            "Destinationen har inte kontrollerats.";

        _validationInformation.Clear();

        UpdateControls();
    }

    // ==================================================
    // Validate destination
    // ==================================================

    private async Task ValidateDestinationAsync()
    {
        if (_busy)
            return;

        _validation = null;

        _validatedDestination = null;

        string destination = _destination.Text.Trim();

        _busy = true;

        UpdateControls();

        _validationInformation.Text =
            "Inventerar samlingen och kontrollerar destinationen...";

        try
        {
            var prepared = await Task.Run(() =>
            {
                var plan = _planner.CreatePlan(
                    _sourceRoot,
                    destination);

                var validation = _validator.Validate(plan);

                return (
                    Plan: plan,
                    Validation: validation);
            });

            _validation = prepared.Validation;

            _validatedDestination =
                prepared.Plan.DestinationRoot;

            _storageInformation.Text =
                $"Samlingens storlek: " +
                $"{FormatGiB(prepared.Plan.TotalBytes)}\n" +

                $"Nödvändigt utrymme: " +
                $"{FormatGiB(_validation.RequiredBytes)}\n" +

                $"Tillgängligt utrymme: " +
                $"{FormatGiB(_validation.AvailableBytes)}";

            var messages = new List<string>();

            if (_validation.IsValid)
            {
                messages.Add(
                    "Destinationskontrollen är godkänd.");

                messages.Add(
                    "Skrivbehörigheten prövas när kopieringen startar.");
            }

            foreach (string error in _validation.Errors)
            {
                messages.Add($"FEL: {error}");
            }

            foreach (string warning in _validation.Warnings)
            {
                messages.Add($"VARNING: {warning}");
            }

            _validationInformation.ForeColor =
                !_validation.IsValid
                    ? Color.DarkRed
                    : _validation.Warnings.Count > 0
                        ? Color.DarkGoldenrod
                        : Color.DarkGreen;

            _validationInformation.Text = string.Join(
                Environment.NewLine,
                messages);
        }
        catch (Exception ex)
        {
            _validationInformation.ForeColor =
                Color.DarkRed;

            _validationInformation.Text = ex.Message;

            _validation = null;

            _validatedDestination = null;
        }
        finally
        {
            _busy = false;

            UpdateControls();
        }
    }

    // ==================================================
    // Start copying
    // ==================================================

    private async Task StartCopyAsync()
    {
        if (_busy ||
            _validation?.IsValid != true ||
            _validatedDestination is null)
        {
            return;
        }

        string destination = _validatedDestination;

        bool createShortcut = _desktopShortcut.Checked;

        string confirmation =
            "Hela släktforskningssamlingen kommer att " +
            "kopieras till:\n\n" +
            destination +
            "\n\nDen ursprungliga samlingen ändras inte.";

        if (_validation.Warnings.Count > 0)
        {
            confirmation +=
                "\n\nObservera:\n" +
                string.Join(
                    Environment.NewLine,
                    _validation.Warnings);
        }

        confirmation += "\n\nVill du fortsätta?";

        if (MessageBox.Show(
                this,
                confirmation,
                "Bekräfta kopiering",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2)
            != DialogResult.Yes)
        {
            return;
        }

        _lastResult = null;

        _busy = true;

        _copying = true;

        _summary.Clear();

        _overallProgress.Value = 0;

        _fileProgress.Value = 0;

        _speedInformation.Text = string.Empty;

        _currentStage.Text = "Förbereder kopiering...";

        Interlocked.Exchange(
            ref _latestProgress,
            null);

        using var cts = new CancellationTokenSource();

        _cancellation = cts;

        UpdateControls();

        _timer.Start();

        var progress =
            new InlineProgress<CollectionCopyProgress>(
                update =>
                {
                    Interlocked.Exchange(
                        ref _latestProgress,
                        update);
                });

        try
        {
            CollectionCopyResult result =
                await Task.Run(
                    () => _copyService.CopyAsync(
                        _sourceRoot,
                        destination,
                        progress,
                        cts.Token));

            ApplyPendingProgress();

            _lastResult = result;

            ShowResult(result);

            if (result.IsSuccessful &&
                createShortcut)
            {
                TryCreateShortcut(
                    result.DestinationRoot);
            }

            // The destination may now exist.
            // A new copy requires a new validation.

            _validation = null;

            _validatedDestination = null;

            _validationInformation.Text =
                result.IsSuccessful
                    ? "Den lokala samlingen har skapats."
                    : "Kontrollera destinationen före ett nytt försök.";
        }
        catch (Exception ex)
        {
            LocalState.Log(
                ex,
                "Kopiering av samlingen");

            _currentStage.Text =
                "Kopieringen kunde inte slutföras.";

            _summary.Text = ex.Message;

            _validation = null;

            _validatedDestination = null;
        }
        finally
        {
            _timer.Stop();

            _cancellation = null;

            _copying = false;

            _busy = false;

            UpdateControls();
        }
    }

    // ==================================================
    // Graphical progress
    // ==================================================

    private void ApplyPendingProgress()
    {
        var progress = Interlocked.Exchange(
            ref _latestProgress,
            null);

        if (progress is null)
            return;

        ApplyProgress(progress);
    }

    private void ApplyProgress(
        CollectionCopyProgress progress)
    {
        _currentStage.Text =
            StageText(progress.Stage);

        _currentFile.Text =
            string.IsNullOrWhiteSpace(progress.CurrentFile)
                ? string.Empty
                : $"Aktuell fil: {progress.CurrentFile}";

        SetProgressValue(
            _overallProgress,
            progress.OverallPercentage);

        _overallLabel.Text =
            $"Kopierat: " +
            $"{FormatGiB(progress.BytesCopied)} av " +
            $"{FormatGiB(progress.TotalBytes)} " +
            $"({progress.OverallPercentage:F0} %)";

        double secondaryPercentage =
            progress.Stage switch
            {
                CollectionCopyStage.VerifyingFile =>
                    progress.VerificationPercentage ?? 0,

                CollectionCopyStage.VerifyingCollection =>
                    progress.VerificationPercentage ?? 0,

                CollectionCopyStage.Completed => 100,

                _ => progress.CurrentFilePercentage
            };

        SetProgressValue(
            _fileProgress,
            secondaryPercentage);

        _fileLabel.Text =
            progress.Stage switch
            {
                CollectionCopyStage.VerifyingFile =>
                    $"Verifierar kopierad fil " +
                    $"({secondaryPercentage:F0} %)",

                CollectionCopyStage.VerifyingCollection =>
                    $"Verifierar hela samlingen " +
                    $"({secondaryPercentage:F0} %)",

                CollectionCopyStage.Completed =>
                    "Verifiering slutförd",

                _ =>
                    $"Aktuell fil " +
                    $"({secondaryPercentage:F0} %)"
            };

        if (progress.Stage ==
                CollectionCopyStage.Copying &&
            progress.EstimatedRemaining is TimeSpan remaining)
        {
            _speedInformation.Text =
                $"Genomsnittlig hastighet: " +
                $"{progress.MiBPerSecond:F1} MiB/s\n" +

                $"Uppskattad återstående kopieringstid: " +
                FormatDuration(remaining);
        }
        else
        {
            _speedInformation.Text =
                $"Förfluten tid: " +
                FormatDuration(progress.Elapsed);
        }
    }

    // ==================================================
    // Final result
    // ==================================================

    private void ShowResult(
        CollectionCopyResult result)
    {
        _currentFile.Text = string.Empty;

        var messages = new List<string>();

        switch (result.Status)
        {
            case CollectionCopyStatus.Completed:

                _currentStage.Text =
                    "Kopieringen är slutförd.";

                SetProgressValue(
                    _overallProgress,
                    100);

                SetProgressValue(
                    _fileProgress,
                    100);

                messages.Add(
                    "Den lokala samlingen är skapad och verifierad.");

                messages.Add(
                    $"Plats: {result.DestinationRoot}");

                if (result.Verification is not null)
                {
                    messages.Add(
                        $"Verifierade filer: " +
                        $"{result.Verification.TotalFiles}");

                    messages.Add(
                        $"Ändrade konfigurationer: " +
                        $"{result.Verification.ModifiedConfigurations}");
                }

                _summary.ForeColor = Color.DarkGreen;

                break;

            case CollectionCopyStatus.Cancelled:

                _currentStage.Text =
                    "Kopieringen avbröts.";

                messages.Add(
                    "Ingen färdig lokal samling skapades.");

                _summary.ForeColor = Color.DimGray;

                break;

            case CollectionCopyStatus.Failed:

                _currentStage.Text =
                    "Kopieringen misslyckades.";

                messages.Add(
                    result.ErrorMessage ??
                    "Ett okänt fel uppstod.");

                _summary.ForeColor = Color.DarkRed;

                break;
        }

        messages.Add(
            $"Kopierade och verifierade filer: " +
            $"{result.CompletedFiles}");

        messages.Add(
            $"Kopierad datamängd: " +
            $"{FormatGiB(result.BytesCopied)}");

        messages.Add(
            $"Total tid: {FormatDuration(result.Duration)}");

        if (!string.IsNullOrWhiteSpace(
                result.PartialDirectory))
        {
            messages.Add(string.Empty);

            messages.Add(
                "En ofullständig temporär katalog finns kvar:");

            messages.Add(result.PartialDirectory);

            messages.Add(
                "Använd inte denna som en färdig samling.");
        }

        _summary.Text = string.Join(
            Environment.NewLine,
            messages);

        _speedInformation.Text =
            $"Total tid: {FormatDuration(result.Duration)}";
    }

    // ==================================================
    // Desktop shortcut
    // ==================================================

    private void TryCreateShortcut(
        string collectionRoot)
    {
        try
        {
            string shortcut =
                _shortcutService.CreateShortcut(
                    collectionRoot);

            _summary.AppendText(
                Environment.NewLine +
                $"Skrivbordsgenväg skapad: {shortcut}");
        }
        catch (Exception ex)
        {
            LocalState.Log(
                ex,
                "Skapa skrivbordsgenväg");

            _summary.AppendText(
                Environment.NewLine +
                Environment.NewLine +

                "Samlingen är korrekt kopierad, men " +
                "skrivbordsgenvägen kunde inte skapas.\n" +

                ex.Message);
        }
    }

    // ==================================================
    // Open destination
    // ==================================================

    private void OpenLocalCollection()
    {
        if (_lastResult?.IsSuccessful != true)
            return;

        try
        {
            string root =
                _lastResult.DestinationRoot;

            string executable = Path.Combine(
                root,
                "Slaktforskning.exe");

            Process.Start(new ProcessStartInfo
            {
                FileName = executable,

                WorkingDirectory = root,

                UseShellExecute = false
            });
        }
        catch (Exception ex)
        {
            LocalState.Log(
                ex,
                "Starta lokal samling");

            MessageBox.Show(
                this,
                ex.Message,
                "Startfel",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
    }

    // ==================================================
    // Cancellation and closing
    // ==================================================

    private void RequestCancellation()
    {
        if (!_copying ||
            _cancellation is null)
        {
            return;
        }

        _cancelButton.Enabled = false;

        _currentStage.Text =
            "Avbryter kopieringen...";

        _cancellation.Cancel();
    }

    private void OnCopyFormClosing(
        object? sender,
        FormClosingEventArgs e)
    {
        if (!_busy)
            return;

        e.Cancel = true;

        if (_copying)
        {
            RequestCancellation();
        }
    }

    // ==================================================
    // Control states
    // ==================================================

    private void UpdateControls()
    {
        _destination.Enabled = !_busy;

        _browseButton.Enabled = !_busy;

        _validateButton.Enabled = !_busy;

        _desktopShortcut.Enabled = !_busy;

        _startButton.Enabled =
            !_busy &&
            _validation?.IsValid == true &&
            _validatedDestination is not null;

        _cancelButton.Enabled =
            _copying &&
            _cancellation?.IsCancellationRequested == false;

        _openButton.Enabled =
            !_busy &&
            _lastResult?.IsSuccessful == true;

        _closeButton.Enabled = !_busy;
    }

    // ==================================================
    // Formatting helpers
    // ==================================================

    private static string StageText(
        CollectionCopyStage stage)
    {
        return stage switch
        {
            CollectionCopyStage.Preparing =>
                "Förbereder kopiering...",

            CollectionCopyStage.Copying =>
                "Kopiering pågår...",

            CollectionCopyStage.VerifyingFile =>
                "Verifierar kopierad fil...",

            CollectionCopyStage.VerifyingCollection =>
                "Verifierar hela den lokala samlingen...",

            CollectionCopyStage.Finalizing =>
                "Slutför den lokala samlingen...",

            CollectionCopyStage.Completed =>
                "Kopieringen är slutförd.",

            _ => "Bearbetar samlingen..."
        };
    }

    private static string FormatGiB(long? bytes)
    {
        return bytes.HasValue
            ? $"{bytes.Value / 1073741824d:F2} GiB"
            : "Okänt";
    }

    private static string FormatDuration(TimeSpan time)
    {
        if (time.TotalHours >= 1)
        {
            return
                $"{(int)time.TotalHours} tim " +
                $"{time.Minutes} min " +
                $"{time.Seconds} s";
        }

        if (time.TotalMinutes >= 1)
        {
            return
                $"{(int)time.TotalMinutes} min " +
                $"{time.Seconds} s";
        }

        return $"{(int)time.TotalSeconds} s";
    }

    private static void SetProgressValue(
        ProgressBar progressBar,
        double percentage)
    {
        int value = Math.Clamp(
            (int)Math.Round(percentage),
            0,
            100);

        if (value > progressBar.Value &&
            value < progressBar.Maximum)
        {
            progressBar.Value = value + 1;
        }

        progressBar.Value = value;
    }

    private static Button CreateButton(
        string text)
    {
        var button = new Button
        {
            Text = text,

            AutoSize = true,

            MinimumSize = new Size(120, 35),

            FlatStyle = FlatStyle.Flat,

            BackColor = Color.White,

            ForeColor = Palette.Navy,

            Margin = new Padding(4)
        };

        button.FlatAppearance.BorderColor =
            Palette.Gold;

        return button;
    }

    private sealed class InlineProgress<T> : IProgress<T>
    {
        private readonly Action<T> _handler;

        public InlineProgress(Action<T> handler)
        {
            _handler = handler;
        }

        public void Report(T value)
        {
            _handler(value);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Dispose();
        }

        base.Dispose(disposing);
    }
}