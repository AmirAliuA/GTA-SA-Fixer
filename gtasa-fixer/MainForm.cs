using Microsoft.Win32;

namespace gtasa_fixer
{
    public partial class MainForm : Form
    {
        public MainForm()
        {
            InitializeComponent();
        }

        private void creditsfileToolStripMenuItem(object sender, EventArgs e)
        {
            using (CreditsForm creditsForm = new CreditsForm())
            {
                creditsForm.ShowDialog();
            }
        }

        private void creditsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            using (CreditsForm creditsForm = new CreditsForm())
            {
                creditsForm.ShowDialog(this);
            }
        }
    }
}
