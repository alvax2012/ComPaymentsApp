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
    public partial class ReadingEditForm : Form
    {
        private int meterId;
        private string meterInfo;
        private DateTimePicker dpDate;
        private TextBox tbCurrent;
        private Label lblPrevious, lblVolume, lblSum;

        public ReadingEditForm(int meterId)
        {
            this.meterId = meterId;
            Text = "Новое показание";
            Size = new Size(400, 280);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;

            // Сведения о счётчике и предыдущее показание
            var meter = Db.Query(@"
            SELECT m.MeterNumber, s.Name AS Service,
                   COALESCE((SELECT r.Value FROM MeterReadings r WHERE r.MeterId = m.Id
                             ORDER BY r.ReadingDate DESC, r.Id DESC LIMIT 1), m.InitialValue) AS PrevValue,
                   (SELECT r.ReadingDate FROM MeterReadings r WHERE r.MeterId = m.Id
                    ORDER BY r.ReadingDate DESC, r.Id DESC LIMIT 1) AS PrevDate,
                   ap.Address
            FROM Meters m
            JOIN Services s ON s.Id = m.ServiceId
            JOIN Apartments ap ON ap.Id = m.ApartmentId
            WHERE m.Id = @id", new SQLiteParameter("@id", meterId)).Rows[0];

            string number = string.IsNullOrEmpty(meter["MeterNumber"].ToString())
                ? "" : " №" + meter["MeterNumber"];
            meterInfo = $"{meter["Address"]} — {meter["Service"]}{number}";

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(10), ColumnCount = 2 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            void Row(string label, Control c)
            {
                layout.Controls.Add(new Label { Text = label, TextAlign = ContentAlignment.MiddleRight, Dock = DockStyle.Fill }, 0, layout.RowCount);
                layout.Controls.Add(c, 1, layout.RowCount);
                layout.RowCount++;
            }

            lblPrevious = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
            dpDate = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 150 };
            tbCurrent = new TextBox { Width = 150 };
            lblVolume = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
            lblSum = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = new Font(Font, FontStyle.Bold) };

            Row("Счётчик:", new Label { Text = meterInfo, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft });
            Row("Предыдущее:", lblPrevious);
            Row("Дата показания:", dpDate);
            Row("Текущее показание:", tbCurrent);
            Row("Расход:", lblVolume);
            Row("К оплате:", lblSum);

            var btnSave = new Button { Text = "Сохранить", DialogResult = DialogResult.OK };
            var btnCancel = new Button { Text = "Отмена", DialogResult = DialogResult.Cancel };
            var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            flow.Controls.Add(btnSave);
            flow.Controls.Add(btnCancel);
            layout.Controls.Add(flow, 1, layout.RowCount);

            Controls.Add(layout);
            AcceptButton = btnSave;
            CancelButton = btnCancel;

            DateTime prevDate = meter["PrevDate"] == DBNull.Value
                ? DateTime.MinValue : DateTime.Parse(meter["PrevDate"].ToString());
            dpDate.Value = prevDate == DateTime.MinValue ? DateTime.Today : DateTime.Today;
            if (dpDate.Value < prevDate) dpDate.Value = prevDate.AddDays(1);

            lblPrevious.Text = Convert.ToDecimal(meter["PrevValue"]).ToString("0.####") + " (последнее показание)";

            tbCurrent.TextChanged += (s, e) => Recalc();
            dpDate.ValueChanged += (s, e) => Recalc();
            btnSave.Click += BtnSave;
            Recalc();
        }

        private void Recalc()
        {
            decimal prev = ParseDecimal(lblPrevious.Text);
            if (decimal.TryParse(tbCurrent.Text, out decimal cur))
            {
                decimal vol = cur - prev;
                lblVolume.Text = vol.ToString("0.####");
                if (vol >= 0)
                {
                    decimal price = GetPrice(dpDate.Value);
                    lblSum.Text = "Сумма: " + Math.Round(vol * price, 2).ToString("N2") + " руб.";
                }
                else lblSum.Text = "Показание меньше предыдущего!";
            }
            else { lblVolume.Text = ""; lblSum.Text = ""; }
        }

        private decimal ParseDecimal(string text) // из подписи «12,345 (последнее показание)»
        {
            int sp = text.IndexOf(' ');
            return decimal.TryParse(sp > 0 ? text.Substring(0, sp) : text, out decimal v) ? v : 0;
        }

        private decimal GetPrice(DateTime date)
        {
            var p = Db.Scalar(@"
            SELECT t.Price FROM Tariffs t
            JOIN Meters m ON m.ServiceId = t.ServiceId
            JOIN Apartments a ON a.Id = m.ApartmentId
            JOIN Accounts acc ON acc.ServiceId = t.ServiceId AND acc.ProviderId = t.ProviderId
                              AND acc.ApartmentId = a.Id
            WHERE m.Id = @id AND t.ValidFrom <= @d
            ORDER BY t.ValidFrom DESC LIMIT 1",
                            new SQLiteParameter("@id", meterId),
                            new SQLiteParameter("@d", date.ToString("yyyy-MM-dd")));
                        return p != null ? Convert.ToDecimal(p) : 0;
        }

        private void BtnSave(object sender, EventArgs e)
        {
            if (!decimal.TryParse(tbCurrent.Text, out decimal cur))
            {
                MessageBox.Show("Введите показание."); DialogResult = DialogResult.None; return;
            }
            decimal prev = ParseDecimal(lblPrevious.Text);
            if (cur < prev)
            {
                MessageBox.Show("Текущее показание меньше предыдущего — проверьте ввод.");
                DialogResult = DialogResult.None; return;
            }
            decimal vol = cur - prev;
            decimal sum = Math.Round(vol * GetPrice(dpDate.Value), 2);
            string comment = "По счётчику " + meterInfo;

            Db.Execute("INSERT INTO MeterReadings (MeterId, ReadingDate, Value) VALUES (@m, @d, @v)",
                new SQLiteParameter("@m", meterId),
                new SQLiteParameter("@d", dpDate.Value.ToString("yyyy-MM-dd")),
                new SQLiteParameter("@v", cur));

            Db.Execute(@"INSERT INTO Payments (PayDate, ApartmentId, ServiceId, Quantity, Sum, Comment, Period)  
                     SELECT @d, m.ApartmentId, m.ServiceId, @q, @s, @c, @per
                     FROM Meters m WHERE m.Id = @m",
                new SQLiteParameter("@d", dpDate.Value.ToString("yyyy-MM-dd")),
                new SQLiteParameter("@m", meterId),
                new SQLiteParameter("@q", vol),
                new SQLiteParameter("@s", sum),
                new SQLiteParameter("@c", comment),
                new SQLiteParameter("@per", dpDate.Value.ToString("yyyy-MM"))); //редактировал
        }
    }
}
