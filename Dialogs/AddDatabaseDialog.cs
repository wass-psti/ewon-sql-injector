namespace EwonSqlInjector.Dialogs;

public sealed class AddDatabaseDialog : Form
{
    private readonly TextBox _databaseName = new()
    {
        Dock = DockStyle.Fill
    };

    public string DatabaseName => _databaseName.Text.Trim();

    public AddDatabaseDialog()
    {
        Text = "Add Database";
        Width = 440;
        Height = 175;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14),
            ColumnCount = 2,
            RowCount = 3
        };

        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var explanation = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(390, 0),
            Text =
                "Add a PostgreSQL database name to this injector's local list. " +
                "This does not create a database on the PostgreSQL server."
        };

        layout.Controls.Add(explanation, 0, 0);
        layout.SetColumnSpan(explanation, 2);

        layout.Controls.Add(
            new Label
            {
                Text = "Database name:",
                AutoSize = true,
                Anchor = AnchorStyles.Left
            },
            0,
            1);

        layout.Controls.Add(_databaseName, 1, 1);

        var buttons = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            Dock = DockStyle.Fill,
            AutoSize = true
        };

        var addButton = new Button
        {
            Text = "Add",
            DialogResult = DialogResult.OK,
            AutoSize = true
        };

        var cancelButton = new Button
        {
            Text = "Cancel",
            DialogResult = DialogResult.Cancel,
            AutoSize = true
        };

        buttons.Controls.Add(addButton);
        buttons.Controls.Add(cancelButton);

        layout.Controls.Add(buttons, 0, 2);
        layout.SetColumnSpan(buttons, 2);

        Controls.Add(layout);

        AcceptButton = addButton;
        CancelButton = cancelButton;

        addButton.Click += (_, e) =>
        {
            if (!string.IsNullOrWhiteSpace(DatabaseName))
                return;

            MessageBox.Show(
                this,
                "Enter a database name.",
                "Database Name Required",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);

            DialogResult = DialogResult.None;
            _databaseName.Focus();
        };

        Shown += (_, _) => _databaseName.Focus();
    }
}
