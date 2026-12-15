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
    public partial class ConfigItemEditForm : Form
    {
        private int? _ciId; // null = добавление, значение = редактирование
        //добавление
        public ConfigItemEditForm()
        {
            InitializeComponent();
            _ciId = null;
        }

        // Конструктор для редактирования
        public ConfigItemEditForm(int ciId) : this()
        {
            _ciId = ciId;
        }

        private void ConfigItemEditForm_Load(object sender, EventArgs e)
        {
            var db = new DatabaseHelper();

            //справочники
            DataTable types = db.Query("SELECT type_id, type_name FROM equipment_type ORDER BY type_name");
            cmbType.DataSource = types;
            cmbType.DisplayMember = "type_name";
            cmbType.ValueMember = "type_id";

            DataTable locs = db.Query("SELECT location_id, location_name FROM location ORDER BY location_name");
            cmbLocation.DataSource = locs;
            cmbLocation.DisplayMember = "location_name";
            cmbLocation.ValueMember = "location_id";

            DataTable emps = db.Query("SELECT employee_id, full_name FROM employee ORDER BY full_name");
            cmbEmployee.DataSource = emps;
            cmbEmployee.DisplayMember = "full_name";
            cmbEmployee.ValueMember = "employee_id";

            dtpCommission.Value = DateTime.Today;

            if (_ciId.HasValue)
            {
                //редактирования: загружает текущие данные
                this.Text = "Редактирование оборудования";
                var p = new SqlParameter("@id", _ciId.Value);
                DataTable dt = db.Query("SELECT serial_number, type_id, location_id, model, commission_date, responsible_employee_id FROM config_item WHERE ci_id = @id", p);

                if (dt.Rows.Count > 0)
                {
                    DataRow r = dt.Rows[0];
                    txtSerial.Text = r["serial_number"].ToString();
                    cmbType.SelectedValue = r["type_id"];
                    cmbLocation.SelectedValue = r["location_id"];
                    txtModel.Text = r["model"].ToString();
                    if (r["commission_date"] != DBNull.Value)
                        dtpCommission.Value = Convert.ToDateTime(r["commission_date"]);
                    cmbEmployee.SelectedValue = r["responsible_employee_id"];
                }
            }
            else
            {
                this.Text = "Добавление оборудования";
            }
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            //Проверка обязательных полей
            if (string.IsNullOrWhiteSpace(txtSerial.Text) || cmbType.SelectedIndex == -1 ||
                cmbLocation.SelectedIndex == -1 || string.IsNullOrWhiteSpace(txtModel.Text) ||
                cmbEmployee.SelectedIndex == -1)
            {
                MessageBox.Show("Заполните все обязательные поля.");
                return;
            }

            try
            {
                var db = new DatabaseHelper();

                if (_ciId.HasValue)
                {
                    // UPDATE паспортных данных без статуса
                    var pId = new SqlParameter("@id", _ciId.Value);
                    var pSerial = new SqlParameter("@serial", txtSerial.Text.Trim());
                    var pType = new SqlParameter("@type", cmbType.SelectedValue);
                    var pLoc = new SqlParameter("@loc", cmbLocation.SelectedValue);
                    var pModel = new SqlParameter("@model", txtModel.Text.Trim());
                    var pDate = new SqlParameter("@date", dtpCommission.Value);
                    var pEmp = new SqlParameter("@emp", cmbEmployee.SelectedValue);

                    db.Execute(@"UPDATE config_item
                        SET serial_number = @serial,
                            type_id = @type,
                            location_id = @loc,
                            model = @model,
                            commission_date = @date,
                            responsible_employee_id = @emp
                        WHERE ci_id = @id",
                        pId, pSerial, pType, pLoc, pModel, pDate, pEmp);
                }
                else
                {
                    // INSERT нового CI
                    var pSerial = new SqlParameter("@serial", txtSerial.Text.Trim());
                    var pType = new SqlParameter("@type", cmbType.SelectedValue);
                    var pLoc = new SqlParameter("@loc", cmbLocation.SelectedValue);
                    var pModel = new SqlParameter("@model", txtModel.Text.Trim());
                    var pDate = new SqlParameter("@date", dtpCommission.Value);
                    var pEmp = new SqlParameter("@emp", cmbEmployee.SelectedValue);

                    db.Execute(@"
                        INSERT INTO config_item (serial_number, type_id, location_id, model, commission_date, status, responsible_employee_id)
                        VALUES (@serial, @type, @loc, @model, @date, 'в эксплуатации', @emp)",
                        pSerial, pType, pLoc, pModel, pDate, pEmp);
                }

                MessageBox.Show("Данные сохранены.");
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (SqlException ex)
            {
                // Перехват UNIQUE/CHECK/FK
                if (ex.Message.Contains("uq_ci_serial"))
                    MessageBox.Show("Серийный номер уже существует. Введите другой.");
                else
                    MessageBox.Show("Ошибка БД: " + ex.Message);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
    }
}
