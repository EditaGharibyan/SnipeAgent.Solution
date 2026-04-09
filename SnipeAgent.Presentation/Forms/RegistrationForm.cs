using SnipeAgent.Domain.Models;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection.Emit;
using System.Text;
using System.Threading.Tasks;
using static System.Net.Mime.MediaTypeNames;
using Font = System.Drawing.Font;
using Label = System.Windows.Forms.Label;
namespace SnipeAgent.Presentation.Forms
{
    public class RegistrationForm : Form
    {
        private TextBox _nameBox = null!;
        private TextBox _roomBox = null!;
        private Button _saveBtn = null!;

        public RegistrationInfo? Result { get; private set; }

        public RegistrationForm()
        {
            InitializeComponents();
        }

        private void InitializeComponents()
        {
            Text = "SnipeAgent — Գրանցում";
            Width = 420;
            Height = 280;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.White;
            Font = new System.Drawing.Font("Segoe UI", 10f);

            var titleLabel = new Label
            {
                Text = "Համակարգչի առաջին գրանցում",
                Left = 20,
                Top = 20,
                Width = 370,
                Height = 30,
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 120, 215)
            };

            var nameLabel = new Label
            {
                Text = "Համակարգչի անուն *",
                Left = 20,
                Top = 68,
                Width = 200,
                Height = 22
            };

            _nameBox = new TextBox
            {
                Left = 20,
                Top = 92,
                Width = 360,
                Height = 30,
                Text = Environment.MachineName
            };

            var roomLabel = new Label
            {
                Text = "Լսարանի / սենյակի համար *",
                Left = 20,
                Top = 132,
                Width = 250,
                Height = 22
            };

            _roomBox = new TextBox
            {
                Left = 20,
                Top = 156,
                Width = 360,
                Height = 30
            };

            _saveBtn = new Button
            {
                Text = "Պահպանել և շարունակել",
                Left = 110,
                Top = 200,
                Width = 200,
                Height = 36,
                BackColor = Color.FromArgb(0, 120, 215),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            _saveBtn.FlatAppearance.BorderSize = 0;
            _saveBtn.Click += OnSave;

            Controls.AddRange(new Control[]
                { titleLabel, nameLabel, _nameBox, roomLabel, _roomBox, _saveBtn });
        }

        private void OnSave(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_nameBox.Text))
            {
                MessageBox.Show("Խնդրում ենք մուտքագրել համակարգչի անունը։",
                    "Սխալ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _nameBox.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(_roomBox.Text))
            {
                MessageBox.Show("Խնդրում ենք մուտքագրել լսարանի համարը։",
                    "Սխալ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _roomBox.Focus();
                return;
            }

            Result = new RegistrationInfo
            {
                AssetName = _nameBox.Text.Trim(),
                RoomNumber = _roomBox.Text.Trim(),
                IsRegistered = true,
                RegisteredAt = DateTime.Now
            };

            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
