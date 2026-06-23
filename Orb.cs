using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Drawing.Text;
using System.ComponentModel;
using System.Timers;
using System.Drawing.Imaging;

namespace WinFormsApp2
{
    public enum OrbTypes
    {
        Fire, Water, Grass, Light, Dark, Heart
    }

    public class Orb
    {
        public int Row { get; set; }
        public int Col { get; set; }
        public OrbTypes OrbType { get; set; }
        public Image Image { get; private set; }
        public const int Size = 100;
        public float YOffset { get; set; } = 0; // for animation

        public Orb(int row, int col, OrbTypes type)
        {
            Row = row;
            Col = col;
            OrbType = type;
            string path = Path.Combine(Application.StartupPath, "Images", type.ToString() + ".png");
            if (File.Exists(path))
                Image = Image.FromFile(path);
        }

        public Point GetPosition(int offsetX, int offsetY)
            => new Point(offsetX + Col * Size, offsetY + (int)(Row * Size + YOffset));

        public Orb Clone()
        {
            var newOrb = new Orb(Row, Col, OrbType);
            if (this.Image != null)
            {
                newOrb.Image = (Image)this.Image.Clone();
            }

            return newOrb;
        }
    }

    public class OrbBoardPanel : Panel
    {
        private Orb[,] orbs = new Orb[Globals.Rows, Globals.Cols];
        private Orb draggingOrb = null;
        private Point dragOffset;
        private Point mousePos;
        public int Combo = 0;
        public int[] EliminatedOrbs = new int[Enum.GetValues(typeof(OrbTypes)).Length];
        private Dictionary<(int, int), int> orbAlphas = new();
        private List<List<(int, int)>> seqOfEmt = new();
        private System.Windows.Forms.Timer fadeTimer;
        private System.Windows.Forms.Timer dropTimer;
        private List<(Orb orb, float targetYOffset)> droppingOrbs = new();
        private int currentSequenceIndex;
        private enum AnimationState { None, Fading, Dropping }
        private AnimationState animationState = AnimationState.None;
        public OrbBoardPanel()
        {
            //System.Diagnostics.Debug.WriteLine("test");
            DoubleBuffered = true;
            this.Size = new Size(Globals.Cols * Orb.Size + Globals.OffsetX * 2, Globals.Rows * Orb.Size + Globals.OffsetY * 2);
            this.BackColor = Color.Transparent;

            Random rand = new Random();

            int tmp = 1;
            for (int row = 0; row < Globals.Rows; row++)
            {
                for (int col = 0; col < Globals.Cols; col++)
                {
                    OrbTypes orbType;
                    do
                    {
                        orbType = (OrbTypes)rand.Next(Enum.GetValues(typeof(OrbTypes)).Length);
                        if (row == 0 && col == 0)
                            break;

                    } while (
                        (row >= 2 &&
                         orbs[row - 1, col].OrbType == orbType &&
                         orbs[row - 2, col].OrbType == orbType) ||
                        (col >= 2 &&
                         orbs[row, col - 1].OrbType == orbType &&
                         orbs[row, col - 2].OrbType == orbType)
                    );

                    int startX = Globals.OffsetX + col * Orb.Size;
                    int startY = Globals.OffsetY + row * Orb.Size;
                    Orb orb = new Orb(
                        row: row,
                        col: col,
                        type: orbType);

                    orbs[row, col] = orb;


                    tmp ^= (col == Globals.Cols - 1 ? 0 : 1);
                }
            }

            this.MouseDown += OnMouseDown;
            this.MouseMove += OnMouseMove;
            this.MouseUp += OnMouseUp;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;

            // �e�Ҧ� orb
            foreach (var orb in orbs)
            {
                if (orb == null) continue;
                int alpha = 255;
                if (draggingOrb == null && orbAlphas.TryGetValue((orb.Row, orb.Col), out int a))
                    alpha = Math.Max(0, a);

                if (alpha == 0) continue;

                ColorMatrix cm = new ColorMatrix();
                cm.Matrix33 = alpha / 255f;
                ImageAttributes attr = new ImageAttributes();
                attr.SetColorMatrix(cm, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);

                var pos = orb.GetPosition(Globals.OffsetX, Globals.OffsetY);
                g.DrawImage(orb.Image, new Rectangle(pos, new Size(Orb.Size, Orb.Size)), 0, 0, orb.Image.Width, orb.Image.Height, GraphicsUnit.Pixel, attr);
            }

            // �e���b�즲�� orb
            if (draggingOrb != null && draggingOrb.Image != null)
            {
                g.DrawImage(draggingOrb.Image,
                    new Rectangle(new Point(mousePos.X - dragOffset.X, mousePos.Y - dragOffset.Y), new Size(Orb.Size, Orb.Size)));
            }
        }

        private void OnMouseDown(object sender, MouseEventArgs e)
        {
            for (int r = 0; r < Globals.Rows; ++r)
            {
                for (int c = 0; c < Globals.Cols; ++c)
                {
                    var pos = orbs[r,c].GetPosition(Globals.OffsetX, Globals.OffsetY);
                    Rectangle rect = new Rectangle(pos, new Size(Orb.Size, Orb.Size));
                    if (rect.Contains(e.Location))
                    {
                        draggingOrb = orbs[r,c].Clone();
                        orbs[r,c] = null;
                        dragOffset = new Point(e.X - pos.X, e.Y - pos.Y);
                        mousePos = e.Location;
                        Invalidate();
                        break;
                    }
                }
            }
            
        }

        private void OnMouseMove(object sender, MouseEventArgs e)
        {
            if (draggingOrb != null)
            {
                mousePos = e.Location;
                bool inContains = false;
                for (int r = 0; r < Globals.Rows; ++r)
                {
                    for (int c = 0; c < Globals.Cols; ++c)
                    {
                        if (orbs[r, c] == null) continue;

                        var pos = orbs[r, c].GetPosition(Globals.OffsetX, Globals.OffsetY);
                        Rectangle rect = new Rectangle(pos, new Size(Orb.Size, Orb.Size));

                        if (rect.Contains(e.Location))
                        {
                            int dr = Math.Abs(draggingOrb.Row - r);
                            int dc = Math.Abs(draggingOrb.Col - c);

                            if ((dr == 1 && dc == 0) || (dr == 0 && dc == 1) || (dr == 1 && dc == 1))
                            {
                                var targetOrb = orbs[r, c];

                                orbs[draggingOrb.Row, draggingOrb.Col] = targetOrb;
                                targetOrb.Row = draggingOrb.Row;
                                targetOrb.Col = draggingOrb.Col;

                                //orbs[r, c] = draggingOrb;
                                draggingOrb.Row = r;
                                draggingOrb.Col = c;


                                inContains = true;
                            }
                            break;
                        }
                    }
                    if (inContains)
                        break;
                }
                Invalidate();

            }
        }

        private void OnMouseUp(object sender, MouseEventArgs e)
        {
            // ��}���ɭ�
            if (draggingOrb != null)
            {
                // �^���
                orbs[draggingOrb.Row, draggingOrb.Col] = draggingOrb;
                draggingOrb = null;
                

                InitialOrbValues();
                // check
                
                bool[,] emt = new bool[Globals.Rows, Globals.Cols];
                CountEliminateOrbs(emt);
                EliminateOrbs(emt);
                Invalidate();
            }
        }

        private void InitialOrbValues()
        {
            Combo = 0;
            for (int i = 0; i < EliminatedOrbs.Length; ++i)
            {
                EliminatedOrbs[i] = 0;
            }
            seqOfEmt.Clear();
        }

        private void CountEliminateOrbs(bool[,] emt)
        {
            bool[,] vis = new bool[Globals.Rows, Globals.Cols];

            for (int r = 0; r < Globals.Rows; ++r)
            {
                for (int c = 0; c < Globals.Cols; ++c)
                {
                    vis[r, c] = false;
                    emt[r, c] = false;
                }
            }
            for (int r = 0; r < Globals.Rows; ++r)
            {
                for (int c = 0; c < Globals.Cols; ++c)
                {
                    if (!vis[r, c])
                    {
                        vis[r, c] = true;
                        // Up
                        int cntUp = 0;
                        int t = 1;
                        while (0 <= r - t && orbs[r - t, c].OrbType == orbs[r, c].OrbType)
                        {
                            cntUp++;
                            t++;
                        }
                        // Down
                        int cntDown = 0;
                        t = 1;
                        while (r + t < Globals.Rows && orbs[r + t, c].OrbType == orbs[r, c].OrbType)
                        {
                            cntDown++;
                            t++;
                        }
                        if (cntUp + cntDown + 1 >= 3)
                        {
                            for (int k = 0; k <= cntUp; ++k) emt[r - k, c] = true;
                            for (int k = 0; k <= cntDown; ++k) emt[r + k, c] = true;
                        }
                        // Left
                        int cntLeft = 0;
                        t = 1;
                        while (0 <= c - t && orbs[r, c - t].OrbType == orbs[r, c].OrbType)
                        {
                            cntLeft++;
                            t++;
                        }
                        // Right
                        int cntRight = 0;
                        t = 1;
                        while (c + t < Globals.Cols && orbs[r, c + t].OrbType == orbs[r, c].OrbType)
                        {
                            cntRight++;
                            t++;
                        }
                        if (cntLeft + cntRight + 1 >= 3)
                        {
                            for (int k = 0; k <= cntLeft; ++k) emt[r, c - k] = true;
                            for (int k = 0; k <= cntRight; ++k) emt[r, c + k] = true;
                        }
                    }
                }
            }

            
        }

        private void EliminateOrbs(bool[,] emt)
        {
            bool noEmt = true;
            foreach (bool e in emt)
            {
                if (e == true) noEmt = false;
            }
            if (noEmt) return;

            bool[,] vis = new bool[Globals.Rows, Globals.Cols];
            for (int r = 0; r < Globals.Rows; ++r)
            {
                for (int c = 0; c < Globals.Cols; ++c)
                {
                    vis[r, c] = false;
                }
            }
            int[,] dir = { { 1, 0 }, { 0, 1 }, { -1, 0 }, { 0,-1 } };
            for (int r = 0; r < Globals.Rows; ++r)
            {
                for (int c = 0;c<Globals.Cols; ++c)
                {
                    if (emt[r, c] && !vis[r, c]) { 
                        Queue<ValueTuple<int,int>> q = new Queue<ValueTuple<int,int>>();
                        List<(int,int)> tmpSeq = new List<(int,int)> ();
                        q.Enqueue((r,c));
                        vis[r, c] = true;
                        while(q.Count > 0)
                        {
                            ValueTuple<int, int> now = q.Dequeue();
                            tmpSeq.Add(now);
                            EliminatedOrbs[(int)orbs[now.Item1, now.Item2].OrbType]++;
                            for (int d = 0; d < 4; ++d)
                            {
                                int tx = now.Item2 + dir[d, 0];
                                int ty = now.Item1 + dir[d, 1];
                                if (0<=tx && tx < Globals.Cols && 0 <= ty && ty < Globals.Rows)
                                {
                                    if (emt[ty,tx] == true && !vis[ty,tx] && orbs[ty,tx].OrbType == orbs[now.Item1, now.Item2].OrbType)
                                    {
                                        vis[ty, tx] = true;
                                        q.Enqueue((ty, tx));
                                    }
                                    
                                }
                            }
                        }
                        seqOfEmt.Add(tmpSeq);
                        ++Combo;
                    }
                    vis[r, c] = true;
                }
            }
            System.Diagnostics.Debug.WriteLine($"Combo = {Combo}");

            // FADE OUT 
            StartFadeOutSequence();
        }


        private void StartFadeOutSequence()
        {
            currentSequenceIndex = 0;
            orbAlphas.Clear();

            animationState = AnimationState.Fading;

            fadeTimer = new System.Windows.Forms.Timer();
            fadeTimer.Interval = 25;
            fadeTimer.Tick += FadeStep;
            fadeTimer.Start();
        }

        private void FadeStep(object sender, EventArgs e)
        {
            if (currentSequenceIndex >= seqOfEmt.Count)
            {
                fadeTimer.Stop();
                foreach (var tmpSeq in seqOfEmt)
                {
                    foreach(var (ty, tx) in tmpSeq)
                    {
                        orbs[ty, tx] = null;
                    }
                }
                seqOfEmt.Clear();
                StartDropAnimation();
                return;
            }

            var currentGroup = seqOfEmt[currentSequenceIndex];
            bool groupFinished = true;

            foreach (var (row, col) in currentGroup)
            {
                if (!orbAlphas.ContainsKey((row, col)))
                    orbAlphas[(row, col)] = 255;

                orbAlphas[(row, col)] = Math.Max(orbAlphas[(row, col)] - 25, 0);

                if (orbAlphas[(row, col)] > 0)
                    groupFinished = false;
            }

            Invalidate();

            if (groupFinished)
                currentSequenceIndex++;
        }

        private void test()
        {
            for (int r = 0; r < Globals.Rows; r++)
            {
                for (int c = 0; c < Globals.Cols; c++)
                {
                    System.Diagnostics.Debug.Write((orbs[r, c] == null) + " ");

                }
                System.Diagnostics.Debug.Write("\n");
            }
        }
        private void StartDropAnimation()
        {
            animationState = AnimationState.Dropping;
            droppingOrbs.Clear();

            Dictionary<(int row, int col), int> dropOffsets = new();

            for (int col = 0; col < Globals.Cols; col++)
            {
                int emptyCount = 0;
                for (int row = Globals.Rows - 1; row >= 0; row--)
                {
                    if (orbAlphas.TryGetValue((row, col), out int alpha) && alpha <= 0)
                    {
                        emptyCount++;
                    }
                    else if (emptyCount > 0)
                    {
                        dropOffsets[(row, col)] = emptyCount;
                    }
                }
            }

            // Process from bottom row upward to avoid overwriting orbs mid-move
            foreach (var kvp in dropOffsets.OrderByDescending(kvp => kvp.Key.row))
            {
                Orb orb = orbs[kvp.Key.row, kvp.Key.col];
                if (orb != null)
                {
                    int newRow = orb.Row + kvp.Value;
                    orbs[newRow, orb.Col] = orb.Clone();
                    orbs[newRow, orb.Col].Row = newRow;
                    orbs[newRow, orb.Col].YOffset = -kvp.Value * Orb.Size;
                    droppingOrbs.Add((orbs[newRow, orb.Col], 0));
                    orbs[orb.Row, orb.Col] = null;
                }
            }

            // Count empty slots per column for staggered start positions
            int[] colEmptyCount = new int[Globals.Cols];
            for (int col = 0; col < Globals.Cols; col++)
                for (int row = 0; row < Globals.Rows; row++)
                    if (orbs[row, col] == null) colEmptyCount[col]++;

            Random rand = new Random();
            for (int col = 0; col < Globals.Cols; col++)
            {
                int fillIdx = 0;
                for (int row = 0; row < Globals.Rows; row++)
                {
                    if (orbs[row, col] == null)
                    {
                        var type = (OrbTypes)rand.Next(Enum.GetValues(typeof(OrbTypes)).Length);
                        var newOrb = new Orb(row, col, type);
                        // Stack new orbs above the board: earlier orbs start higher
                        newOrb.YOffset = -(colEmptyCount[col] - fillIdx) * Orb.Size;
                        fillIdx++;
                        droppingOrbs.Add((newOrb, 0));
                        orbs[row, col] = newOrb;
                    }
                }
            }

            orbAlphas.Clear();
            dropTimer = new System.Windows.Forms.Timer();
            dropTimer.Interval = 15;
            dropTimer.Tick += DropStep;
            dropTimer.Start();
        }

        private void DropStep(object sender, EventArgs e)
        {
            bool finished = true;
            foreach (var (orb, _) in droppingOrbs)
            {
                if (orb.YOffset < 0)
                {
                    orb.YOffset += 10;
                    if (orb.YOffset > 0) orb.YOffset = 0;
                    finished = false;
                }
            }

            Invalidate();

            if (finished)
            {
                dropTimer.Stop();
                animationState = AnimationState.None;
                droppingOrbs.Clear();

                int preCombo = Combo;
                bool[,] emt = new bool[Globals.Rows, Globals.Cols];
                CountEliminateOrbs(emt);
                EliminateOrbs(emt);
                Invalidate();
            }
        }

    }

}
