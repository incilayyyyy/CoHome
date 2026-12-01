namespace CoHome.WinUI;

partial class DatabaseCheckForm
{
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    private void InitializeComponent()
    {
        lblTitle = new Label();
        lblHouse = new Label();
        lblResidents = new Label();
        lstResidents = new ListBox();
        lblTables = new Label();
        lstTables = new ListBox();
        btnTestAi = new Button();
        lblAiResult = new Label();
        btnPdfReport = new Button();
        SuspendLayout();
        //
        // lblTitle
        //
        lblTitle.AutoSize = true;
        lblTitle.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
        lblTitle.Location = new Point(20, 15);
        lblTitle.Name = "lblTitle";
        lblTitle.Text = "CoHome - veritabanı hazır";
        //
        // lblHouse
        //
        lblHouse.AutoSize = true;
        lblHouse.Location = new Point(22, 55);
        lblHouse.Name = "lblHouse";
        lblHouse.Text = "-";
        //
        // lblResidents
        //
        lblResidents.AutoSize = true;
        lblResidents.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblResidents.Location = new Point(22, 90);
        lblResidents.Name = "lblResidents";
        lblResidents.Text = "Sakinler";
        //
        // lstResidents
        //
        lstResidents.Location = new Point(22, 112);
        lstResidents.Name = "lstResidents";
        lstResidents.Size = new Size(440, 100);
        lstResidents.TabIndex = 0;
        //
        // lblTables
        //
        lblTables.AutoSize = true;
        lblTables.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblTables.Location = new Point(22, 225);
        lblTables.Name = "lblTables";
        lblTables.Text = "Tablolardaki kayıt sayıları";
        //
        // lstTables
        //
        lstTables.Location = new Point(22, 247);
        lstTables.Name = "lstTables";
        lstTables.Size = new Size(440, 160);
        lstTables.TabIndex = 1;
        //
        // btnTestAi
        //
        btnTestAi.Location = new Point(22, 420);
        btnTestAi.Name = "btnTestAi";
        btnTestAi.Size = new Size(200, 30);
        btnTestAi.TabIndex = 2;
        btnTestAi.Text = "Yapay zeka bağlantısını test et";
        btnTestAi.UseVisualStyleBackColor = true;
        btnTestAi.Click += btnTestAi_Click;
        //
        // lblAiResult
        //
        lblAiResult.Location = new Point(22, 458);
        lblAiResult.Name = "lblAiResult";
        lblAiResult.Size = new Size(440, 50);
        lblAiResult.Text = "";
        //
        // btnPdfReport
        //
        btnPdfReport.Location = new Point(232, 420);
        btnPdfReport.Name = "btnPdfReport";
        btnPdfReport.Size = new Size(230, 30);
        btnPdfReport.TabIndex = 3;
        btnPdfReport.Text = "Kasım raporunu PDF olarak kaydet";
        btnPdfReport.UseVisualStyleBackColor = true;
        btnPdfReport.Click += btnPdfReport_Click;
        //
        // DatabaseCheckForm
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(484, 520);
        Controls.Add(lblTitle);
        Controls.Add(lblHouse);
        Controls.Add(lblResidents);
        Controls.Add(lstResidents);
        Controls.Add(lblTables);
        Controls.Add(lstTables);
        Controls.Add(btnTestAi);
        Controls.Add(lblAiResult);
        Controls.Add(btnPdfReport);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        Name = "DatabaseCheckForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "CoHome";
        Load += DatabaseCheckForm_Load;
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblTitle;
    private Label lblHouse;
    private Label lblResidents;
    private ListBox lstResidents;
    private Label lblTables;
    private ListBox lstTables;
    private Button btnTestAi;
    private Label lblAiResult;
    private Button btnPdfReport;
}
