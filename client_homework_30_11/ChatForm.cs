using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace client_homework_30_11
{
    public class ChatForm : Form
    {
        private readonly UdpClient udpClient = new UdpClient(0);
        private readonly IPEndPoint serverEndPoint = new IPEndPoint(IPAddress.Parse("127.0.0.1"), 12345);

        private readonly TextBox chatBox = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical };
        private readonly TextBox txtMessage = new TextBox { Dock = DockStyle.Fill };
        private readonly Button btnSend = new Button { Text = "Send", Dock = DockStyle.Right };
        private readonly Button btnPhoto = new Button { Text = "Photo", Dock = DockStyle.Left };
        private readonly PictureBox pbPhoto = new PictureBox { Dock = DockStyle.Right, Width = 200, SizeMode = PictureBoxSizeMode.Zoom };

        public ChatForm()
        {
            Text = "UDP Chat";
            Width = 700;
            Height = 400;
            AcceptButton = btnSend;

            var bottomBar = new Panel { Dock = DockStyle.Bottom, Height = 30 };
            bottomBar.Controls.AddRange(new Control[] { txtMessage, btnPhoto, btnSend });
            Controls.AddRange(new Control[] { chatBox, pbPhoto, bottomBar });

            btnSend.Click += BtnSend_Click;
            btnPhoto.Click += BtnPhoto_Click;
            Load += (s, e) =>
            {
                SendToServer(0, Encoding.UTF8.GetBytes("(joined)"));
                _ = ReceiveMessages();
            };
        }

        // type: 0 = текст, 1 = картинка
        private void SendToServer(byte type, byte[] payload)
        {
            byte[] data = new byte[payload.Length + 1];
            data[0] = type;
            payload.CopyTo(data, 1);
            udpClient.Send(data, data.Length, serverEndPoint);
        }

        private void BtnSend_Click(object sender, EventArgs e)
        {
            if (txtMessage.Text == "") return;
            SendToServer(0, Encoding.UTF8.GetBytes(txtMessage.Text));
            chatBox.AppendText("Me: " + txtMessage.Text + Environment.NewLine);
            txtMessage.Clear();
        }

        private void BtnPhoto_Click(object sender, EventArgs e)
        {
            var dialog = new OpenFileDialog { Filter = "Images|*.jpg;*.jpeg;*.png;*.bmp;*.gif" };
            if (dialog.ShowDialog() != DialogResult.OK) return;

            byte[] photo = ShrinkImage(dialog.FileName);
            SendToServer(1, photo);

            chatBox.AppendText("Me: [photo]" + Environment.NewLine);
            pbPhoto.Image?.Dispose();
            pbPhoto.Image = Image.FromStream(new MemoryStream(photo));
        }

        // Уменьшаем картинку, пока JPEG не станет меньше 60 КБ (лимит UDP ~64 КБ)
        private byte[] ShrinkImage(string path)
        {
            using (var original = Image.FromFile(path))
            {
                double scale = Math.Min(1.0, 500.0 / Math.Max(original.Width, original.Height));
                while (true)
                {
                    using (var small = new Bitmap(original, (int)(original.Width * scale), (int)(original.Height * scale)))
                    using (var ms = new MemoryStream())
                    {
                        small.Save(ms, ImageFormat.Jpeg);
                        if (ms.Length < 60000) return ms.ToArray();
                    }
                    scale *= 0.7;
                }
            }
        }

        private async Task ReceiveMessages()
        {
            while (true)
            {
                try
                {
                    var result = await udpClient.ReceiveAsync();
                    byte[] data = result.Buffer;

                    if (data[0] == 1)
                    {
                        pbPhoto.Image?.Dispose();
                        pbPhoto.Image = Image.FromStream(new MemoryStream(data, 1, data.Length - 1));
                        chatBox.AppendText("Other: [photo]" + Environment.NewLine);
                    }
                    else
                    {
                        chatBox.AppendText("Other: " + Encoding.UTF8.GetString(data, 1, data.Length - 1) + Environment.NewLine);
                    }
                }
                catch (SocketException)
                {

                }
            }
        }
    }
}