using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace ComPaymentsApp
{
    using System;
    using System.Data;
    using System.Data.SQLite;
    using System.Windows.Forms;

    public partial class ReportForm : Form
    {
        private DateTimePicker dpFrom, dpTo;
        private DataGridView grid;
        private Label lblTotal;

        private ComboBox cbApartment;
        private RadioButton rbByService, rbByApartment;

        public ReportForm()
        {
            Text = "Отчёт: расходы по услугам за период";
            Size = new System.Drawing.Size(500, 450);
            StartPosition = FormStartPosition.CenterParent;

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40, Padding = new Padding(5) };
            top.Controls.Add(new Label { Text = "С:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            dpFrom = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 110 };
            top.Controls.Add(dpFrom);
            top.Controls.Add(new Label { Text = "По:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            dpTo = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 110 };
            top.Controls.Add(dpTo);
            var btnBuild = new Button { Text = "Сформировать", Width = 120 };
            btnBuild.Click += (s, e) => Build();
            top.Controls.Add(btnBuild);

            grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
            lblTotal = new Label { Dock = DockStyle.Bottom, Height = 30, Font = new System.Drawing.Font(Font, System.Drawing.FontStyle.Bold) };

            Controls.Add(grid);
            Controls.Add(lblTotal);
            Controls.Add(top);

            dpFrom.Value = new DateTime(DateTime.Today.Year, 1, 1);
            dpTo.Value = DateTime.Today;
            Load += (s, e) => Build();


            rbByService = new RadioButton { Text = "По услугам", AutoSize = true, Checked = true };
            rbByApartment = new RadioButton { Text = "По квартирам", AutoSize = true };
            cbApartment = new ComboBox { Width = 180, DropDownStyle = ComboBoxStyle.DropDownList };
        }

        private void Build()
        {
            //var dt = Db.Query(@"
            //    SELECT s.Name AS Услуга,
            //           SUM(p.Sum) AS [Расход, руб],
            //           COUNT(*) AS [Платежей]
            //    FROM Payments p
            //    JOIN Services s ON s.Id = p.ServiceId
            //    WHERE p.PayDate BETWEEN @from AND @to
            //    GROUP BY s.Name
            //    ORDER BY [Расход, руб] DESC",
            //    new SQLiteParameter("@from", dpFrom.Value.ToString("yyyy-MM-dd")),
            //    new SQLiteParameter("@to", dpTo.Value.ToString("yyyy-MM-dd")));

            //grid.DataSource = dt;
            //decimal total = 0;
            //foreach (DataRow r in dt.Rows)
            //    if (r["Расход, руб"] != DBNull.Value) total += Convert.ToDecimal(r["Расход, руб"]);
            //lblTotal.Text = "Итого за период: " + total.ToString("N2") + " руб.";


            string where = "WHERE p.PayDate BETWEEN @from AND @to";
            bool filterApartment = cbApartment.SelectedValue is int aId && aId > 0;
            if (filterApartment) where += " AND p.ApartmentId = @ap";

            string sql;
            if (rbByService.Checked)
                sql = $@"
                        SELECT ap.Address AS Квартира, s.Name AS Услуга,
                               SUM(p.Sum) AS [Расход, руб], COUNT(*) AS [Платежей]
                        FROM Payments p
                        JOIN Apartments ap ON ap.Id = p.ApartmentId
                        JOIN Services s ON s.Id = p.ServiceId
                        {where}
                        GROUP BY ap.Address, s.Name
                        ORDER BY ap.Address, [Расход, руб] DESC";
                                    else
                                        sql = $@"
                        SELECT ap.Address AS Квартира, SUM(p.Sum) AS [Расход, руб], COUNT(*) AS [Платежей]
                        FROM Payments p
                        JOIN Apartments ap ON ap.Id = p.ApartmentId
                        {where}
                        GROUP BY ap.Address
                        ORDER BY [Расход, руб] DESC";

            var dt = Db.Query(sql,
                new SQLiteParameter("@from", dpFrom.Value.ToString("yyyy-MM-dd")),
                new SQLiteParameter("@to", dpTo.Value.ToString("yyyy-MM-dd")),
                new SQLiteParameter("@ap", cbApartment.SelectedValue ?? 0));

            grid.DataSource = dt;
            decimal total = 0;
            foreach (DataRow r in dt.Rows)
                if (r["Расход, руб"] != DBNull.Value) total += Convert.ToDecimal(r["Расход, руб"]);
            lblTotal.Text = "Итого за период: " + total.ToString("N2") + " руб.";

        }
    }

}
