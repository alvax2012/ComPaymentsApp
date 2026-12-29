using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using System.Xml.Linq;
using static System.ComponentModel.Design.ObjectSelectorEditor;

namespace ComPaymentsApp
{
    public partial class DebtsForm : Form
    {
        private ComboBox cbApartment;
        private DataGridView gridDebts, gridBalances;
        private Label lblStatus;

        public DebtsForm()
        {
            Text = "Задолженность и остатки по счетам";
            Size = new Size(860, 560);
            StartPosition = FormStartPosition.CenterParent;

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 36, Padding = new Padding(5) };
            top.Controls.Add(new Label { Text = "Квартира:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            cbApartment = new ComboBox { Width = 320, DropDownStyle = ComboBoxStyle.DropDownList };
            top.Controls.Add(cbApartment);

            lblStatus = new Label { Dock = DockStyle.Top, Height = 28, Font = new Font(Font, FontStyle.Bold), Padding = new Padding(5, 5, 0, 0) };

            var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal };
            gridDebts = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
            gridBalances = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
            split.Panel1.Controls.Add(gridDebts);
            split.Panel2.Controls.Add(gridBalances);

            Controls.Add(split);
            Controls.Add(lblStatus);
            Controls.Add(top);

            Load += (s, e) => { LoadApartments(); LoadDebts(); };
            cbApartment.SelectedIndexChanged += (s, e) => LoadDebts();
        }

        private void LoadApartments()
        {
            cbApartment.DataSource = Db.Query("SELECT Id, Address FROM Apartments ORDER BY Address");
            cbApartment.DisplayMember = "Address"; cbApartment.ValueMember = "Id";
        }

        private void LoadDebts()
        {
            if (cbApartment.SelectedValue == null) return;
            string period = DateTime.Today.ToString("yyyy-MM");

            // === Верхняя таблица: начисления текущего месяца и что по ним оплачено (FIFO) ===
            var dt = Db.Query(@"
                WITH C AS (
                    SELECT p.Id, p.Period, p.Sum,
                           SUM(p.Sum) OVER (PARTITION BY p.ApartmentId, p.ProviderId, p.ServiceId
                                            ORDER BY p.Period, p.Id) AS CumCharge
                    FROM Payments AS p
                    WHERE p.ApartmentId = @ap
                ),
                P AS (
                    SELECT ApartmentId, ProviderId, ServiceId, COALESCE(SUM(Sum),0) AS TotalPaid
                    FROM PaymentsMade WHERE ApartmentId = @ap
                    GROUP BY ApartmentId, ProviderId, ServiceId
                )
                SELECT c.Period AS Период, s.Name AS Услуга, pr.Name AS Поставщик,
                       c.Sum AS [Начислено],
                       c.Sum - (MAX(c.CumCharge - p.TotalPaid, 0) - MAX(c.CumCharge - c.Sum - p.TotalPaid, 0)) AS [Оплачено],
                       MAX(c.CumCharge - p.TotalPaid, 0) - MAX(c.CumCharge - c.Sum - p.TotalPaid, 0) AS [Долг]
                FROM C c
                JOIN P p ON p.ApartmentId = (SELECT ApartmentId FROM Payments WHERE Id = c.Id)
                        AND p.ProviderId  = (SELECT ProviderId  FROM Payments WHERE Id = c.Id)
                        AND p.ServiceId   = (SELECT ServiceId   FROM Payments WHERE Id = c.Id)
                JOIN Services s ON s.Id = (SELECT ServiceId FROM Payments WHERE Id = c.Id)
                JOIN Providers pr ON pr.Id = (SELECT ProviderId FROM Payments WHERE Id = c.Id)
                WHERE c.Id IN (SELECT Id FROM Payments WHERE ApartmentId = @ap AND Period = @per)
                ORDER BY c.Period, s.Name",
                new SQLiteParameter("@ap", cbApartment.SelectedValue),
                new SQLiteParameter("@per", period));
            gridDebts.DataSource = dt;
            //if (gridDebts.Columns.Count > 0) ; 
            //gridDebts.Columns["Id"].Visible = false;

            // === Нижняя таблица: остатки по всем лицевым счетам квартиры ===
            //gridBalances.DataSource = Db.Query(@"
            //    SELECT s.Name AS Услуга, pr.Name AS Поставщик,
            //           COALESCE(ch.Charged, 0) AS [Всего начислено],
            //           COALESCE(pm.Paid, 0)    AS [Всего оплачено],
            //           COALESCE(ch.Charged, 0) - COALESCE(pm.Paid, 0) AS [Остаток]
            //    FROM (SELECT DISTINCT ApartmentId, ProviderId, ServiceId
            //          FROM Payments WHERE ApartmentId = @ap) x
            //    JOIN Services  s  ON s.Id  = x.ServiceId
            //    JOIN Providers pr ON pr.Id = x.ProviderId
            //    LEFT JOIN (SELECT ApartmentId, ProviderId, ServiceId, SUM(Sum) AS Charged
            //               FROM Payments GROUP BY ApartmentId, ProviderId, ServiceId) ch
            //           ON ch.ApartmentId = x.ApartmentId AND ch.ProviderId = x.ProviderId AND ch.ServiceId = x.ServiceId
            //    LEFT JOIN (SELECT ApartmentId, ProviderId, ServiceId, SUM(Sum) AS Paid
            //               FROM PaymentsMade GROUP BY ApartmentId, ProviderId, ServiceId) pm
            //           ON pm.ApartmentId = x.ApartmentId AND pm.ProviderId = x.ProviderId AND pm.ServiceId = x.ServiceId
            //    ORDER BY Услуга",
            //    new SQLiteParameter("@ap", cbApartment.SelectedValue));

            gridBalances.DataSource = Db.Query(@"
            SELECT s.Name AS Услуга, pr.Name AS Поставщик,
                   COALESCE(ob.Balance, 0)          AS[Входящий остаток],
                   COALESCE(ch.Charged, 0)          AS[Всего начислено],
                   COALESCE(pm.Paid, 0)             AS[Всего оплачено],
                   COALESCE(ob.Balance, 0) + COALESCE(ch.Charged, 0) - COALESCE(pm.Paid, 0) AS[Остаток]
            FROM (SELECT ApartmentId, ProviderId, ServiceId FROM Payments WHERE ApartmentId = @ap
            UNION
            SELECT ApartmentId, ProviderId, ServiceId FROM OpeningBalances WHERE ApartmentId = @ap) x
            JOIN Services s  ON s.Id = x.ServiceId
            JOIN Providers pr ON pr.Id = x.ProviderId
            LEFT JOIN OpeningBalances ob
                   ON ob.ApartmentId = x.ApartmentId AND ob.ProviderId = x.ProviderId AND ob.ServiceId = x.ServiceId
            LEFT JOIN(SELECT ApartmentId, ProviderId, ServiceId, SUM(Sum) AS Charged
                       FROM Payments GROUP BY ApartmentId, ProviderId, ServiceId) ch
                   ON ch.ApartmentId = x.ApartmentId AND ch.ProviderId = x.ProviderId AND ch.ServiceId = x.ServiceId
            LEFT JOIN(SELECT ApartmentId, ProviderId, SUM(Sum) AS Paid
                       FROM PaymentsMade GROUP BY ApartmentId, ProviderId) pm
                   ON pm.ApartmentId = x.ApartmentId AND pm.ServiceId = x.ServiceId
            ORDER BY Услуга",
            new SQLiteParameter("@ap", cbApartment.SelectedValue));

            // Итоговая строка: всё ли оплачено
            decimal totalDebtThisMonth = 0;
            foreach (DataRow r in dt.Rows)
                totalDebtThisMonth += Convert.ToDecimal(r["Долг"]);
            lblStatus.Text = totalDebtThisMonth <= 0
                ? "✔ Все начисления за " + period + " оплачены"
                : "✘ Не оплачено за " + period + ": " + totalDebtThisMonth.ToString("N2") + " руб.";
        }
    }
}
