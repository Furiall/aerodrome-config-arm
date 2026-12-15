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
    public partial class ChangeRequestForm : Form
    {
        public ChangeRequestForm()
        {
            InitializeComponent();
        }

        private void ChangeRequestForm_Load(object sender, EventArgs e)
        {
            cmbStatusFilter.Items.AddRange(new string[] {
                "Все", "черновик", "на согласовании", "одобрено", "выполнено", "отклонено"
            });
            cmbStatusFilter.SelectedIndex = 0;
            LoadData();
        }
        private void LoadData()
        {
            try
            {
                var db = new DatabaseHelper();
                string sql = @"
                    SELECT cr.change_id AS ChangeId, ci.serial_number AS Serial,
                           cr.request_date AS RequestDate, cr.reason AS Reason,
                           cr.status AS StatusName, ei.full_name AS Initiator,
                           ea.full_name AS Approver, cr.completion_date AS CompletionDate
                    FROM change_request cr
                    JOIN config_item ci ON ci.ci_id = cr.ci_id
                    JOIN employee ei ON ei.employee_id = cr.initiated_by_employee_id
                    LEFT JOIN employee ea ON ea.employee_id = cr.approved_by_employee_id";

                var parameters = new List<SqlParameter>();
                if (cmbStatusFilter.SelectedIndex > 0)
                {
                    sql += " WHERE cr.status = @status";
                    parameters.Add(new SqlParameter("@status", cmbStatusFilter.Text));
                }
                sql += " ORDER BY cr.request_date DESC";

                dgvRequests.DataSource = db.Query(sql, parameters.ToArray());
                RenameColumns();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RenameColumns()
        {
            if (dgvRequests.Columns.Count == 0) return;
            dgvRequests.Columns["ChangeId"].HeaderText = "ID";
            dgvRequests.Columns["Serial"].HeaderText = "Оборудование";
            dgvRequests.Columns["RequestDate"].HeaderText = "Дата создания";
            dgvRequests.Columns["Reason"].HeaderText = "Причина";
            dgvRequests.Columns["StatusName"].HeaderText = "Статус";
            dgvRequests.Columns["Initiator"].HeaderText = "Инициатор";
            dgvRequests.Columns["Approver"].HeaderText = "Согласующий";
            dgvRequests.Columns["CompletionDate"].HeaderText = "Дата завершения";
            dgvRequests.Columns["ChangeId"].Visible = false;
        }

        private void btnLoad_Click(object sender, EventArgs e) => LoadData();

        private void btnChangeStatus_Click(object sender, EventArgs e)
        {
            if (dgvRequests.CurrentRow == null) { MessageBox.Show("Выберите заявку."); return; }

            int changeId = Convert.ToInt32(dgvRequests.CurrentRow.Cells["ChangeId"].Value);
            string currentStatus = dgvRequests.CurrentRow.Cells["StatusName"].Value.ToString();
            string newStatus = null;
            object approverId = DBNull.Value;

            if (currentStatus == "черновик")
            {
                newStatus = "на согласовании";
            }
            else if (currentStatus == "на согласовании")
            {
                var db = new DatabaseHelper();
                DataTable emps = db.Query("SELECT employee_id, full_name FROM employee");

                using (Form prompt = new Form())
                {
                    prompt.Width = 320; prompt.Height = 160; prompt.Text = "Выбор согласующего";
                    Label lbl = new Label { Left = 10, Top = 10, Text = "Кто согласовывает?", Width = 250 };
                    ComboBox cmb = new ComboBox { Left = 10, Top = 40, Width = 280, DataSource = emps, DisplayMember = "full_name", ValueMember = "employee_id" };
                    Button ok = new Button { Text = "ОК", Left = 10, Top = 75, Width = 80, DialogResult = DialogResult.OK };
                    Button cancel = new Button { Text = "Отмена", Left = 100, Top = 75, Width = 80, DialogResult = DialogResult.Cancel };
                    prompt.Controls.AddRange(new Control[] { lbl, cmb, ok, cancel });
                    prompt.AcceptButton = ok; prompt.CancelButton = cancel;

                    if (prompt.ShowDialog() == DialogResult.OK)
                    {
                        newStatus = "одобрено";
                        approverId = cmb.SelectedValue;
                    }
                    else
                    {
                        if (MessageBox.Show("Отклонить заявку?", "Отмена", MessageBoxButtons.YesNo) == DialogResult.Yes)
                            newStatus = "отклонено";
                        else return;
                    }
                }
            }
            else
            {
                MessageBox.Show($"Из статуса '{currentStatus}' переход невозможен.");
                return;
            }

            try
            {
                var db = new DatabaseHelper();
                var pId = new SqlParameter("@id", changeId);
                var pStatus = new SqlParameter("@status", newStatus);
                if (newStatus == "одобрено" || newStatus == "отклонено")
                {
                    var pAppr = new SqlParameter("@appr", approverId);
                    db.Execute("UPDATE change_request SET status=@status, approved_by_employee_id=@appr WHERE change_id=@id", pId, pStatus, pAppr);
                }
                else
                {
                    db.Execute("UPDATE change_request SET status=@status WHERE change_id=@id", pId, pStatus);
                }
                MessageBox.Show($"Статус изменён на '{newStatus}'.");
                LoadData();
            }
            catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }

        private void btnComplete_Click(object sender, EventArgs e)
        {
            if (dgvRequests.CurrentRow == null)
            {
                MessageBox.Show("Выберите заявку.");
                return;
            }

            int changeId = Convert.ToInt32(dgvRequests.CurrentRow.Cells["ChangeId"].Value);
            string status = dgvRequests.CurrentRow.Cells["StatusName"].Value.ToString();

            if (status != "одобрено")
            {
                MessageBox.Show("Завершить можно только заявку в статусе 'одобрено'.");
                return;
            }

            var dbCheck = new DatabaseHelper();
            var pChange = new SqlParameter("@id", changeId);
            DataTable dtCi = dbCheck.Query("SELECT ci_id FROM change_request WHERE change_id = @id", pChange);

            if (dtCi.Rows.Count == 0)
            {
                MessageBox.Show("Заявка не найдена.");
                return;
            }

            int ciId = Convert.ToInt32(dtCi.Rows[0]["ci_id"]);

            var pCi = new SqlParameter("@ci", ciId);
            DataTable dtOpen = dbCheck.Query("SELECT COUNT(*) AS cnt FROM maintenance_record WHERE ci_id = @ci AND resolved_date IS NULL", pCi);

            if (Convert.ToInt32(dtOpen.Rows[0]["cnt"]) > 0)
            {
                MessageBox.Show("Нельзя завершить заявку: у оборудования есть открытые отказы. Сначала устраните их.",
                                "Нарушение", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (MessageBox.Show("Завершить заявку? Будет создан baseline.", "Подтверждение",
                MessageBoxButtons.YesNo) != DialogResult.Yes)
                return;

            var db = new DatabaseHelper();
            using var conn = db.GetConnection();
            using var tx = conn.BeginTransaction();

            try
            {
                //Получаем инициатора (ciId уже известен)
                var cmdEmp = new SqlCommand("SELECT initiated_by_employee_id FROM change_request WHERE change_id=@id", conn, tx);
                cmdEmp.Parameters.AddWithValue("@id", changeId);
                int empId = Convert.ToInt32(cmdEmp.ExecuteScalar());

                //Обновляем статус заявки
                var cmdUpd = new SqlCommand("UPDATE change_request SET status='выполнено', completion_date=GETDATE() WHERE change_id=@id", conn, tx);
                cmdUpd.Parameters.AddWithValue("@id", changeId);
                cmdUpd.ExecuteNonQuery();

                //Создаём baseline
                var cmdBase = new SqlCommand(
                    "INSERT INTO config_baseline (ci_id, baseline_date, description, approved_by_employee_id, change_id) " +
                    "VALUES (@ci, GETDATE(), 'Завершение заявки', 2, @chg)", conn, tx);
                cmdBase.Parameters.AddWithValue("@ci", ciId);
                cmdBase.Parameters.AddWithValue("@chg", changeId);
                cmdBase.ExecuteNonQuery();

                //Пишем историю статусов
                var cmdHist = new SqlCommand(
                    "INSERT INTO ci_status_history (ci_id, old_status, new_status, change_id, changed_by_employee_id) " +
                    "VALUES (@ci, 'на ремонте', 'в эксплуатации', @chg, @emp)", conn, tx);
                cmdHist.Parameters.AddWithValue("@ci", ciId);
                cmdHist.Parameters.AddWithValue("@chg", changeId);
                cmdHist.Parameters.AddWithValue("@emp", empId);
                cmdHist.ExecuteNonQuery();

                //Возвращаем статус CI в эксплуатацию
                var cmdCi = new SqlCommand("UPDATE config_item SET status='в эксплуатации' WHERE ci_id=@ci", conn, tx);
                cmdCi.Parameters.AddWithValue("@ci", ciId);
                cmdCi.ExecuteNonQuery();

                tx.Commit();
                MessageBox.Show("Транзакция успешна.");
                LoadData();
            }
            catch (Exception ex)
            {
                tx.Rollback();
                MessageBox.Show("Откат: " + ex.Message);
            }
        }

        private void btnNewRequest_Click(object sender, EventArgs e)
        {
            var f = new NewRequestForm();
            if (f.ShowDialog() == DialogResult.OK) LoadData();
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (dgvRequests.CurrentRow == null) return;
            int changeId = Convert.ToInt32(dgvRequests.CurrentRow.Cells["ChangeId"].Value);
            string status = dgvRequests.CurrentRow.Cells["StatusName"].Value.ToString();
            if (status != "черновик") { MessageBox.Show("Удалять можно только черновики."); return; }

            if (MessageBox.Show("Удалить заявку?", "Подтверждение", MessageBoxButtons.YesNo) != DialogResult.Yes) return;

            try
            {
                var db = new DatabaseHelper();
                db.Execute("DELETE FROM change_request WHERE change_id=@id", new SqlParameter("@id", changeId));
                LoadData();
            }
            catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }
    }
}
