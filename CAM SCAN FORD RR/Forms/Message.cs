using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace CAM_SCAN_FORD_RR
{
    public partial class Message: Form
    {
        [DllImportAttribute("user32.dll")]
        public static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);
        [DllImportAttribute("user32.dll")]
        public static extern bool ReleaseCapture();

        const int WM_LBUTTONDOWN = 0xA1;
        const int HT_CAPTION = 0x2;

        public Message()
        {
            InitializeComponent();
        }

        public string msg = "";

        private void Message_Load(object sender, EventArgs e)
        {
            //Muestra el mensaje
            lblMessage.Text = msg;
        }

        private void btnClose_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.OK;
        }

        private void tLayoutTitle_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ReleaseCapture();
                SendMessage(this.Handle, WM_LBUTTONDOWN, HT_CAPTION, 0);
            }
        }
    }
}
