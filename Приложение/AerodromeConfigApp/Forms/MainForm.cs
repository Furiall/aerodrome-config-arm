namespace AerodromeConfigApp
{
    public partial class MainForm : Form
    {
        public MainForm()
        {
            InitializeComponent();
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
            LoadFormIntoPanel(new ConfigItemListForm());
        }
        private void LoadFormIntoPanel(Form form)
        {
            panelContent.Controls.Clear();
            form.TopLevel = false;
            form.FormBorderStyle = FormBorderStyle.None;
            form.Dock = DockStyle.Fill;
            panelContent.Controls.Add(form);
            form.Show();
        }

        private void btnCi_Click(object sender, EventArgs e)
        {
            LoadFormIntoPanel(new ConfigItemListForm());
        }

        private void btnRequests_Click(object sender, EventArgs e)
        {
            LoadFormIntoPanel(new ChangeRequestForm());
        }

        private void btnConnections_Click(object sender, EventArgs e)
        {
            LoadFormIntoPanel(new ConnectionForm());
        }

        private void btnReports_Click(object sender, EventArgs e)
        {
            LoadFormIntoPanel(new ReportForm());
        }

        private void btnExit_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }
    }
}
