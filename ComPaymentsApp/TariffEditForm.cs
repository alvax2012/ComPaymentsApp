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
    public partial class TariffEditForm : Form
    {
        private int? tariffId;
        private ComboBox cbProvider, cbService;
        private TextBox tbPrice;
        private DateTimePicker dpValidFrom;

        public TariffEditForm(int? id)
        {
            tariffId = id;
            Text = id == null ? "Новый тариф" : "Редактирование тарифа";
            Size = new Size(400, 250);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(10), ColumnCount = 2 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            void Row(string label, Control c)
            {
                layout.Controls.Add(new Label { Text = label, TextAlign = ContentAlignment.MiddleRight, Dock = DockStyle.Fill }, 0, layout.RowCount);
                layout.Controls.Add(c, 1, layout.RowCount);
                layout.RowCount++;
            }

            cbProvider = new ComboBox { Width = 220, DropDownStyle = ComboBoxStyle.DropDownList };
            cbService = new ComboBox { Width = 220, DropDownStyle = ComboBoxStyle.DropDownList };
            tbPrice = new TextBox { Width = 150 };
            dpValidFrom = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 150 };

            Row("Поставщик:", cbProvider);
            Row("Услуга:", cbService);
            Row("Цена:", tbPrice);
            Row("Действует с:", dpValidFrom);

            var btnSave = new Button { Text = "Сохранить", DialogResult = DialogResult.OK };
            var btnCancel = new Button { Text = "Отмена", DialogResult = DialogResult.Cancel };
            var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            flow.Controls.Add(btnSave);
            flow.Controls.Add(btnCancel);
            layout.Controls.Add(flow, 1, layout.RowCount);

            Controls.Add(layout);
            AcceptButton = btnSave;
            CancelButton = btnCancel;

            cbProvider.DataSource = Db.Query("SELECT Id, Name FROM Providers ORDER BY Name");
            cbProvider.DisplayMember = "Name"; cbProvider.ValueMember = "Id";
            cbService.DataSource = Db.Query("SELECT Id, Name FROM Services ORDER BY Name");
            cbService.DisplayMember = "Name"; cbService.ValueMember = "Id";

            if (tariffId != null) LoadData();
            else dpValidFrom.Value = new DateTime(DateTime.Today.Year, 1, 1); // новый тариф — с начала года

            btnSave.Click += BtnSave;
        }

        private void LoadData()
        {
            var row = Db.Query("SELECT * FROM Tariffs WHERE Id = @id",
                new SQLiteParameter("@id", tariffId)).Rows[0];
            cbProvider.SelectedValue = Convert.ToInt64(row["ProviderId"]);
            cbService.SelectedValue = Convert.ToInt64(row["ServiceId"]);
            tbPrice.Text = Convert.ToDecimal(row["Price"]).ToString("0.####");
            dpValidFrom.Value = DateTime.Parse(row["ValidFrom"].ToString());
        }

        private void BtnSave(object sender, EventArgs e)
        {
            if (cbProvider.SelectedValue == null || cbService.SelectedValue == null)
            {
                MessageBox.Show("Выберите поставщика и услугу."); DialogResult = DialogResult.None; return;
            }
            if (!decimal.TryParse(tbPrice.Text, out decimal price) || price <= 0)
            {
                MessageBox.Show("Цена должна быть положительным числом."); DialogResult = DialogResult.None; return;
            }

            // Защита от дублей: один тариф на пару «поставщик + услуга» на одну дату
            var dup = Db.Scalar(@"
                SELECT COUNT(*) FROM Tariffs
                WHERE ProviderId = @pr AND ServiceId = @s AND ValidFrom = @d AND Id <> @id",
                new SQLiteParameter("@pr", cbProvider.SelectedValue),
                new SQLiteParameter("@s", cbService.SelectedValue),
                new SQLiteParameter("@d", dpValidFrom.Value.ToString("yyyy-MM-dd")),
                new SQLiteParameter("@id", tariffId ?? (object)0));
            if (Convert.ToInt64(dup) > 0)
            {
                MessageBox.Show("Тариф для этой пары «поставщик + услуга» с такой датой уже есть.");
                DialogResult = DialogResult.None; return;
            }

            if (tariffId == null)
                Db.Execute(@"INSERT INTO Tariffs (ProviderId, ServiceId, Price, ValidFrom)
                         VALUES (@pr, @s, @p, @d)",
                    new SQLiteParameter("@pr", cbProvider.SelectedValue),
                    new SQLiteParameter("@s", cbService.SelectedValue),
                    new SQLiteParameter("@p", price),
                    new SQLiteParameter("@d", dpValidFrom.Value.ToString("yyyy-MM-dd")));
            else
                Db.Execute(@"UPDATE Tariffs SET ProviderId = @pr, ServiceId = @s,
                         Price = @p, ValidFrom = @d WHERE Id = @id",
                    new SQLiteParameter("@pr", cbProvider.SelectedValue),
                    new SQLiteParameter("@s", cbService.SelectedValue),
                    new SQLiteParameter("@p", price),
                    new SQLiteParameter("@d", dpValidFrom.Value.ToString("yyyy-MM-dd")),
                    new SQLiteParameter("@id", tariffId));
        }
    }
}
