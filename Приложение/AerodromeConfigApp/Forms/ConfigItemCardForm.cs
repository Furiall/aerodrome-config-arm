using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AerodromeConfigApp
{
    public partial class ConfigItemCardForm : Form
    {
        private int _ciId;
        private string _serialNumber;

        public ConfigItemCardForm(int ciId, string serialNumber)
        {
            InitializeComponent();
            _ciId = ciId;
            _serialNumber = serialNumber;
        }

        private void ConfigItemCardForm_Load(object sender, EventArgs e)
        {
            this.Text = $"Карточка: {_serialNumber}";
            lblSerial.Text = $"Серийный номер: {_serialNumber}";
            LoadDetail();
            LoadHistory();
        }
        private void LoadDetail()
        {
            var db = new DatabaseHelper();
            var p = new SqlParameter("@id", _ciId);
            DataTable dt = db.Query(@"
                SELECT serial_number AS Serial, type_name AS TypeName,
                       location_name AS LocationName, model AS Model,
                       commission_date AS CommissionDate, status AS StatusName,
                       responsible_employee AS Responsible
                FROM vw_config_item_full WHERE ci_id = @id", p);

            dgvDetail.DataSource = dt;
            if (dgvDetail.Columns.Count > 0)
            {
                dgvDetail.Columns["Serial"].HeaderText = "Серийный номер";
                dgvDetail.Columns["TypeName"].HeaderText = "Тип";
                dgvDetail.Columns["LocationName"].HeaderText = "Местоположение";
                dgvDetail.Columns["Model"].HeaderText = "Модель";
                dgvDetail.Columns["CommissionDate"].HeaderText = "Дата ввода";
                dgvDetail.Columns["StatusName"].HeaderText = "Статус";
                dgvDetail.Columns["Responsible"].HeaderText = "Ответственный";
            }
        }
        private void LoadHistory()
        {
            var db = new DatabaseHelper();
            var p = new SqlParameter("@id", _ciId);
            DataTable dt = db.Query(@"
                SELECT change_date AS ChangeDate, old_status AS OldStatus, new_status AS NewStatus
                FROM ci_status_history WHERE ci_id = @id ORDER BY change_date DESC", p);

            dgvHistory.DataSource = dt;
            if (dgvHistory.Columns.Count > 0)
            {
                dgvHistory.Columns["ChangeDate"].HeaderText = "Дата изменения";
                dgvHistory.Columns["OldStatus"].HeaderText = "Старый статус";
                dgvHistory.Columns["NewStatus"].HeaderText = "Новый статус";
            }
        }

        private void btnCreateRequest_Click(object sender, EventArgs e)
        {
            var newForm = new NewRequestForm(_ciId);
            if (newForm.ShowDialog() == DialogResult.OK)
                MessageBox.Show("Заявка создана. Отслеживайте её в разделе «Заявки».");
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            var f = new ConfigItemEditForm(_ciId);
            if (f.ShowDialog() == DialogResult.OK)
            {
                LoadDetail();
                var db = new DatabaseHelper();
                var p = new SqlParameter("@id", _ciId);
                DataTable dt = db.Query("SELECT serial_number FROM config_item WHERE ci_id = @id", p);
                if (dt.Rows.Count > 0)
                {
                    _serialNumber = dt.Rows[0]["serial_number"].ToString();
                    this.Text = $"Карточка: {_serialNumber}";
                    lblSerial.Text = $"Серийный номер: {_serialNumber}";
                }
            }
        }
    }
}
