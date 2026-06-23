using System;
using System.Drawing;
using System.Windows.Forms;
using static System.Windows.Forms.AxHost;

namespace WinFormsApp2
{
    public partial class GameForm : Form
    {


        public GameForm(int level = 1)
        {
            InitializeComponent();

            this.ClientSize = new Size(600, 1000);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Text = "轉珠遊戲";

            OrbBoardPanel orbBoardPanel = new OrbBoardPanel();
            GenerateOrbs(orbBoardPanel);
        }
        private void GameForm_Load(object sender, EventArgs e)
        {

        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            int tmp = 1;
            for (int row = 0; row < Globals.Rows; row++)
            {
                for (int col = 0; col < Globals.Cols; col++)
                {
                    int startX = Globals.OffsetX + col * Globals.gridSize;
                    int startY = Globals.OffsetY + row * Globals.gridSize;
                    Rectangle rect = new Rectangle(startX, startY, Globals.gridSize, Globals.gridSize);

                    Color blockColor = (tmp == 1)
                        ? Color.FromArgb(100, 33, 0)
                        : Color.FromArgb(162, 52, 0);

                    using (Brush brush = new SolidBrush(blockColor))
                    {
                        e.Graphics.FillRectangle(brush, rect);
                    }

                    tmp ^= (col == Globals.Cols - 1 ? 0 : 1);
                }
            }
        }


        private void GenerateOrbs(OrbBoardPanel orbBoardPanel)
        {
            this.Controls.Add(orbBoardPanel);
        }
    }
}
