using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace ComPaymentsApp
{
    public partial class ReadingsForm : Form
    {
        
        //InitializeComponent();
        private ComboBox cbApartment;
        private DataGridView grid;
        private Button btnEnter;

        public ReadingsForm()
        {
            Text = "Показания счётчиков";
            Size = new System.Drawing.Size(760, 420);
            StartPosition = FormStartPosition.CenterParent;

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 36, Padding = new Padding(5) };
            top.Controls.Add(new Label { Text = "Квартира:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            cbApartment = new ComboBox { Width = 320, DropDownStyle = ComboBoxStyle.DropDownList };
            top.Controls.Add(cbApartment);

            grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false
            };

            btnEnter = new Button { Text = "Внести показание", Width = 150, Dock = DockStyle.Bottom };
            btnEnter.Click += BtnEnter;

            Controls.Add(grid);
            Controls.Add(btnEnter);
            Controls.Add(top);

            Load += (s, e) => { LoadApartments(); LoadMeters(); };
            cbApartment.SelectedIndexChanged += (s, e) => LoadMeters();
        }

        private void LoadApartments()
        {
            cbApartment.DataSource = Db.Query("SELECT Id, Address FROM Apartments ORDER BY Address");
            cbApartment.DisplayMember = "Address";
            cbApartment.ValueMember = "Id";
        }

        private void LoadMeters()
        {
            if (cbApartment.SelectedValue == null) return;
            grid.DataSource = Db.Query(@"
            SELECT m.Id, s.Name AS Услуга, m.MeterNumber AS [№ счётчика],
                   COALESCE((SELECT r.Value FROM MeterReadings r
                             WHERE r.MeterId = m.Id
                             ORDER BY r.ReadingDate DESC, r.Id DESC LIMIT 1),
                            m.InitialValue) AS [Предыдущее],
                   (SELECT r.ReadingDate FROM MeterReadings r
                    WHERE r.MeterId = m.Id
                    ORDER BY r.ReadingDate DESC, r.Id DESC LIMIT 1) AS [Дата пред. показания]
            FROM Meters m
            JOIN Services s ON s.Id = m.ServiceId
            WHERE m.ApartmentId = @ap AND m.IsActive = 1
            ORDER BY s.Name",
                new SQLiteParameter("@ap", cbApartment.SelectedValue));
            grid.Columns["Id"].Visible = false;
        }

        private void BtnEnter(object sender, EventArgs e)
        {
            if (grid.CurrentRow == null)
            {
                MessageBox.Show("Выберите счётчик в таблице."); return;
            }
            int meterId = Convert.ToInt32(grid.CurrentRow.Cells["Id"].Value);
            using (var f = new ReadingEditForm(meterId))
                if (f.ShowDialog() == DialogResult.OK) LoadMeters();
        }
    }
    
}
