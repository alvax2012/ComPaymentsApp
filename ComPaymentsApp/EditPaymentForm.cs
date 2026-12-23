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
    using System.Drawing;
    using System.Windows.Forms;

    public partial class EditPaymentForm : Form
    {
        private int? paymentId; // null — новая запись
        private ComboBox cbProvider, cbService, cbApartment;
        private DateTimePicker dpDate;
        private TextBox tbQuantity, tbPrice, tbComment;
        private Label lblSum;


        public EditPaymentForm(int? id, int? presetApartmentId = null)
        {
            paymentId = id;
            Text = id == null ? "Новый платёж" : "Редактирование платежа";
            Size = new Size(400, 400);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(10) };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            cbApartment = new ComboBox { Width = 220, DropDownStyle = ComboBoxStyle.DropDownList };
            



            void AddRow(string label, Control c)
            {
                layout.Controls.Add(new Label { Text = label, TextAlign = ContentAlignment.MiddleRight, Dock = DockStyle.Fill }, 0, layout.RowCount);
                layout.Controls.Add(c, 1, layout.RowCount);
                layout.RowCount++;
            }

            dpDate = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 150 };
            cbProvider = new ComboBox { Width = 220, DropDownStyle = ComboBoxStyle.DropDownList };
            cbService = new ComboBox { Width = 220, DropDownStyle = ComboBoxStyle.DropDownList };
            tbQuantity = new TextBox { Width = 150 };
            tbPrice = new TextBox { Width = 150 };
            tbComment = new TextBox { Dock = DockStyle.Fill };
            lblSum = new Label { Dock = DockStyle.Fill, Font = new Font(Font, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft };

            AddRow("Квартира:", cbApartment);
            AddRow("Дата:", dpDate);
            AddRow("Поставщик:", cbProvider);
            AddRow("Услуга:", cbService);
            AddRow("Объём:", tbQuantity);
            AddRow("Цена:", tbPrice);
            AddRow("Примечание:", tbComment);
            AddRow("Сумма:", lblSum);

            var btnSave = new Button { Text = "Сохранить", DialogResult = DialogResult.OK };
            var btnCancel = new Button { Text = "Отмена", DialogResult = DialogResult.Cancel };
            var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            flow.Controls.Add(btnSave);
            flow.Controls.Add(btnCancel);
            layout.Controls.Add(flow, 1, layout.RowCount);

            Controls.Add(layout);
            AcceptButton = btnSave;
            CancelButton = btnCancel;

            LoadProvidersAndServices();
            tbQuantity.TextChanged += RecalcSum;
            tbPrice.TextChanged += RecalcSum;
            cbProvider.SelectedIndexChanged += (s, e) => UpdatePrice();
            cbService.SelectedIndexChanged += (s, e) => UpdatePrice();
            btnSave.Click += BtnSave;

            
            if (paymentId != null) LoadPayment();

            else if (presetApartmentId != null) cbApartment.SelectedValue = presetApartmentId;


            
        }

        private void LoadProvidersAndServices()
        {
            cbProvider.DataSource = Db.Query("SELECT Id, Name FROM Providers ORDER BY Name");
            cbProvider.DisplayMember = "Name"; cbProvider.ValueMember = "Id";

            cbService.DataSource = Db.Query("SELECT Id, Name FROM Services ORDER BY Name");
            cbService.DisplayMember = "Name"; cbService.ValueMember = "Id";

            cbApartment.DataSource = Db.Query("SELECT Id, Address FROM Apartments ORDER BY Address");
            cbApartment.DisplayMember = "Address"; cbApartment.ValueMember = "Id";
        }

        // Подставить цену последнего действующего тарифа
        private void UpdatePrice()
        {
            if (cbProvider.SelectedValue == null || cbService.SelectedValue == null || dpDate.Value == null) return;
            var price = Db.Scalar(@"
                                    SELECT Price FROM Tariffs
                                    WHERE ProviderId = @p AND ServiceId = @s AND ValidFrom <= @d
                                    ORDER BY ValidFrom DESC LIMIT 1",
                                    new SQLiteParameter("@p", cbProvider.SelectedValue),
                                    new SQLiteParameter("@s", cbService.SelectedValue),
                                    new SQLiteParameter("@d", dpDate.Value.ToString("yyyy-MM-dd")));
            if (price != null) tbPrice.Text = Convert.ToDecimal(price).ToString("0.####");
        }

        private void RecalcSum(object sender, EventArgs e)
        {
            if (decimal.TryParse(tbQuantity.Text, out decimal q) &&
                decimal.TryParse(tbPrice.Text, out decimal price))
                lblSum.Text = "Сумма: " + Math.Round(q * price, 2).ToString("N2");
        }

        private void LoadPayment()
        {
            var row = Db.Query("SELECT * FROM Payments WHERE Id = @id",
                new SQLiteParameter("@id", paymentId)).Rows[0];
            dpDate.Value = DateTime.Parse(row["PayDate"].ToString());
            cbProvider.SelectedValue = row["ProviderId"];
            cbService.SelectedValue = row["ServiceId"];
            tbQuantity.Text = row["Quantity"].ToString();
            tbPrice.Text = row["Sum"].ToString();
            UpdatePrice(); // цена поверх суммы не нужна при редактировании — восстановим сумму
            tbPrice.Text = row["Sum"].ToString();
            tbComment.Text = row["Comment"]?.ToString() ?? "";
            cbApartment.SelectedValue = row["ApartmentId"];
        }

        private void BtnSave(object sender, EventArgs e)
        {
            if (cbProvider.SelectedValue == null || cbService.SelectedValue == null)
            {
                MessageBox.Show("Выберите поставщика и услугу."); DialogResult = DialogResult.None; return;
            }
            if (!decimal.TryParse(tbQuantity.Text, out decimal q) || q <= 0)
            {
                MessageBox.Show("Проверьте объём."); DialogResult = DialogResult.None; return;
            }

            if (cbApartment.SelectedValue == null || (System.Int64)cbApartment.SelectedValue == 0)
            {
                MessageBox.Show("Выберите квартиру.");
                DialogResult = DialogResult.None; return;
            }

            decimal sum = decimal.TryParse(tbPrice.Text, out decimal p) ? Math.Round(q * p, 2) : 0;

            if (paymentId == null)
                Db.Execute(@"INSERT INTO Payments (PayDate, ProviderId, ServiceId, Quantity, Sum, Comment, ApartmentId, Period)
                         VALUES (@d, @pr, @s, @q, @sum, @c, @ap, @per)",
                    new SQLiteParameter("@d", dpDate.Value.ToString("yyyy-MM-dd")),
                    new SQLiteParameter("@pr", cbProvider.SelectedValue),
                    new SQLiteParameter("@s", cbService.SelectedValue),
                    new SQLiteParameter("@q", q),
                    new SQLiteParameter("@sum", sum),
                    new SQLiteParameter("@c", tbComment.Text),
                    new SQLiteParameter("@ap", cbApartment.SelectedValue),
                    new SQLiteParameter("@per", dpDate.Value.ToString("yyyy-MM"))); // редактировал
            else
                Db.Execute(@"UPDATE Payments SET PayDate=@d, ProviderId=@pr, ServiceId=@s,
                         Quantity=@q, Sum=@sum, Comment=@c, ApartmentId=@ap WHERE Id=@id",
                    new SQLiteParameter("@d", dpDate.Value.ToString("yyyy-MM-dd")),
                    new SQLiteParameter("@pr", cbProvider.SelectedValue),
                    new SQLiteParameter("@s", cbService.SelectedValue),
                    new SQLiteParameter("@q", q),
                    new SQLiteParameter("@sum", sum),
                    new SQLiteParameter("@c", tbComment.Text),
                    new SQLiteParameter("@id", paymentId),
                    new SQLiteParameter("@ap", cbApartment.SelectedValue));
        }
    }

}
