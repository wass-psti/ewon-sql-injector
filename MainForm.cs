using System.Globalization;
using EwonSqlInjector.Configuration;
using EwonSqlInjector.Database;
using EwonSqlInjector.Dialogs;
using EwonSqlInjector.Models;
using EwonSqlInjector.Parsing;
using EwonSqlInjector.Services;
using Npgsql;

namespace EwonSqlInjector;

public sealed class MainForm : Form
{
    private readonly TextBox _host = new()
    {
        Text = "localhost",
        Width = 135
    };

    private readonly NumericUpDown _port = new()
    {
        Minimum = 1,
        Maximum = 65535,
        Value = 5432,
        Width = 95
    };

    private readonly TextBox _username = new()
    {
        Text = "postgres",
        Width = 135
    };

    private readonly TextBox _password = new()
    {
        UseSystemPasswordChar = true,
        Width = 135
    };

    private readonly Button _detectDatabases = new()
    {
        Text = "Detect / Refresh Databases",
        AutoSize = true
    };

    private readonly Button _addDatabase = new()
    {
        Text = "Add",
        AutoSize = true
    };

    private readonly Button _removeDatabase = new()
    {
        Text = "Remove / Hide",
        AutoSize = true
    };

    private readonly ComboBox _database = new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        Width = 260
    };

    private readonly Button _testConnection = new()
    {
        Text = "Test Selected Database",
        AutoSize = true
    };

    private readonly Button _refreshTables = new()
    {
        Text = "Refresh Tables",
        AutoSize = true
    };

    private readonly ComboBox _targetTable = new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        Width = 300
    };

    private readonly TextBox _filePath = new()
    {
        ReadOnly = true,
        Dock = DockStyle.Fill
    };

    private readonly Button _selectFile = new()
    {
        Text = "Select Exported TXT",
        AutoSize = true
    };

    private readonly Button _parsePreview = new()
    {
        Text = "Parse / Preview",
        AutoSize = true
    };

    private readonly Button _processExport = new()
    {
        Text = "Process Export && Inject",
        AutoSize = true
    };

    private readonly Button _injectParsed = new()
    {
        Text = "Inject Parsed Data",
        AutoSize = true,
        Enabled = false
    };

    private readonly CheckBox _autoInject = new()
    {
        Text = "Automatically inject after successful parse",
        Checked = true,
        AutoSize = true
    };

    private readonly DataGridView _grid = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AutoGenerateColumns = false,
        AutoSizeColumnsMode =
            DataGridViewAutoSizeColumnsMode.DisplayedCells
    };

    private readonly TextBox _log = new()
    {
        Dock = DockStyle.Fill,
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Vertical,
        Font = new Font("Consolas", 9F)
    };

    private readonly ToolStripStatusLabel _status = new()
    {
        Text = "Ready"
    };

    private readonly ToolStripProgressBar _progress = new()
    {
        Style = ProgressBarStyle.Marquee,
        MarqueeAnimationSpeed = 30,
        Visible = false
    };

    private readonly EwonTxtParser _parser = new();
    private readonly PostgresImporter _importer = new();

    private readonly DatabaseSettingsService _settingsService = new();
    private readonly DatabaseSettings _settings;

    private readonly HashSet<string> _detectedDatabases =
        new(StringComparer.OrdinalIgnoreCase);

    private List<EwonRecord> _parsedRecords = [];

    private string? _selectedFile;

    private bool _isBusy;
    private bool _suppressDatabaseSelectionChanged;
    private bool _suppressTableSelectionChanged;

    public MainForm()
    {
        _settings = _settingsService.Load();

        Text = "Ewon SQL Injector - PostgreSQL";
        Width = 1500;
        Height = 880;
        MinimumSize = new Size(1050, 680);
        StartPosition = FormStartPosition.CenterScreen;

        BuildUi();
        BuildPreviewColumns();
        WireEvents();

        PopulateDatabaseDropdown(
            preferredDatabase:
                _settings.LastSelectedDatabase);

        Log("Application started.");
        Log(
            "Database names are no longer hardcoded. " +
            "Use Detect / Refresh Databases or Add.");

        Log(
            $"Local database-list settings: " +
            $"{_settingsService.SettingsFilePath}");
    }

    private void BuildUi()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            Padding = new Padding(10)
        };

        root.RowStyles.Add(
            new RowStyle(SizeType.AutoSize));

        root.RowStyles.Add(
            new RowStyle(SizeType.AutoSize));

        root.RowStyles.Add(
            new RowStyle(SizeType.Percent, 68));

        root.RowStyles.Add(
            new RowStyle(SizeType.Percent, 32));

        root.RowStyles.Add(
            new RowStyle(SizeType.AutoSize));

        Controls.Add(root);

        root.Controls.Add(
            BuildDatabaseGroup(),
            0,
            0);

        root.Controls.Add(
            BuildFileGroup(),
            0,
            1);

        var previewGroup = new GroupBox
        {
            Text = "Parsed Data Preview (first 500 rows)",
            Dock = DockStyle.Fill,
            Padding = new Padding(8)
        };

        previewGroup.Controls.Add(_grid);

        root.Controls.Add(
            previewGroup,
            0,
            2);

        var logGroup = new GroupBox
        {
            Text = "Operation Log",
            Dock = DockStyle.Fill,
            Padding = new Padding(8)
        };

        logGroup.Controls.Add(_log);

        root.Controls.Add(
            logGroup,
            0,
            3);

        var statusStrip = new StatusStrip();

        statusStrip.Items.Add(_status);

        statusStrip.Items.Add(
            new ToolStripStatusLabel
            {
                Spring = true
            });

        statusStrip.Items.Add(_progress);

        root.Controls.Add(
            statusStrip,
            0,
            4);
    }

    private Control BuildDatabaseGroup()
    {
        var group = new GroupBox
        {
            Text = "PostgreSQL Connection and Target",
            Dock = DockStyle.Top,
            AutoSize = true,
            Padding = new Padding(10)
        };

        var outer = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 1,
            RowCount = 3
        };

        var serverRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true
        };

        serverRow.Controls.Add(
            MakeLabel("Host"));

        serverRow.Controls.Add(_host);

        serverRow.Controls.Add(
            MakeLabel("Port"));

        serverRow.Controls.Add(_port);

        serverRow.Controls.Add(
            MakeLabel("Username"));

        serverRow.Controls.Add(_username);

        serverRow.Controls.Add(
            MakeLabel("Password"));

        serverRow.Controls.Add(_password);

        serverRow.Controls.Add(_detectDatabases);

        var databaseRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true
        };

        databaseRow.Controls.Add(
            MakeLabel("Database"));

        databaseRow.Controls.Add(_database);
        databaseRow.Controls.Add(_addDatabase);
        databaseRow.Controls.Add(_removeDatabase);
        databaseRow.Controls.Add(_testConnection);

        var tableRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true
        };

        tableRow.Controls.Add(
            MakeLabel("Target Table"));

        tableRow.Controls.Add(_targetTable);
        tableRow.Controls.Add(_refreshTables);

        outer.Controls.Add(serverRow, 0, 0);
        outer.Controls.Add(databaseRow, 0, 1);
        outer.Controls.Add(tableRow, 0, 2);

        group.Controls.Add(outer);

        return group;
    }

    private Control BuildFileGroup()
    {
        var group = new GroupBox
        {
            Text = "Ewon TXT Export",
            Dock = DockStyle.Top,
            AutoSize = true,
            Padding = new Padding(10)
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 6,
            RowCount = 2
        };

        layout.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 100));

        for (int i = 1; i < 6; i++)
        {
            layout.ColumnStyles.Add(
                new ColumnStyle(SizeType.AutoSize));
        }

        layout.Controls.Add(_filePath, 0, 0);
        layout.Controls.Add(_selectFile, 1, 0);
        layout.Controls.Add(_parsePreview, 2, 0);
        layout.Controls.Add(_injectParsed, 3, 0);
        layout.Controls.Add(_processExport, 4, 0);

        layout.SetColumnSpan(
            _processExport,
            2);

        layout.Controls.Add(_autoInject, 0, 1);

        layout.SetColumnSpan(
            _autoInject,
            6);

        group.Controls.Add(layout);

        return group;
    }

    private static Label MakeLabel(string text) =>
        new()
        {
            Text = text,
            AutoSize = true,
            Margin = new Padding(8, 7, 3, 3)
        };

    private void BuildPreviewColumns()
    {
        _grid.Columns.Clear();

        AddTextColumn(
            "ID",
            nameof(DatabasePreviewRow.ID));

        AddNumericColumn(
            "rec_Turbidity_NTU",
            nameof(DatabasePreviewRow.rec_Turbidity_NTU));

        AddNumericColumn(
            "rec_FreeChlorine_ppm",
            nameof(DatabasePreviewRow.rec_FreeChlorine_ppm));

        AddNumericColumn(
            "rec_AcidBase_pH",
            nameof(DatabasePreviewRow.rec_AcidBase_pH));

        AddNumericColumn(
            "rec_FlwMtr_A_Flowrate_m3p",
            nameof(DatabasePreviewRow.rec_FlwMtr_A_Flowrate_m3p));

        AddNumericColumn(
            "rec_FlwMtr_A_Tot_m3",
            nameof(DatabasePreviewRow.rec_FlwMtr_A_Tot_m3));

        AddNumericColumn(
            "rec_FlwMtr_B_Flowrate_m3p",
            nameof(DatabasePreviewRow.rec_FlwMtr_B_Flowrate_m3p));

        AddNumericColumn(
            "rec_FlwMtr_B_Tot_m3",
            nameof(DatabasePreviewRow.rec_FlwMtr_B_Tot_m3));

        AddNumericColumn(
            "rec_Pressure_A",
            nameof(DatabasePreviewRow.rec_Pressure_A));

        AddNumericColumn(
            "rec_Pressure_B",
            nameof(DatabasePreviewRow.rec_Pressure_B));

        AddTextColumn(
            "rec_DATE",
            nameof(DatabasePreviewRow.rec_DATE));

        var timestampColumn =
            new DataGridViewTextBoxColumn
            {
                HeaderText = "rec_TS",
                DataPropertyName =
                    nameof(DatabasePreviewRow.rec_TS),
                Name = "rec_TS"
            };

        timestampColumn.DefaultCellStyle.Format =
            "yyyy-MM-dd HH:mm:ss";

        _grid.Columns.Add(timestampColumn);
    }

    private void AddNumericColumn(
        string header,
        string dataPropertyName)
    {
        var column =
            new DataGridViewTextBoxColumn
            {
                HeaderText = header,
                DataPropertyName = dataPropertyName,
                Name = header
            };

        column.DefaultCellStyle.Format = "0.00";

        column.DefaultCellStyle.Alignment =
            DataGridViewContentAlignment.MiddleRight;

        _grid.Columns.Add(column);
    }

    private void AddTextColumn(
        string header,
        string dataPropertyName)
    {
        _grid.Columns.Add(
            new DataGridViewTextBoxColumn
            {
                HeaderText = header,
                DataPropertyName = dataPropertyName,
                Name = header
            });
    }

    private void WireEvents()
    {
        _detectDatabases.Click +=
            async (_, _) =>
                await DetectDatabasesAsync();

        _addDatabase.Click +=
            async (_, _) =>
                await AddDatabaseAsync();

        _removeDatabase.Click +=
            (_, _) =>
                RemoveOrHideSelectedDatabase();

        _testConnection.Click +=
            async (_, _) =>
                await TestConnectionAsync();

        _refreshTables.Click +=
            async (_, _) =>
                await LoadTablesAsync(
                    showNoTablesMessage: true);

        _database.SelectedIndexChanged +=
            async (_, _) =>
                await DatabaseSelectionChangedAsync();

        _targetTable.SelectedIndexChanged +=
            (_, _) =>
                TargetTableSelectionChanged();

        _selectFile.Click +=
            (_, _) =>
                SelectFile();

        _parsePreview.Click +=
            async (_, _) =>
                await ParseSelectedFileAsync();

        _injectParsed.Click +=
            async (_, _) =>
                await InjectCurrentRecordsAsync();

        _processExport.Click +=
            async (_, _) =>
                await ProcessExportAndInjectAsync();
    }

    private async Task DetectDatabasesAsync()
    {
        string? preferred =
            GetSelectedDatabaseName()
            ?? _settings.LastSelectedDatabase;

        await RunBusyAsync(
            "Detecting PostgreSQL databases...",
            async () =>
            {
                List<string> detected =
                    await _importer.GetAvailableDatabasesAsync(
                        _host.Text,
                        (int)_port.Value,
                        _username.Text,
                        _password.Text,
                        preferred);

                _detectedDatabases.Clear();

                foreach (string database in detected)
                    _detectedDatabases.Add(database);

                PopulateDatabaseDropdown(
                    preferredDatabase: preferred);

                Log(
                    $"Database discovery completed: " +
                    $"{detected.Count} connectable database(s) detected.");
            });

        if (GetSelectedDatabaseName() is not null)
        {
            await LoadTablesAsync(
                showNoTablesMessage: false);
        }
    }

    private async Task AddDatabaseAsync()
    {
        using var dialog =
            new AddDatabaseDialog();

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        string databaseName =
            dialog.DatabaseName.Trim();

        if (string.IsNullOrWhiteSpace(databaseName))
            return;

        AddCaseInsensitive(
            _settings.SavedDatabases,
            databaseName);

        RemoveCaseInsensitive(
            _settings.HiddenDatabases,
            databaseName);

        _settings.LastSelectedDatabase =
            databaseName;

        SaveSettings();

        PopulateDatabaseDropdown(
            preferredDatabase: databaseName);

        Log(
            $"Saved database name '{databaseName}' locally.");

        // A manually added database may be temporarily offline.
        // Do not remove it just because loading tables fails.
        await LoadTablesAsync(
            showNoTablesMessage: false);
    }

    private void RemoveOrHideSelectedDatabase()
    {
        if (_database.SelectedItem is not DatabaseOption option)
        {
            MessageBox.Show(
                this,
                "Select a database first.",
                "No Database Selected",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);

            return;
        }

        DialogResult result =
            MessageBox.Show(
                this,
                $"Remove '{option.Name}' from this injector's database list?\n\n" +
                "This only changes the dropdown in Ewon SQL Injector. " +
                "It will NOT delete, drop, or modify the actual PostgreSQL database.",
                "Remove / Hide Database",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);

        if (result != DialogResult.Yes)
            return;

        RemoveCaseInsensitive(
            _settings.SavedDatabases,
            option.Name);

        if (option.IsDetected)
        {
            AddCaseInsensitive(
                _settings.HiddenDatabases,
                option.Name);
        }
        else
        {
            RemoveCaseInsensitive(
                _settings.HiddenDatabases,
                option.Name);
        }

        if (string.Equals(
                _settings.LastSelectedDatabase,
                option.Name,
                StringComparison.OrdinalIgnoreCase))
        {
            _settings.LastSelectedDatabase = null;
        }

        _settings.LastSelectedTables.Remove(
            option.Name);

        SaveSettings();

        _targetTable.Items.Clear();
        _grid.DataSource = null;
        _parsedRecords = [];
        _injectParsed.Enabled = false;

        PopulateDatabaseDropdown(
            preferredDatabase: null);

        Log(
            $"Removed/hidden database '{option.Name}' from the injector UI. " +
            "No PostgreSQL database was deleted.");
    }

    private void PopulateDatabaseDropdown(
        string? preferredDatabase)
    {
        _suppressDatabaseSelectionChanged = true;

        try
        {
            string? current =
                preferredDatabase
                ?? GetSelectedDatabaseName();

            HashSet<string> hidden =
                new(
                    _settings.HiddenDatabases,
                    StringComparer.OrdinalIgnoreCase);

            HashSet<string> saved =
                new(
                    _settings.SavedDatabases,
                    StringComparer.OrdinalIgnoreCase);

            var names =
                _detectedDatabases
                    .Concat(saved)
                    .Distinct(
                        StringComparer.OrdinalIgnoreCase)
                    .Where(name =>
                        saved.Contains(name) ||
                        !hidden.Contains(name))
                    .OrderBy(
                        name => name,
                        StringComparer.OrdinalIgnoreCase)
                    .ToList();

            _database.Items.Clear();

            foreach (string name in names)
            {
                _database.Items.Add(
                    new DatabaseOption
                    {
                        Name = name,
                        IsDetected =
                            _detectedDatabases.Contains(name),
                        IsSaved =
                            saved.Contains(name)
                    });
            }

            DatabaseOption? preferred =
                _database.Items
                    .OfType<DatabaseOption>()
                    .FirstOrDefault(x =>
                        !string.IsNullOrWhiteSpace(current) &&
                        x.Name.Equals(
                            current,
                            StringComparison.OrdinalIgnoreCase));

            if (preferred is not null)
            {
                _database.SelectedItem = preferred;
            }
            else if (_database.Items.Count > 0)
            {
                _database.SelectedIndex = 0;
            }
        }
        finally
        {
            _suppressDatabaseSelectionChanged = false;
        }
    }

    private async Task DatabaseSelectionChangedAsync()
    {
        if (_suppressDatabaseSelectionChanged ||
            _isBusy)
        {
            return;
        }

        string? databaseName =
            GetSelectedDatabaseName();

        _targetTable.Items.Clear();

        if (databaseName is null)
        {
            _injectParsed.Enabled = false;
            return;
        }

        _settings.LastSelectedDatabase =
            databaseName;

        SaveSettings();

        Log(
            $"Selected database: {databaseName}");

        await LoadTablesAsync(
            showNoTablesMessage: false);
    }

    private void TargetTableSelectionChanged()
    {
        if (_suppressTableSelectionChanged)
            return;

        string? databaseName =
            GetSelectedDatabaseName();

        if (databaseName is not null &&
            _targetTable.SelectedItem is string tableName)
        {
            _settings.LastSelectedTables[databaseName] =
                tableName;

            SaveSettings();
        }

        _injectParsed.Enabled =
            !_isBusy &&
            _parsedRecords.Count > 0 &&
            _targetTable.SelectedItem is not null;
    }

    private string BuildConnectionString()
    {
        string database =
            GetSelectedDatabaseName()
            ?? throw new InvalidOperationException(
                "Select a PostgreSQL database.");

        if (string.IsNullOrWhiteSpace(_host.Text))
            throw new InvalidOperationException(
                "PostgreSQL host is required.");

        if (string.IsNullOrWhiteSpace(_username.Text))
            throw new InvalidOperationException(
                "Database username is required.");

        var builder =
            new NpgsqlConnectionStringBuilder
            {
                Host = _host.Text.Trim(),
                Port = (int)_port.Value,
                Database = database,
                Username = _username.Text.Trim(),
                Password = _password.Text,
                Timeout = 5,
                CommandTimeout = 30,
                Pooling = true
            };

        return builder.ConnectionString;
    }

    private string? GetSelectedDatabaseName() =>
        (_database.SelectedItem as DatabaseOption)?.Name;

    private async Task TestConnectionAsync()
    {
        if (GetSelectedDatabaseName() is null)
        {
            MessageBox.Show(
                this,
                "Detect or add a database, then select it first.",
                "Database Required",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);

            return;
        }

        await RunBusyAsync(
            "Testing selected PostgreSQL database...",
            async () =>
            {
                await _importer.TestConnectionAsync(
                    BuildConnectionString());

                Log(
                    $"Connection succeeded: " +
                    $"{GetSelectedDatabaseName()}.");

                MessageBox.Show(
                    this,
                    "Connection successful.",
                    "PostgreSQL",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            });
    }

    private async Task LoadTablesAsync(
        bool showNoTablesMessage)
    {
        string? databaseName =
            GetSelectedDatabaseName();

        if (databaseName is null)
        {
            _targetTable.Items.Clear();
            return;
        }

        await RunBusyAsync(
            $"Loading compatible tables from {databaseName}...",
            async () =>
            {
                List<string> tables =
                    await _importer
                        .GetCompatiblePublicTablesAsync(
                            BuildConnectionString());

                string? preferredTable = null;

                if (_settings.LastSelectedTables.TryGetValue(
                        databaseName,
                        out string? savedTable))
                {
                    preferredTable = savedTable;
                }

                _suppressTableSelectionChanged = true;

                try
                {
                    _targetTable.Items.Clear();

                    foreach (string table in tables)
                        _targetTable.Items.Add(table);

                    if (!string.IsNullOrWhiteSpace(preferredTable))
                    {
                        int index =
                            _targetTable.Items.IndexOf(
                                preferredTable);

                        if (index >= 0)
                            _targetTable.SelectedIndex = index;
                    }

                    if (_targetTable.SelectedIndex < 0 &&
                        _targetTable.Items.Count > 0)
                    {
                        _targetTable.SelectedIndex = 0;
                    }
                }
                finally
                {
                    _suppressTableSelectionChanged = false;
                }

                Log(
                    $"Database '{databaseName}': " +
                    $"{tables.Count} compatible public table(s) found.");

                if (_targetTable.SelectedItem is string selectedTable)
                {
                    _settings.LastSelectedTables[databaseName] =
                        selectedTable;

                    SaveSettings();
                }

                if (tables.Count == 0 &&
                    showNoTablesMessage)
                {
                    MessageBox.Show(
                        this,
                        $"No compatible historian tables were found " +
                        $"in database '{databaseName}'.\n\n" +
                        "A compatible public table must contain the " +
                        "expected MCWD rec_* columns and PostgreSQL data types.",
                        "No Compatible Tables",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                }
            });
    }

    private void SelectFile()
    {
        using var dialog =
            new OpenFileDialog
            {
                Title = "Select Ewon TXT Export",
                Filter =
                    "Ewon text export (*.txt)|*.txt|" +
                    "All files (*.*)|*.*",
                CheckFileExists = true,
                Multiselect = false
            };

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        _selectedFile = dialog.FileName;
        _filePath.Text = _selectedFile;

        _parsedRecords = [];
        _grid.DataSource = null;
        _injectParsed.Enabled = false;

        Log(
            $"Selected file: {_selectedFile}");
    }

    private async Task ParseSelectedFileAsync()
    {
        if (!EnsureFileSelected())
            return;

        await RunBusyAsync(
            "Parsing Ewon TXT export...",
            ParseInternalAsync);
    }

    private async Task ProcessExportAndInjectAsync()
    {
        if (_selectedFile is null)
        {
            SelectFile();

            if (_selectedFile is null)
                return;
        }

        if (_autoInject.Checked &&
            _targetTable.SelectedItem is null)
        {
            MessageBox.Show(
                this,
                "Select a PostgreSQL database and target table " +
                "before using automatic injection.",
                "Target Table Required",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);

            return;
        }

        await RunBusyAsync(
            "Processing Ewon export...",
            async () =>
            {
                await ParseInternalAsync();

                if (_autoInject.Checked)
                    await InjectInternalAsync();
            });
    }

    private async Task ParseInternalAsync()
    {
        if (_selectedFile is null)
        {
            throw new InvalidOperationException(
                "No Ewon TXT file is selected.");
        }

        Log("Parsing started.");

        List<EwonRecord> records =
            await _parser.ParseAsync(
                _selectedFile);

        _parsedRecords = records;

        _grid.DataSource =
            records
                .Take(500)
                .Select(x =>
                    new DatabasePreviewRow
                    {
                        ID = null,

                        rec_Turbidity_NTU =
                            x.Turbidity,

                        rec_FreeChlorine_ppm =
                            x.FreeChlorine,

                        rec_AcidBase_pH =
                            x.PH,

                        rec_FlwMtr_A_Flowrate_m3p =
                            x.LeftFlowRate,

                        rec_FlwMtr_A_Tot_m3 =
                            x.LeftTotal,

                        rec_FlwMtr_B_Flowrate_m3p =
                            x.RightFlowRate,

                        rec_FlwMtr_B_Tot_m3 =
                            x.RightTotal,

                        rec_Pressure_A =
                            x.PressureA,

                        rec_Pressure_B =
                            x.PressureB,

                        rec_DATE =
                            x.Timestamp.ToString(
                                "MM/dd/yyyy HH:mm:ss",
                                CultureInfo.InvariantCulture),

                        rec_TS =
                            x.Timestamp
                    })
                .ToList();

        Log(
            $"Parsing successful: " +
            $"{records.Count} record(s).");

        if (records.Count > 500)
            Log("Preview limited to the first 500 rows.");

        _injectParsed.Enabled =
            _targetTable.SelectedItem is not null;
    }

    private async Task InjectCurrentRecordsAsync()
    {
        if (_parsedRecords.Count == 0)
        {
            MessageBox.Show(
                this,
                "Parse an Ewon TXT export before injecting.",
                "No Parsed Data",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);

            return;
        }

        if (_targetTable.SelectedItem is null)
        {
            MessageBox.Show(
                this,
                "Select a compatible PostgreSQL target table.",
                "Target Table Required",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);

            return;
        }

        await RunBusyAsync(
            "Injecting parsed data into PostgreSQL...",
            InjectInternalAsync);
    }

    private async Task InjectInternalAsync()
    {
        if (_targetTable.SelectedItem is not string table)
        {
            throw new InvalidOperationException(
                "No target PostgreSQL table is selected.");
        }

        string database =
            GetSelectedDatabaseName()
            ?? throw new InvalidOperationException(
                "No PostgreSQL database is selected.");

        Log(
            $"Injection started -> " +
            $"{database}.public.{table}");

        ImportResult result =
            await _importer.ImportAsync(
                BuildConnectionString(),
                table,
                _parsedRecords);

        Log(
            $"Injection completed. Inserted: " +
            $"{result.Inserted}; duplicate timestamps skipped: " +
            $"{result.SkippedDuplicates}.");

        MessageBox.Show(
            this,
            $"Import completed successfully.\n\n" +
            $"Database: {database}\n" +
            $"Table: public.{table}\n" +
            $"Records parsed: {_parsedRecords.Count}\n" +
            $"New records inserted: {result.Inserted}\n" +
            $"Duplicate timestamps skipped: {result.SkippedDuplicates}",
            "Ewon SQL Injector",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    private bool EnsureFileSelected()
    {
        if (_selectedFile is not null)
            return true;

        SelectFile();

        return _selectedFile is not null;
    }

    private async Task RunBusyAsync(
        string statusText,
        Func<Task> action)
    {
        if (_isBusy)
            return;

        SetBusy(
            true,
            statusText);

        try
        {
            await action();

            _status.Text = "Ready";
        }
        catch (Exception ex)
        {
            _status.Text = "Error";

            Log(
                $"ERROR: {ex.Message}");

            MessageBox.Show(
                this,
                ex.Message,
                "Operation Failed",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        finally
        {
            SetBusy(
                false,
                _status.Text);
        }
    }

    private void SetBusy(
        bool busy,
        string statusText)
    {
        _isBusy = busy;

        _status.Text = statusText;
        _progress.Visible = busy;

        _detectDatabases.Enabled = !busy;
        _addDatabase.Enabled = !busy;
        _removeDatabase.Enabled = !busy;
        _database.Enabled = !busy;

        _testConnection.Enabled = !busy;
        _refreshTables.Enabled = !busy;
        _targetTable.Enabled = !busy;

        _processExport.Enabled = !busy;
        _selectFile.Enabled = !busy;
        _parsePreview.Enabled = !busy;

        _host.Enabled = !busy;
        _port.Enabled = !busy;
        _username.Enabled = !busy;
        _password.Enabled = !busy;

        _injectParsed.Enabled =
            !busy &&
            _parsedRecords.Count > 0 &&
            _targetTable.SelectedItem is not null;
    }

    private void SaveSettings()
    {
        try
        {
            _settingsService.Save(_settings);
        }
        catch (Exception ex)
        {
            Log(
                $"WARNING: Unable to save local database-list settings. " +
                $"{ex.Message}");
        }
    }

    private static void AddCaseInsensitive(
        List<string> values,
        string value)
    {
        if (values.Any(x =>
                x.Equals(
                    value,
                    StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        values.Add(value);
    }

    private static void RemoveCaseInsensitive(
        List<string> values,
        string value)
    {
        values.RemoveAll(x =>
            x.Equals(
                value,
                StringComparison.OrdinalIgnoreCase));
    }

    private void Log(string message)
    {
        _log.AppendText(
            $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] " +
            $"{message}{Environment.NewLine}");
    }
}
