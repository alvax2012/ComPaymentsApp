using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using System.Data.SQLite;

namespace ComPaymentsApp
{
    public partial class PivotReportForm : Form
    {
        private DateTimePicker dpMonth;
        private DataGridView grid;
        private Label lblInfo;

        public PivotReportForm()
        {
            Text = "Сводная таблица оплат";
            Size = new Size(900, 560);
            StartPosition = FormStartPosition.CenterParent;

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40, Padding = new Padding(5) };
            top.Controls.Add(new Label { Text = "Месяц:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            dpMonth = new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "MMMM yyyy \"г.\"",
                ShowUpDown = true,          // без календаря — только месяц и год
                Width = 150
            };
            top.Controls.Add(dpMonth);
            var btnBuild = new Button { Text = "Построить", Width = 110 };
            btnBuild.Click += (s, e) => Build();
            top.Controls.Add(btnBuild);

            var btnCsv = new Button { Text = "Экспорт в CSV", Width = 130 };
            btnCsv.Click += (s, e) => ExportCsv();
            top.Controls.Add(btnCsv);

            lblInfo = new Label { Dock = DockStyle.Top, Height = 26, Padding = new Padding(5, 3, 0, 0) };

            grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };

            Controls.Add(grid);
            Controls.Add(lblInfo);
            Controls.Add(top);

            Load += (s, e) => Build();
        }

        private void Build()
        {
            string period = dpMonth.Value.ToString("yyyy-MM");

            // 1. Какие услуги фигурируют в начислениях за месяц
            var dtServices = Db.Query(@"
                SELECT DISTINCT s.Id, s.Name FROM Services s
                JOIN Payments p ON p.ServiceId = s.Id
                WHERE p.Period = @per ORDER BY s.Name",
                new SQLiteParameter("@per", period));

            if (dtServices.Rows.Count == 0)
            {
                grid.DataSource = null;
                lblInfo.Text = "За " + period + " начислений нет.";
                return;
            }

            // 2. Строим SQL: одна колонка на услугу
            var sb = new StringBuilder(@"
                SELECT ap.Address AS Квартира");
            foreach (DataRow s in dtServices.Rows)
                sb.Append($",\n       COALESCE(SUM(CASE WHEN pm.ServiceId = {Convert.ToInt64(s["Id"])} THEN pm.Sum END), 0) AS [{s["Name"]}]");
            sb.Append(@",
                       ROUND(SUM(pm.Sum), 2) AS [Итого]
                FROM Apartments ap
                LEFT JOIN PaymentsMade pm ON pm.ApartmentId = ap.Id
                WHERE pm.PayDate LIKE @perMask
                GROUP BY ap.Id, ap.Address
                ORDER BY ap.Address");

            var dt = Db.Query(sb.ToString(), new SQLiteParameter("@perMask", period + "%"));
            grid.DataSource = dt;

            // Стиль: итоговые колонки и строки жирным
            if (grid.Columns.Contains("Итого"))
            {
                grid.Columns["Итого"].DefaultCellStyle.Font = new Font(grid.Font, FontStyle.Bold);
                grid.Columns["Итого"].DefaultCellStyle.BackColor = Color.FromArgb(240, 240, 240);
            }
            if (grid.Rows.Count > 0)
            {
                var last = grid.Rows[grid.Rows.Count - 1];
                // строка «Итого» добавляется после привязки — см. ниже
            }
            AddTotalsRow(dt);

            lblInfo.Text = "Оплаты за " + period + ". Столбцы — услуги, строки — квартиры.";
        }

        private void AddTotalsRow(DataTable dt)
        {
            if (dt.Rows.Count == 0) return;

            var row = dt.NewRow();
            row["Квартира"] = "ИТОГО:";
            decimal grandTotal = 0;
            foreach (DataColumn col in dt.Columns)
            {
                if (col.ColumnName == "Квартира") continue;
                decimal colSum = 0;
                foreach (DataRow r in dt.Rows) colSum += Convert.ToDecimal(r[col]);
                row[col] = colSum;
                if (col.ColumnName != "Итого") grandTotal += colSum;
            }
            dt.Rows.Add(row);

            // Подсветим строку итогов
            int idx = grid.Rows.Count - 1;
            grid.Rows[idx].DefaultCellStyle.Font = new Font(grid.Font, FontStyle.Bold);
            grid.Rows[idx].DefaultCellStyle.BackColor = Color.FromArgb(240, 240, 240);
            grid.Rows[idx].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            foreach (DataGridViewRow r in grid.Rows) r.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }

        private void ExportCsv()
        {
            using (var dlg = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = "Оплаты_" + dpMonth.Value.ToString("yyyy-MM") + ".csv" })
            {
                if (dlg.ShowDialog() != DialogResult.OK) return;
                var sb = new StringBuilder();
                // заголовки
                for (int i = 0; i < grid.Columns.Count; i++)
                {
                    if (i > 0) sb.Append(';');
                    sb.Append(grid.Columns[i].HeaderText);
                }
                sb.AppendLine();
                // строки
                foreach (DataGridViewRow row in grid.Rows)
                {
                    for (int i = 0; i < grid.Columns.Count; i++)
                    {
                        if (i > 0) sb.Append(';');
                        sb.Append(row.Cells[i].Value?.ToString() ?? "");
                    }
                    sb.AppendLine();
                }
                System.IO.File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
                MessageBox.Show("Файл сохранён: " + dlg.FileName);
            }
        }

    }

}

