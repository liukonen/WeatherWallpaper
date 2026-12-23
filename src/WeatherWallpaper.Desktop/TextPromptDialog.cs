using System.Drawing;
using System.Windows.Forms;

namespace WeatherWallpaper.Desktop
{
    internal sealed class TextPromptDialog : Form
    {
        private readonly TextBox _input = new TextBox { Dock = DockStyle.Top };
        internal string Value => _input.Text;

        internal TextPromptDialog(string title, string initialValue, bool mask = true)
        {
            Text = title;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;
            ClientSize = new Size(380, 105);
            _input.Text = initialValue;
            _input.UseSystemPasswordChar = mask;
            var save = new Button { Text = "Save", DialogResult = DialogResult.OK, Anchor = AnchorStyles.Right | AnchorStyles.Bottom };
            var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Anchor = AnchorStyles.Right | AnchorStyles.Bottom };
            var panel = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 42,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(6)
            };
            panel.Controls.Add(save);
            panel.Controls.Add(cancel);
            Controls.Add(_input);
            Controls.Add(panel);
            AcceptButton = save;
            CancelButton = cancel;
        }
    }
}
