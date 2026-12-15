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
    public partial class ReportForm : Form
    {
        public ReportForm()
        {
            InitializeComponent();
        }

        private void ReportForm_Load(object sender, EventArgs e)
        {
            try
            {
                if (cmbReportType.Items.Count == 0)
                {
                    cmbReportType.Items.AddRange(new string[] {"Оперативный", "Сводный", "Проблемный"});
                }
                cmbReportType.SelectedIndex = 0;
                dtpParam.Value = DateTime.Today;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка подключения", MessageBoxButtons.OK, MessageBoxIcon.Error);
                this.Close();
            }
        }

        private void btnGenerate_Click(object sender, EventArgs e)
        {
            var db = new DatabaseHelper();
            DataTable dt = null;

            if (cmbReportType.Text == "Оперативный")
            {
                //Отчёт 1: Незавершённые заявки
                dt = db.Query(@"
                    SELECT ci.serial_number AS [Оборудование], 
                           cr.request_date AS [Дата создания], 
                           cr.reason AS [Причина], 
                           cr.status AS [Статус],
                           e.full_name AS [Инициатор],
                           DATEDIFF(DAY, cr.request_date, GETDATE()) AS [Дней в работе]
                    FROM change_request cr
                    JOIN config_item ci ON ci.ci_id = cr.ci_id
                    JOIN employee e ON e.employee_id = cr.initiated_by_employee_id
                    WHERE cr.status IN ('одобрено', 'на согласовании')
                    ORDER BY cr.request_date");
            }
            else if (cmbReportType.Text == "Сводный")
            {
                //Отчёт 2: Итоги по типам оборудования за период
                var pDate = new SqlParameter("@date", dtpParam.Value);
                dt = db.Query(@"
                    SELECT et.type_name AS [Тип оборудования], 
                           COUNT(DISTINCT ci.ci_id) AS [Кол-во CI],
                           COUNT(DISTINCT cr.change_id) AS [Кол-во заявок],
                           SUM(CASE WHEN cr.status = 'выполнено' THEN 1 ELSE 0 END) AS [Завершено]
                    FROM equipment_type et
                    LEFT JOIN config_item ci ON ci.type_id = et.type_id
                    LEFT JOIN change_request cr ON cr.ci_id = ci.ci_id AND cr.request_date >= @date
                    GROUP BY et.type_name
                    ORDER BY et.type_name", pDate);
            }
            else if (cmbReportType.Text == "Проблемный")
            {
                //Отчёт 3: Проблемное оборудование
                var pDate = new SqlParameter("@date", dtpParam.Value);
                dt = db.Query(@"
                    SELECT ci.serial_number AS [Оборудование], 
                           et.type_name AS [Тип],
                           l.location_name AS [Местоположение],
                           ci.status AS [Статус],
                           'открытый отказ' AS [Проблема],
                           mr.event_date AS [Дата события],
                           DATEDIFF(DAY, mr.event_date, @date) AS [Дней с события]
                    FROM config_item ci
                    JOIN equipment_type et ON et.type_id = ci.type_id
                    JOIN location l ON l.location_id = ci.location_id
                    JOIN maintenance_record mr ON mr.ci_id = ci.ci_id
                    WHERE mr.event_type = 'отказ' 
                      AND mr.resolved_date IS NULL 
                      AND mr.event_date < DATEADD(DAY, -30, @date)
                
                    UNION ALL

                    SELECT ci.serial_number AS [Оборудование],
                           et.type_name AS [Тип],
                           l.location_name AS [Местоположение],
                           ci.status AS [Статус],
                           'нет baseline' AS [Проблема],
                           NULL AS [Дата события],
                           NULL AS [Дней с события]
                   FROM config_item ci
                   JOIN equipment_type et ON et.type_id = ci.type_id
                   JOIN location l ON l.location_id = ci.location_id
                   WHERE NOT EXISTS (
                   SELECT 1 FROM config_baseline b
                   WHERE b.ci_id = ci.ci_id
                   AND b.baseline_date >= DATEADD(DAY, -365, @date)
                   )
                   ORDER BY [Дней с события] DESC", pDate);
            }

            if (dt == null || dt.Rows.Count == 0)
            {
                MessageBox.Show("Данных по выбранным параметрам нет.");
                dgvReport.DataSource = null;
            }
            else
            {
                dgvReport.DataSource = dt;
            }
        }

        private void btnExport_Click(object sender, EventArgs e)
        {
            if (dgvReport.DataSource == null || dgvReport.Rows.Count == 0)
            {
                MessageBox.Show("Нет данных для выгрузки. Сначала сформируйте отчёт.");
                return;
            }

            SaveFileDialog sfd = new SaveFileDialog();
            sfd.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            sfd.Filter = "CSV файл (*.csv)|*.csv";
            sfd.FileName = "Отчет_" + cmbReportType.Text + "_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".csv";

            if (sfd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    using (StreamWriter sw = new StreamWriter(sfd.FileName, false, new UTF8Encoding(true)))
                    {
                        //заголовки
                        for (int i = 0; i < dgvReport.Columns.Count; i++)
                        {
                            sw.Write(dgvReport.Columns[i].HeaderText);
                            if (i < dgvReport.Columns.Count - 1) sw.Write(";");
                        }
                        sw.WriteLine();

                        //данные
                        foreach (DataGridViewRow row in dgvReport.Rows)
                        {
                            for (int i = 0; i < dgvReport.Columns.Count; i++)
                            {
                                sw.Write(row.Cells[i].Value?.ToString());
                                if (i < dgvReport.Columns.Count - 1) sw.Write(";");
                            }
                            sw.WriteLine();
                        }
                    }
                    MessageBox.Show("Отчёт успешно выгружен в файл:\n" + sfd.FileName);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка при выгрузке: " + ex.Message);
                }
            }
        }
    }
}
