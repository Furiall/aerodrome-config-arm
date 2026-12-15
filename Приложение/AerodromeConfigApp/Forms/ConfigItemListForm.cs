using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AerodromeConfigApp
{
    public partial class ConfigItemListForm : Form
    {
        public ConfigItemListForm()
        {
            InitializeComponent();
        }

        private void ConfigItemListForm_Load(object sender, EventArgs e)
        {
            try
            {
                var db = new DatabaseHelper();
                DataTable types = db.Query("SELECT type_id, type_name FROM equipment_type ORDER BY type_name");
                cmbType.DataSource = types;
                cmbType.DisplayMember = "type_name";
                cmbType.ValueMember = "type_id";
                cmbType.SelectedIndex = -1;

                cmbStatus.Items.Clear();
                cmbStatus.Items.Add("Все");
                cmbStatus.Items.AddRange(new string[] { "в эксплуатации", "на ремонте", "списано" });
                cmbStatus.DropDownStyle = ComboBoxStyle.DropDownList;
                cmbStatus.SelectedIndex = 0;

                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка подключения", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void LoadData()
        {
            var db = new DatabaseHelper();
            dgvCi.DataSource = db.Query("SELECT * FROM vw_config_item_full ORDER BY serial_number");
            RenameColumns();
        }
        private void RenameColumns()
        {
            if (dgvCi.Columns.Count == 0) return;
            dgvCi.Columns["ci_id"].HeaderText = "ID";
            dgvCi.Columns["serial_number"].HeaderText = "Серийный номер";
            dgvCi.Columns["type_name"].HeaderText = "Тип";
            dgvCi.Columns["location_name"].HeaderText = "Местоположение";
            dgvCi.Columns["model"].HeaderText = "Модель";
            dgvCi.Columns["commission_date"].HeaderText = "Дата ввода";
            dgvCi.Columns["status"].HeaderText = "Статус";
            dgvCi.Columns["responsible_employee"].HeaderText = "Ответственный";
            dgvCi.Columns["ci_id"].Visible = false;
        }

        private void btnReset_Click(object sender, EventArgs e)
        {
            txtSearch.Clear();
            cmbType.SelectedIndex = -1;
            cmbStatus.SelectedIndex = -1;
            LoadData();
        }

        private void btnSearch_Click(object sender, EventArgs e)
        {
            var db = new DatabaseHelper();
            if (string.IsNullOrWhiteSpace(txtSearch.Text) && cmbType.SelectedIndex == -1 && cmbStatus.SelectedIndex == -1)
            {
                LoadData();
                return;
            }

            string sql = "SELECT * FROM vw_config_item_full WHERE 1=1";
            var parameters = new List<SqlParameter>();

            if (!string.IsNullOrWhiteSpace(txtSearch.Text))
            {
                sql += " AND (serial_number LIKE @s OR location_name LIKE @s)";
                parameters.Add(new SqlParameter("@s", "%" + txtSearch.Text.Trim() + "%"));
            }
            if (cmbType.SelectedIndex > -1)
            {
                sql += " AND type_name = @typeName";
                parameters.Add(new SqlParameter("@typeName", cmbType.Text));
            }
            if (cmbStatus.SelectedIndex > 0 && cmbStatus.Text != "Все")
            {
                sql += " AND status = @status";
                parameters.Add(new SqlParameter("@status", cmbStatus.Text));
            }
            sql += " ORDER BY serial_number";
            dgvCi.DataSource = db.Query(sql, parameters.ToArray());
            RenameColumns();
        }
        private void dgvCi_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            int ciId = Convert.ToInt32(dgvCi.Rows[e.RowIndex].Cells["ci_id"].Value);
            string serial = dgvCi.Rows[e.RowIndex].Cells["serial_number"].Value.ToString();
            var card = new ConfigItemCardForm(ciId, serial);
            card.ShowDialog();
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            var f = new ConfigItemEditForm();
            if (f.ShowDialog() == DialogResult.OK)
            {
                LoadData();
            }
        }
    }
}
