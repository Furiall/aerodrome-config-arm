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
    public partial class ConnectionForm : Form
    {
        public ConnectionForm()
        {
            InitializeComponent();
        }

        private void ConnectionForm_Load(object sender, EventArgs e)
        {
            try
            {
                var db = new DatabaseHelper();
                DataTable dt = db.Query(@"
                    SELECT src.serial_number AS SourceCi, st.type_name AS SourceType,
                           tgt.serial_number AS TargetCi, tt.type_name AS TargetType,
                           cc.connection_type AS ConnectionType
                    FROM ci_connection cc
                    JOIN config_item src ON src.ci_id = cc.source_ci_id
                    JOIN config_item tgt ON tgt.ci_id = cc.target_ci_id
                    JOIN equipment_type st ON st.type_id = src.type_id
                    JOIN equipment_type tt ON tt.type_id = tgt.type_id
                    ORDER BY src.serial_number");
                dgvConnections.DataSource = dt;
                if (dgvConnections.Columns.Count > 0)
                {
                    dgvConnections.Columns["SourceCi"].HeaderText = "Источник";
                    dgvConnections.Columns["SourceType"].HeaderText = "Тип источника";
                    dgvConnections.Columns["TargetCi"].HeaderText = "Цель";
                    dgvConnections.Columns["TargetType"].HeaderText = "Тип цели";
                    dgvConnections.Columns["ConnectionType"].HeaderText = "Тип связи";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
            }
        }
    }
}
