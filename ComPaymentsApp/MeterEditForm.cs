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
    public partial class MeterEditForm : Form
    {
        private int? meterId;
        private ComboBox cbApartment, cbService;
        private TextBox tbNumber, tbInitial;
        private DateTimePicker dpInstall;
        private CheckBox chkActive;

        public MeterEditForm(int? id)
        {
            meterId = id;
            Text = id == null ? "Новый счётчик" : "Редактирование счётчика";
            Size = new Size(430, 320);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(10), ColumnCount = 2 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            void Row(string label, Control c)
            {
                layout.Controls.Add(new Label { Text = label, TextAlign = ContentAlignment.MiddleRight, Dock = DockStyle.Fill }, 0, layout.RowCount);
                layout.Controls.Add(c, 1, layout.RowCount);
                layout.RowCount++;
            }

            cbApartment = new ComboBox { Width = 230, DropDownStyle = ComboBoxStyle.DropDownList };
            cbService = new ComboBox { Width = 230, DropDownStyle = ComboBoxStyle.DropDownList };
            tbNumber = new TextBox { Width = 230 };
            dpInstall = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 150 };
            tbInitial = new TextBox { Width = 150 };
            chkActive = new CheckBox { Text = "Счётчик действует", AutoSize = true };

            Row("Квартира:", cbApartment);
            Row("Услуга:", cbService);
            Row("№ счётчика:", tbNumber);
            Row("Установлен:", dpInstall);
            Row("Начальное показание:", tbInitial);
            Row("", chkActive);

            var btnSave = new Button { Text = "Сохранить", DialogResult = DialogResult.OK };
            var btnCancel = new Button { Text = "Отмена", DialogResult = DialogResult.Cancel };
            var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            flow.Controls.Add(btnSave); flow.Controls.Add(btnCancel);
            layout.Controls.Add(flow, 1, layout.RowCount);

            Controls.Add(layout);
            AcceptButton = btnSave; CancelButton = btnCancel;

            cbApartment.DataSource = Db.Query("SELECT Id, Address FROM Apartments ORDER BY Address");
            cbApartment.DisplayMember = "Address"; cbApartment.ValueMember = "Id";
            cbService.DataSource = Db.Query("SELECT Id, Name FROM Services ORDER BY Name");
            cbService.DisplayMember = "Name"; cbService.ValueMember = "Id";

            if (meterId != null) LoadData();
            else
            {
                dpInstall.Value = DateTime.Today;
                chkActive.Checked = true;
            }
            btnSave.Click += BtnSave;
        }

        private void LoadData()
        {
            var row = Db.Query("SELECT * FROM Meters WHERE Id = @id",
                new SQLiteParameter("@id", meterId)).Rows[0];
            cbApartment.SelectedValue = Convert.ToInt64(row["ApartmentId"]);
            cbService.SelectedValue = Convert.ToInt64(row["ServiceId"]);
            tbNumber.Text = row["MeterNumber"].ToString();
            DateTime d;
            if (DateTime.TryParse(row["InstallDate"].ToString(), out d)) dpInstall.Value = d;
            tbInitial.Text = Convert.ToDecimal(row["InitialValue"]).ToString("0.####");
            chkActive.Checked = Convert.ToInt64(row["IsActive"]) != 0;
        }

        private void BtnSave(object sender, EventArgs e)
        {
            if (cbApartment.SelectedValue == null || cbService.SelectedValue == null ||
                string.IsNullOrWhiteSpace(tbNumber.Text))
            {
                MessageBox.Show("Выберите квартиру, услугу и укажите номер счётчика.");
                DialogResult = DialogResult.None; return;
            }
            if (!decimal.TryParse(tbInitial.Text, out decimal initial) || initial < 0)
            {
                MessageBox.Show("Начальное показание должно быть неотрицательным числом.");
                DialogResult = DialogResult.None; return;
            }

            // Номер счётчика уникален в пределах пары «квартира + услуга»
            var dup = Db.Scalar(@"
                SELECT COUNT(*) FROM Meters
                WHERE ApartmentId = @ap AND ServiceId = @s AND MeterNumber = @n AND Id <> @id",
                new SQLiteParameter("@ap", cbApartment.SelectedValue),
                new SQLiteParameter("@s", cbService.SelectedValue),
                new SQLiteParameter("@n", tbNumber.Text.Trim()),
                new SQLiteParameter("@id", meterId ?? (object)0));
            if (Convert.ToInt64(dup) > 0)
            {
                MessageBox.Show("Счётчик с таким номером для этой квартиры и услуги уже есть.");
                DialogResult = DialogResult.None; return;
            }

            if (meterId == null)
                Db.Execute(@"INSERT INTO Meters (ApartmentId, ServiceId, MeterNumber, InstallDate, InitialValue, IsActive)
                         VALUES (@ap, @s, @n, @d, @iv, @act)",
                    new SQLiteParameter("@ap", cbApartment.SelectedValue),
                    new SQLiteParameter("@s", cbService.SelectedValue),
                    new SQLiteParameter("@n", tbNumber.Text.Trim()),
                    new SQLiteParameter("@d", dpInstall.Value.ToString("yyyy-MM-dd")),
                    new SQLiteParameter("@iv", initial),
                    new SQLiteParameter("@act", chkActive.Checked ? 1 : 0));
            else
                Db.Execute(@"UPDATE Meters SET ApartmentId = @ap, ServiceId = @s, MeterNumber = @n,
                         InstallDate = @d, InitialValue = @iv, IsActive = @act WHERE Id = @id",
                    new SQLiteParameter("@ap", cbApartment.SelectedValue),
                    new SQLiteParameter("@s", cbService.SelectedValue),
                    new SQLiteParameter("@n", tbNumber.Text.Trim()),
                    new SQLiteParameter("@d", dpInstall.Value.ToString("yyyy-MM-dd")),
                    new SQLiteParameter("@iv", initial),
                    new SQLiteParameter("@act", chkActive.Checked ? 1 : 0),
                    new SQLiteParameter("@id", meterId));
        }
    }
}
