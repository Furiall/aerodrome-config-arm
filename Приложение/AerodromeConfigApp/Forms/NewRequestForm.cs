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
    public partial class NewRequestForm : Form
    {
        //Поле для хранения предвыбранного ID (если пришли из карточки)
        private int? _preselectedCiId;
        public NewRequestForm()
        {
            InitializeComponent();
        }
        public NewRequestForm(int ciId) : this()
        {
            _preselectedCiId = ciId;
        }

        private void NewRequestForm_Load(object sender, EventArgs e)
        {
            var db = new DatabaseHelper();
            //Заполняем список оборудования
            DataTable ciTable = db.Query("SELECT ci_id, serial_number FROM config_item ORDER BY serial_number");
            cmbCi.DataSource = ciTable;
            cmbCi.DisplayMember = "serial_number";
            cmbCi.ValueMember = "ci_id";

            // Если пришли из карточки - выбираем нужный CI
            if (_preselectedCiId.HasValue)
            {
                cmbCi.SelectedValue = _preselectedCiId.Value;
                cmbCi.Enabled = false;
            }
            else
            {
                cmbCi.SelectedIndex = -1;
            }

            //список причин
            cmbReason.Items.AddRange(new string[] { "замена", "модернизация", "ремонт" });
            cmbReason.SelectedIndex = -1;

            //список сотрудников
            DataTable empTable = db.Query("SELECT employee_id, full_name FROM employee ORDER BY full_name");
            cmbInitiator.DataSource = empTable;
            cmbInitiator.DisplayMember = "full_name";
            cmbInitiator.ValueMember = "employee_id";
            cmbInitiator.SelectedIndex = -1;
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            if (cmbCi.SelectedIndex == -1 || cmbReason.SelectedIndex == -1 || cmbInitiator.SelectedIndex == -1)
            {
                MessageBox.Show("Пожалуйста, заполните все поля.");
                return;
            }

            var db = new DatabaseHelper();
            var pCi = new SqlParameter("@ci", cmbCi.SelectedValue);
            var pReason = new SqlParameter("@reason", cmbReason.Text);
            var pInit = new SqlParameter("@init", cmbInitiator.SelectedValue);

            string sql = @"INSERT INTO change_request (ci_id, request_date, reason, status, initiated_by_employee_id) VALUES (@ci, GETDATE(), @reason, 'черновик', @init)";
            try
            {
                db.Execute(sql, pCi, pReason, pInit);
                MessageBox.Show("Заявка успешно создана в статусе 'черновик'.");
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при создании заявки: " + ex.Message);
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
    }
}
