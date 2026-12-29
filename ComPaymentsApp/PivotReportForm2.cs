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
    public partial class PivotReportForm2 : Form
    {
        private DateTimePicker dpMonth;
        private DataGridView grid;
        private Label lblInfo;

        public PivotReportForm2()
        {
            Text = "Сводная таблица: услуги × квартиры";
            Size = new Size(1000, 560);
            StartPosition = FormStartPosition.CenterParent;

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40, Padding = new Padding(5) };
            top.Controls.Add(new Label { Text = "Месяц:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            dpMonth = new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "MMMM yyyy \"г.\"",
                ShowUpDown = true,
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

            // 1. Какие квартиры имели оплаты за месяц
            var dtApartments = Db.Query(@"
            SELECT DISTINCT ap.Id, ap.Address FROM Apartments ap
            JOIN PaymentsMade pm ON pm.ApartmentId = ap.Id
            WHERE pm.PayDate LIKE @perMask ORDER BY ap.Address",
                new SQLiteParameter("@perMask", period + "%"));

            if (dtApartments.Rows.Count == 0)
            {
                grid.DataSource = null;
                lblInfo.Text = "За " + period + " оплат нет.";
                return;
            }

            // 2. SQL: строка — услуга, столбец — квартира
            var sb = new StringBuilder(@"
            SELECT s.Name AS Услуга");
                        foreach (DataRow ap in dtApartments.Rows)
                            sb.Append($",\n       COALESCE(SUM(CASE WHEN pm.ApartmentId = {Convert.ToInt64(ap["Id"])} THEN pm.Sum END), 0) AS [{ap["Address"]}]");
                        sb.Append(@",
                   ROUND(SUM(pm.Sum), 2) AS [Итого]
            FROM PaymentsMade pm
            JOIN Services s ON s.Id = pm.ServiceId
            WHERE pm.PayDate LIKE @perMask
            GROUP BY s.Id, s.Name
            ORDER BY s.Name");

            var dt = Db.Query(sb.ToString(), new SQLiteParameter("@perMask", period + "%"));
            AddTotalsRow(dt);
            grid.DataSource = dt;

            // Оформление: столбец «Итого» и строка итогов — жирным
            if (grid.Columns.Contains("Итого"))
            {
                grid.Columns["Итого"].DefaultCellStyle.Font = new Font(grid.Font, FontStyle.Bold);
                grid.Columns["Итого"].DefaultCellStyle.BackColor = Color.FromArgb(240, 240, 240);
            }
            if (grid.Rows.Count > 0)
            {
                var last = grid.Rows[grid.Rows.Count - 1];
                last.DefaultCellStyle.Font = new Font(grid.Font, FontStyle.Bold);
                last.DefaultCellStyle.BackColor = Color.FromArgb(240, 240, 240);
            }
            foreach (DataGridViewColumn col in grid.Columns)
                col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            grid.Columns["Услуга"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;

            lblInfo.Text = "Оплаты за " + period + ". Строки — услуги, столбцы — квартиры.";
        }

        private void AddTotalsRow(DataTable dt)
        {
            if (dt.Rows.Count == 0) return;
            var row = dt.NewRow();
            row["Услуга"] = "ИТОГО:";
            foreach (DataColumn col in dt.Columns)
            {
                if (col.ColumnName == "Услуга") continue;
                decimal colSum = 0;
                foreach (DataRow r in dt.Rows) colSum += Convert.ToDecimal(r[col]);
                row[col] = colSum;
            }
            dt.Rows.Add(row);
        }

        private void ExportCsv()
        {
            using (var dlg = new SaveFileDialog
            {
                Filter = "CSV (*.csv)|*.csv",
                FileName = "Оплаты_по_квартирам_" + dpMonth.Value.ToString("yyyy-MM") + ".csv"
            })
            {
                if (dlg.ShowDialog() != DialogResult.OK) return;
                var sb = new StringBuilder();
                for (int i = 0; i < grid.Columns.Count; i++)
                {
                    if (i > 0) sb.Append(';');
                    sb.Append(grid.Columns[i].HeaderText);
                }
                sb.AppendLine();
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
