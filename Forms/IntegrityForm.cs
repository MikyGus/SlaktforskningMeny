using Slaktforskning.Models;
using Slaktforskning.Services;
using Slaktforskning.Theme;

namespace Slaktforskning.Forms;

internal sealed class IntegrityForm : Form
{
    private readonly CollectionVerificationService _verification;

    private readonly RadioButton _programFiles = new()
    {
        Text = "Programfiler",
        AutoSize = true
    };

    private readonly RadioButton _backupArchives = new()
    {
        Text = "Säkerhetskopior",
        AutoSize = true
    };

    private readonly RadioButton _entireCollection = new()
    {
        Text = "Hela samlingen",
        AutoSize = true,
        Checked = true
    };

    private readonly Button _startButton =
        CreateButton("Starta kontroll");

    private readonly Button _cancelButton =
        CreateButton("Avbryt");

    private readonly Button _detailsButton =
        CreateButton("Visa detaljer");

    private readonly Button _closeButton =
        CreateButton("Stäng");

    private readonly Label _currentTarget = new()
    {
        Text = "Ingen kontroll pågår.",
        AutoSize = true
    };

    private readonly Label _currentFile = new()
    {
        AutoEllipsis = true,
        Dock = DockStyle.Fill
    };

    private readonly Label _overallLabel = new()
    {
        Text = "Hela kontrollen",
        AutoSize = true
    };

    private readonly Label _fileLabel = new()
    {
        Text = "Aktuell fil",
        AutoSize = true
    };

    private readonly Label _summary = new()
    {
        Text = "Välj vad du vill kontrollera.",
        AutoSize = true
    };

    private readonly ProgressBar _overallProgress = new()
    {
        Dock = DockStyle.Fill,
        Minimum = 0,
        Maximum = 100
    };

    private readonly ProgressBar _fileProgress = new()
    {
        Dock = DockStyle.Fill,
        Minimum = 0,
        Maximum = 100
    };

    private readonly ListView _results = new()
    {
        Dock = DockStyle.Fill,
        View = View.Details,
        FullRowSelect = true,
        MultiSelect = false,
        HideSelection = false,
        GridLines = true
    };

    private readonly System.Windows.Forms.Timer _timer = new()
    {
        Interval = 100
    };

    private readonly Dictionary<string, ListViewItem> _rows =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly Dictionary<string, VerificationTargetResult>
        _completedResults =
            new(StringComparer.OrdinalIgnoreCase);

    private CancellationTokenSource? _cancellation;

    private CollectionVerificationProgress? _latestProgress;

    private readonly System.Collections.Concurrent
        .ConcurrentQueue<VerificationTargetResult>
        _completedQueue = new();

    private bool _running;

    // --------------------------------------------------
    // Constructor
    // --------------------------------------------------

    public IntegrityForm(CollectionService collection)
    {
        _verification =
            new CollectionVerificationService(collection);

        Text = "Kontrollera samlingens filer";

        Size = new Size(920, 820);

        MinimumSize = new Size(720, 680);

        StartPosition = FormStartPosition.CenterParent;

        AutoScaleMode = AutoScaleMode.Dpi;

        ShowInTaskbar = false;

        BackColor = Palette.Cream;

        ForeColor = Palette.Navy;

        Font = new Font("Segoe UI", 11);

        BuildLayout();

        ConnectEvents();

        UpdateControls();

        PrepareRows();
    }

    // --------------------------------------------------
    // Layout
    // --------------------------------------------------

    private void BuildLayout()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 7,
            Padding = new Padding(18)
        };

        layout.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 100));

        layout.RowStyles.Add(
            new RowStyle(SizeType.AutoSize));

        layout.RowStyles.Add(
            new RowStyle(SizeType.AutoSize));

        layout.RowStyles.Add(
            new RowStyle(SizeType.AutoSize));

        layout.RowStyles.Add(
            new RowStyle(SizeType.AutoSize));

        layout.RowStyles.Add(
            new RowStyle(SizeType.Percent, 100));

        layout.RowStyles.Add(
            new RowStyle(SizeType.AutoSize));

        layout.RowStyles.Add(
            new RowStyle(SizeType.AutoSize));

        Controls.Add(layout);

        // Heading and introduction

        var headingPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 1
        };

        headingPanel.Controls.Add(new Label
        {
            Text = "Kontrollera samlingens filer",
            AutoSize = true,
            Font = new Font("Georgia", 21),
            ForeColor = Palette.Navy,
            Margin = new Padding(0, 0, 0, 10)
        });

        headingPanel.Controls.Add(new Label
        {
            Text =
                "Kontrollera att programfiler och " +
                "säkerhetskopior överensstämmer med " +
                "samlingens sparade kontrollsummor.\n" +
                "Inga filer ändras under kontrollen.",
            AutoSize = true,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, 12)
        });

        layout.Controls.Add(headingPanel, 0, 0);

        // Verification options

        var options = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            Margin = new Padding(0, 4, 0, 4)
        };

        options.Controls.Add(_programFiles);
        options.Controls.Add(_backupArchives);
        options.Controls.Add(_entireCollection);

        layout.Controls.Add(options, 0, 1);

        // Start and cancel buttons

        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = false
        };

        actions.Controls.Add(_startButton);
        actions.Controls.Add(_cancelButton);

        layout.Controls.Add(actions, 0, 2);

        // Progress

        var progressPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 1,
            RowCount = 7,
            Padding = new Padding(0, 10, 0, 10)
        };

        progressPanel.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 100));

        progressPanel.RowStyles.Add(
            new RowStyle(SizeType.AutoSize));

        progressPanel.RowStyles.Add(
            new RowStyle(SizeType.AutoSize));

        progressPanel.RowStyles.Add(
            new RowStyle(SizeType.AutoSize));

        progressPanel.RowStyles.Add(
            new RowStyle(SizeType.AutoSize));

        progressPanel.RowStyles.Add(
            new RowStyle(SizeType.Absolute, 25));

        progressPanel.RowStyles.Add(
            new RowStyle(SizeType.AutoSize));

        progressPanel.RowStyles.Add(
            new RowStyle(SizeType.Absolute, 25));

        progressPanel.Controls.Add(new Panel
        {
            BackColor = Palette.Gold,
            Height = 2,
            Dock = DockStyle.Top,
            Margin = new Padding(0, 0, 0, 10)
        }, 0, 0);

        progressPanel.Controls.Add(_currentTarget, 0, 1);

        _currentFile.Height = 25;

        progressPanel.Controls.Add(_currentFile, 0, 2);

        progressPanel.Controls.Add(_overallLabel, 0, 3);

        progressPanel.Controls.Add(_overallProgress, 0, 4);

        progressPanel.Controls.Add(_fileLabel, 0, 5);

        progressPanel.Controls.Add(_fileProgress, 0, 6);

        layout.Controls.Add(progressPanel, 0, 3);

        // Results table

        _results.Columns.Add("Program", 330);
        _results.Columns.Add("Status", 190);
        _results.Columns.Add("Godkända filer", 140);
        _results.Columns.Add("Tid", 85);

        layout.Controls.Add(_results, 0, 4);

        // Summary

        _summary.Margin = new Padding(0, 10, 0, 10);

        layout.Controls.Add(_summary, 0, 5);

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

        _detailsButton.Anchor = AnchorStyles.Left;

        _closeButton.Anchor = AnchorStyles.Right;

        footer.Controls.Add(_detailsButton, 0, 0);
        footer.Controls.Add(_closeButton, 1, 0);

        layout.Controls.Add(footer, 0, 6);

        CancelButton = _closeButton;
    }

    // --------------------------------------------------
    // Event handling
    // --------------------------------------------------

    private void ConnectEvents()
    {
        _startButton.Click += async (_, _) =>
            await StartVerificationAsync();

        _cancelButton.Click += (_, _) =>
            RequestCancellation();

        _closeButton.Click += (_, _) =>
            Close();

        _detailsButton.Click += (_, _) =>
            ShowSelectedDetails();

        _results.DoubleClick += (_, _) =>
            ShowSelectedDetails();

        _results.SelectedIndexChanged += (_, _) =>
            UpdateDetailsButton();

        _programFiles.CheckedChanged += (_, _) =>
            ScopeChanged();

        _backupArchives.CheckedChanged += (_, _) =>
            ScopeChanged();

        _entireCollection.CheckedChanged += (_, _) =>
            ScopeChanged();

        _timer.Tick += (_, _) =>
            ApplyPendingUpdates();

        FormClosing += OnIntegrityFormClosing;
    }

    // --------------------------------------------------
    // Verification scope
    // --------------------------------------------------

    private CollectionVerificationScope SelectedScope =>
        _programFiles.Checked
            ? CollectionVerificationScope.ProgramFiles
            : _backupArchives.Checked
                ? CollectionVerificationScope.BackupArchives
                : CollectionVerificationScope.EntireCollection;

    private void ScopeChanged()
    {
        if (!_running)
        {
            PrepareRows();
        }
    }

    // --------------------------------------------------
    // Prepare result rows
    // --------------------------------------------------

    private void PrepareRows()
    {
        _rows.Clear();

        _completedResults.Clear();

        _results.Items.Clear();

        var targets = _verification.CreateTargets(
            SelectedScope);

        foreach (var target in targets)
        {
            var row = new ListViewItem(target.Name);

            row.SubItems.Add("Ej kontrollerad");
            row.SubItems.Add("–");
            row.SubItems.Add("–");

            _results.Items.Add(row);

            _rows.Add(target.Name, row);
        }

        _overallProgress.Value = 0;

        _fileProgress.Value = 0;

        _overallLabel.Text = "Hela kontrollen";

        _fileLabel.Text = "Aktuell fil";

        _currentTarget.Text = "Ingen kontroll pågår.";

        _currentFile.Text = string.Empty;

        _summary.Text =
            $"{targets.Count} kontrollområden valda.";

        UpdateDetailsButton();
    }

    // --------------------------------------------------
    // Start verification
    // --------------------------------------------------

    private async Task StartVerificationAsync()
    {
        if (_running)
            return;

        PrepareRows();

        _running = true;

        var scope = SelectedScope;

        using var cts = new CancellationTokenSource();

        _cancellation = cts;

        Interlocked.Exchange(
            ref _latestProgress,
            null);

        while (_completedQueue.TryDequeue(out _))
        {
        }

        UpdateControls();

        _summary.Text = "Kontrollen pågår.";

        _currentTarget.Text = "Läser kontrollsummor...";

        _timer.Start();

        var progress =
            new InlineProgress<CollectionVerificationProgress>(
                update =>
                {
                    Interlocked.Exchange(
                        ref _latestProgress,
                        update);
                });

        var completed =
            new InlineProgress<VerificationTargetResult>(
                result =>
                {
                    _completedQueue.Enqueue(result);
                });

        try
        {
            CollectionVerificationResult result =
                await Task.Run(
                    () => _verification.VerifyAsync(
                        scope,
                        progress,
                        completed,
                        cts.Token),
                    cts.Token);

            ApplyPendingUpdates();

            ShowFinalResult(result);
        }
        catch (OperationCanceledException)
            when (cts.IsCancellationRequested)
        {
            ApplyPendingUpdates();

            foreach (var row in _rows.Values)
            {
                if (row.SubItems[1].Text == "Kontrolleras")
                {
                    row.SubItems[1].Text = "Avbruten";
                    row.ForeColor = Color.DimGray;
                }
            }

            _currentTarget.Text = "Kontrollen avbröts.";

            _currentFile.Text = string.Empty;

            _fileProgress.Value = 0;

            _fileLabel.Text = "Aktuell fil";

            _summary.Text =
                $"Kontrollen avbröts. " +
                $"{_completedResults.Count} av " +
                $"{_rows.Count} kontrollområden slutfördes.";
        }
        catch (Exception ex)
        {
            ApplyPendingUpdates();

            LocalState.Log(ex, "Integritetskontroll");

            _currentTarget.Text =
                "Kontrollen kunde inte slutföras.";

            _currentFile.Text = string.Empty;

            _summary.Text = "Ett oväntat fel uppstod.";

            foreach (var row in _rows.Values)
            {
                if (row.SubItems[1].Text == "Kontrolleras")
                {
                    row.SubItems[1].Text = "Kan inte verifieras";
                }
            }

            MessageBox.Show(
                this,
                ex.Message,
                "Kontrollfel",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
        finally
        {
            _timer.Stop();

            _cancellation = null;

            _running = false;

            UpdateControls();
        }
    }

    // --------------------------------------------------
    // Update graphical progress
    // --------------------------------------------------

    private void ApplyPendingUpdates()
    {
        var progress = Interlocked.Exchange(
            ref _latestProgress,
            null);

        if (progress is not null)
        {
            ApplyProgress(progress);
        }

        while (_completedQueue.TryDequeue(
                   out var completed))
        {
            ApplyTargetResult(completed);
        }
    }

    private void ApplyProgress(
        CollectionVerificationProgress progress)
    {
        _currentTarget.Text =
            $"Kontrollerar: {progress.TargetName}";

        if (_rows.TryGetValue(
                progress.TargetName,
                out var row)
            && !_completedResults.ContainsKey(
                progress.TargetName))
        {
            row.SubItems[1].Text = "Kontrolleras";
            row.ForeColor = Palette.Navy;
        }

        SetProgressValue(
            _overallProgress,
            progress.OverallPercentage);

        _overallLabel.Text =
            $"Hela kontrollen – " +
            $"{progress.CompletedFiles} av " +
            $"{progress.TotalFiles} filer " +
            $"({progress.OverallPercentage:F0} %)";

        if (progress.CurrentFile is not null)
        {
            _currentFile.Text =
                $"Aktuell fil: " +
                Path.GetFileName(
                    progress.CurrentFile.FilePath);

            SetProgressValue(
                _fileProgress,
                progress.CurrentFilePercentage);

            _fileLabel.Text =
                $"Aktuell fil " +
                $"({progress.CurrentFilePercentage:F0} %)";
        }
        else
        {
            _currentFile.Text = string.Empty;

            _fileProgress.Value = 0;

            _fileLabel.Text = "Aktuell fil";
        }
    }

    // --------------------------------------------------
    // Apply completed target
    // --------------------------------------------------

    private void ApplyTargetResult(
        VerificationTargetResult completed)
    {
        _completedResults[completed.Target.Name] =
            completed;

        if (!_rows.TryGetValue(
                completed.Target.Name,
                out var row))
        {
            return;
        }

        var result = completed.Result;

        row.SubItems[1].Text =
            StatusText(result.Status);

        row.SubItems[2].Text =
            result.TotalFiles > 0
                ? $"{result.ValidFiles}/{result.TotalFiles}"
                : "–";

        row.SubItems[3].Text =
            $"{completed.Duration.TotalSeconds:F1} s";

        row.ForeColor = StatusColor(result.Status);

        UpdateDetailsButton();
    }

    // --------------------------------------------------
    // Final result
    // --------------------------------------------------

    private void ShowFinalResult(
        CollectionVerificationResult result)
    {
        foreach (var target in result.Targets)
        {
            ApplyTargetResult(target);
        }

        _currentTarget.Text =
            "Kontrollen är slutförd.";

        _currentFile.Text = string.Empty;

        _overallProgress.Value = 100;

        _overallLabel.Text =
            "Kontrollen slutförd – 100 %";

        _fileProgress.Value = 0;

        _fileLabel.Text = "Aktuell fil";

        int acceptableTargets =
            result.Targets.Count(t => t.IsAcceptable);

        string conclusion;

        if (!result.IsAcceptable)
        {
            conclusion =
                "Kontrollen upptäckte problem. " +
                "Välj ett kontrollområde för att visa detaljer.";
        }
        else if (result.ModifiedConfigurations > 0)
        {
            conclusion =
                "Kontrollen är godkänd med ändrade " +
                "konfigurationsfiler.";
        }
        else
        {
            conclusion =
                "Alla kontrollområden är godkända.";
        }

        _summary.Text =
            $"{conclusion}\n" +
            $"{acceptableTargets} av {result.TotalTargets} " +
            $"kontrollområden godkända. " +
            $"{result.ValidFiles} av {result.TotalFiles} " +
            $"filer oförändrade.\n" +
            $"Ändrade konfigurationer: " +
            $"{result.ModifiedConfigurations}. " +
            $"Underkända eller oläsbara filer: " +
            $"{result.FailedFiles}.\n" +
            $"Total tid: {result.Duration.TotalSeconds:F1} sekunder.";
    }

    // --------------------------------------------------
    // Cancellation
    // --------------------------------------------------

    private void RequestCancellation()
    {
        if (!_running || _cancellation is null)
            return;

        _cancelButton.Enabled = false;

        _summary.Text = "Avbryter kontrollen...";

        _cancellation.Cancel();
    }

    // --------------------------------------------------
    // Window closing
    // --------------------------------------------------

    private void OnIntegrityFormClosing(
        object? sender,
        FormClosingEventArgs e)
    {
        if (!_running)
            return;

        e.Cancel = true;

        RequestCancellation();
    }

    // --------------------------------------------------
    // Control states
    // --------------------------------------------------

    private void UpdateControls()
    {
        _programFiles.Enabled = !_running;
        _backupArchives.Enabled = !_running;
        _entireCollection.Enabled = !_running;

        _startButton.Enabled = !_running;

        _cancelButton.Enabled = _running;

        _closeButton.Enabled = !_running;

        UpdateDetailsButton();
    }

    private void UpdateDetailsButton()
    {
        _detailsButton.Enabled =
            !_running &&
            _results.SelectedItems.Count == 1 &&
            _completedResults.ContainsKey(
                _results.SelectedItems[0].Text);
    }

    // --------------------------------------------------
    // Selected target details
    // --------------------------------------------------

    private void ShowSelectedDetails()
    {
        if (_running ||
            _results.SelectedItems.Count != 1)
        {
            return;
        }

        string name =
            _results.SelectedItems[0].Text;

        if (!_completedResults.TryGetValue(
                name,
                out var completed))
        {
            return;
        }

        var result = completed.Result;

        using var dialog = new Form
        {
            Text = $"Kontrollresultat – {name}",
            Size = new Size(780, 560),
            MinimumSize = new Size(550, 350),
            StartPosition = FormStartPosition.CenterParent,
            ShowInTaskbar = false,
            AutoScaleMode = AutoScaleMode.Dpi,
            BackColor = Palette.Cream,
            Font = new Font("Segoe UI", 11)
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(12)
        };

        layout.RowStyles.Add(
            new RowStyle(SizeType.Percent, 100));

        layout.RowStyles.Add(
            new RowStyle(SizeType.AutoSize));

        var details = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Both,
            WordWrap = false,
            Font = new Font("Consolas", 10),
            BackColor = Color.White
        };

        var text = new System.Text.StringBuilder();

        text.AppendLine(name);
        text.AppendLine();

        text.AppendLine(
            $"Status: {StatusText(result.Status)}");

        text.AppendLine(
            $"Kontrollerade filer: {result.TotalFiles}");

        text.AppendLine(
            $"Godkända filer: {result.ValidFiles}");

        text.AppendLine(
            $"Ändrade konfigurationer: " +
            result.ModifiedConfigurations);

        text.AppendLine(
            $"Saknade filer: {result.MissingFiles}");

        text.AppendLine(
            $"Underkända eller oläsbara filer: " +
            result.FailedFiles);

        text.AppendLine(
            $"Tid: {completed.Duration.TotalSeconds:F2} s");

        text.AppendLine();

        text.AppendLine($"Manifest: {result.ManifestPath}");

        if (!string.IsNullOrWhiteSpace(result.ErrorMessage))
        {
            text.AppendLine();

            text.AppendLine(
                $"Fel: {result.ErrorMessage}");
        }

        text.AppendLine();
        text.AppendLine("AVVIKELSER");
        text.AppendLine(new string('-', 60));

        var deviations = result.Files
            .Where(f => f.Status != IntegrityStatus.Valid)
            .ToArray();

        if (deviations.Length == 0)
        {
            text.AppendLine(
                result.IsAcceptable
                    ? "Inga avvikelser."
                    : "Inga filavvikelser kunde fastställas.");
        }

        foreach (var file in deviations)
        {
            string relativePath = Path.GetRelativePath(
                completed.Target.RootDirectory,
                file.FilePath);

            text.AppendLine(relativePath);

            text.AppendLine(
                $"  Status: {FileStatusText(file.Status)}");

            text.AppendLine(
                $"  Förväntad SHA256: " +
                $"{file.ExpectedHash ?? "–"}");

            text.AppendLine(
                $"  Beräknad SHA256:  " +
                $"{file.ActualHash ?? "–"}");

            if (!string.IsNullOrWhiteSpace(
                    file.ErrorMessage))
            {
                text.AppendLine(
                    $"  Fel: {file.ErrorMessage}");
            }

            text.AppendLine();
        }

        details.Text = text.ToString();

        layout.Controls.Add(details, 0, 0);

        var close = CreateButton("Stäng");

        close.Anchor = AnchorStyles.Right;

        close.Click += (_, _) => dialog.Close();

        layout.Controls.Add(close, 0, 1);

        dialog.Controls.Add(layout);

        dialog.CancelButton = close;

        dialog.Shown += (_, _) =>
        {
            details.SelectionStart = 0;
            details.SelectionLength = 0;

            close.Focus();
        };

        dialog.ShowDialog(this);
    }

    // --------------------------------------------------
    // Status presentation
    // --------------------------------------------------

    private static string StatusText(
        ManifestVerificationStatus status)
    {
        return status switch
        {
            ManifestVerificationStatus.Valid =>
                "Godkänd",

            ManifestVerificationStatus.ModifiedConfiguration =>
                "Konfiguration ändrad",

            ManifestVerificationStatus.CannotVerify =>
                "Kan inte verifieras",

            ManifestVerificationStatus.Failed =>
                "Fel upptäckt",

            _ => "Okänd"
        };
    }

    private static string FileStatusText(
        IntegrityStatus status)
    {
        return status switch
        {
            IntegrityStatus.Valid =>
                "Godkänd",

            IntegrityStatus.ModifiedConfiguration =>
                "Konfiguration ändrad",

            IntegrityStatus.HashMismatch =>
                "Kontrollsumman avviker",

            IntegrityStatus.Missing =>
                "Filen saknas",

            IntegrityStatus.ReadError =>
                "Filen kunde inte läsas",

            IntegrityStatus.InvalidExpectedHash =>
                "Ogiltig kontrollsumma i manifestet",

            _ => "Okänd"
        };
    }

    private static Color StatusColor(
        ManifestVerificationStatus status)
    {
        return status switch
        {
            ManifestVerificationStatus.Valid =>
                Color.DarkGreen,

            ManifestVerificationStatus.ModifiedConfiguration =>
                Color.RoyalBlue,

            ManifestVerificationStatus.CannotVerify =>
                Color.DarkGoldenrod,

            ManifestVerificationStatus.Failed =>
                Color.DarkRed,

            _ => Color.DimGray
        };
    }

    // --------------------------------------------------
    // Helpers
    // --------------------------------------------------

    private static int ToProgressValue(
        double percentage)
    {
        return Math.Clamp(
            (int)Math.Round(percentage),
            0,
            100);
    }

    private static void SetProgressValue(
    ProgressBar progressBar,
    double percentage)
    {
        int value = ToProgressValue(percentage);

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