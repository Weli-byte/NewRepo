using System;
using System.Windows.Forms;

namespace NotDefteri
{
    public class FindReplaceForm : Form
    {
        public string FoundText => txtFind.Text;
        public string ReplaceText => txtReplace.Text;
        public bool MatchCase => chkMatchCase.Checked;

        public event EventHandler? FindNextClicked;
        public event EventHandler? ReplaceClicked;
        public event EventHandler? ReplaceAllClicked;

        private readonly TextBox txtFind = new() { Dock = DockStyle.Top, PlaceholderText = "Ara..." };
        private readonly TextBox txtReplace = new() { Dock = DockStyle.Top, PlaceholderText = "Bununla değiştir..." };
        private readonly CheckBox chkMatchCase = new() { Text = "Büyük/küçük harf duyarlı", Dock = DockStyle.Top };
        private readonly FlowLayoutPanel buttons =
            new() { Dock = DockStyle.Bottom, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(6) };

        public FindReplaceForm()
        {
            Text = "Bul / Değiştir";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            Width = 420; Height = 200;

            var btnFind = new Button { Text = "Sonrakini Bul", AutoSize = true };
            var btnReplace = new Button { Text = "Değiştir", AutoSize = true };
            var btnReplaceAll = new Button { Text = "Tümünü Değiştir", AutoSize = true };

            btnFind.Click += (s, e) => FindNextClicked?.Invoke(this, EventArgs.Empty);
            btnReplace.Click += (s, e) => ReplaceClicked?.Invoke(this, EventArgs.Empty);
            btnReplaceAll.Click += (s, e) => ReplaceAllClicked?.Invoke(this, EventArgs.Empty);

            buttons.Controls.AddRange(new Control[] { btnFind, btnReplace, btnReplaceAll });

            var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };
            panel.Controls.Add(chkMatchCase);
            panel.Controls.Add(txtReplace);
            panel.Controls.Add(txtFind);

            Controls.Add(panel);
            Controls.Add(buttons);
        }
    }
}
