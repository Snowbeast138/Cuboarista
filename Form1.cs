using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Cuboarista
{
    public partial class Form1 : Form
    {
        public class Vector3
        {
            public float

                    X,
                    Y,
                    Z;

            public Vector3(float x, float y, float z)
            {
                X = x;
                Y = y;
                Z = z;
            }
        }

        private List<Vector3> vertices = new List<Vector3>();

        private List<Tuple<int, int>> edges = new List<Tuple<int, int>>();

        private int subdivisions = 0;

        private int draggedVertexIndex = -1;

        private bool isRotating = false; // Controla si estamos rotando la cámara

        private Point lastMousePosition;

        // Configuración de la cámara / proyección
        private float scale = 150f;

        private float rotX = (float) Math.PI / 6;

        private float rotY = (float) Math.PI / 4;

        public Form1()
        {
            InitializeComponent();

            this.DoubleBuffered = true;
            this.KeyPreview = true;
            this.BackColor = Color.FromArgb(30, 30, 30);
            this.Text = "Cuboarista";
            this.Size = new Size(800, 600);

            this.Paint += Form1_Paint;
            this.KeyDown += Form1_KeyDown;
            this.MouseDown += Form1_MouseDown;
            this.MouseMove += Form1_MouseMove;
            this.MouseUp += Form1_MouseUp;

            GenerateCube();
        }

        private void GenerateCube()
        {
            vertices.Clear();
            edges.Clear();

            Vector3[] corners =
                new Vector3[8]
                {
                    new Vector3(-1, -1, -1),
                    new Vector3(1, -1, -1),
                    new Vector3(1, 1, -1),
                    new Vector3(-1, 1, -1),
                    new Vector3(-1, -1, 1),
                    new Vector3(1, -1, 1),
                    new Vector3(1, 1, 1),
                    new Vector3(-1, 1, 1)
                };
            vertices.AddRange (corners);

            int[,] baseEdges =
                new int[,] {
                    { 0, 1 },
                    { 1, 2 },
                    { 2, 3 },
                    { 3, 0 },
                    { 4, 5 },
                    { 5, 6 },
                    { 6, 7 },
                    { 7, 4 },
                    { 0, 4 },
                    { 1, 5 },
                    { 2, 6 },
                    { 3, 7 }
                };

            for (int i = 0; i < baseEdges.GetLength(0); i++)
            {
                int startIndex = baseEdges[i, 0];
                int endIndex = baseEdges[i, 1];

                Vector3 start = corners[startIndex];
                Vector3 end = corners[endIndex];

                int previousIndex = startIndex;

                for (int step = 1; step <= subdivisions; step++)
                {
                    float t = (float) step / (subdivisions + 1);
                    Vector3 midPoint =
                        new Vector3(start.X + (end.X - start.X) * t,
                            start.Y + (end.Y - start.Y) * t,
                            start.Z + (end.Z - start.Z) * t);

                    vertices.Add (midPoint);
                    int newIndex = vertices.Count - 1;

                    edges.Add(new Tuple<int, int>(previousIndex, newIndex));
                    previousIndex = newIndex;
                }

                edges.Add(new Tuple<int, int>(previousIndex, endIndex));
            }
        }

        // --- MATEMÁTICAS DE PROYECCIÓN Y ROTACIÓN ---
        private Vector3 Rotate(Vector3 v)
        {
            // Rotar en Y (Giro horizontal)
            float x1 =
                v.X * (float) Math.Cos(rotY) - v.Z * (float) Math.Sin(rotY);
            float z1 =
                v.X * (float) Math.Sin(rotY) + v.Z * (float) Math.Cos(rotY);
            float y1 = v.Y;

            // Rotar en X (Giro vertical)
            float y2 =
                y1 * (float) Math.Cos(rotX) - z1 * (float) Math.Sin(rotX);
            float z2 =
                y1 * (float) Math.Sin(rotX) + z1 * (float) Math.Cos(rotX);
            float x2 = x1;

            return new Vector3(x2, y2, z2);
        }

        private Vector3 InverseRotate(Vector3 v)
        {
            float invRotX = -rotX;
            float invRotY = -rotY;

            // Invertir Rotación en X
            float y1 =
                v.Y * (float) Math.Cos(invRotX) -
                v.Z * (float) Math.Sin(invRotX);
            float z1 =
                v.Y * (float) Math.Sin(invRotX) +
                v.Z * (float) Math.Cos(invRotX);
            float x1 = v.X;

            // Invertir Rotación en Y
            float x2 =
                x1 * (float) Math.Cos(invRotY) - z1 * (float) Math.Sin(invRotY);
            float z2 =
                x1 * (float) Math.Sin(invRotY) + z1 * (float) Math.Cos(invRotY);
            float y2 = y1;

            return new Vector3(x2, y2, z2);
        }

        private PointF Project(Vector3 v)
        {
            Vector3 rotated = Rotate(v);
            return new PointF((this.ClientSize.Width / 2f) + rotated.X * scale,
                (this.ClientSize.Height / 2f) + rotated.Y * scale);
        }

        // --- RENDERIZADO ---
        private void Form1_Paint(object sender, PaintEventArgs e)
        {
            e.Graphics.SmoothingMode =
                System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            Pen edgePen = new Pen(Color.Magenta, 2f);
            Brush vertexBrush = Brushes.White;
            Brush highlightBrush = Brushes.Yellow;

            foreach (var edge in edges)
            {
                PointF p1 = Project(vertices[edge.Item1]);
                PointF p2 = Project(vertices[edge.Item2]);
                e.Graphics.DrawLine (edgePen, p1, p2);
            }

            for (int i = 0; i < vertices.Count; i++)
            {
                PointF p = Project(vertices[i]);
                int size = (i == draggedVertexIndex) ? 10 : 6;
                Brush currentBrush =
                    (i == draggedVertexIndex) ? highlightBrush : vertexBrush;

                e
                    .Graphics
                    .FillEllipse(currentBrush,
                    p.X - size / 2,
                    p.Y - size / 2,
                    size,
                    size);
            }
        }

        // --- CONTROLES DE INTERACCIÓN ---
        private void Form1_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Oemplus || e.KeyCode == Keys.Add)
            {
                subdivisions++;
                GenerateCube();
                Invalidate();
            }
            else if (e.KeyCode == Keys.OemMinus || e.KeyCode == Keys.Subtract)
            {
                if (subdivisions > 0)
                {
                    subdivisions--;
                    GenerateCube();
                    Invalidate();
                }
            }
        }

        private void Form1_MouseDown(object sender, MouseEventArgs e)
        {
            draggedVertexIndex = -1;
            isRotating = false;

            // 1. Verificar primero si el clic intercepta algún vértice
            for (int i = 0; i < vertices.Count; i++)
            {
                PointF p = Project(vertices[i]);
                float dx = p.X - e.X;
                float dy = p.Y - e.Y;

                if (
                    (dx * dx + dy * dy) < 64 // Rango de selección
                )
                {
                    draggedVertexIndex = i;
                    lastMousePosition = e.Location;
                    Invalidate();
                    return; // Terminamos aquí si seleccionamos un punto
                }
            }

            // 2. Si no tocó ningún vértice, asumimos que hizo clic en la zona negra del fondo
            isRotating = true;
            lastMousePosition = e.Location;
        }

        private void Form1_MouseMove(object sender, MouseEventArgs e)
        {
            // Caso A: Se está deformando un vértice particular
            if (draggedVertexIndex != -1)
            {
                float deltaX = (e.X - lastMousePosition.X) / scale;
                float deltaY = (e.Y - lastMousePosition.Y) / scale;

                Vector3 currentVertex = vertices[draggedVertexIndex];
                Vector3 rotated = Rotate(currentVertex);

                rotated.X += deltaX;
                rotated.Y += deltaY;

                vertices[draggedVertexIndex] = InverseRotate(rotated);
                lastMousePosition = e.Location;

                Invalidate();
            } // Caso B: Se está arrastrando el fondo, rotamos la escena entera
            else if (isRotating)
            {
                // Variación del movimiento del ratón en píxeles
                float deltaX = e.X - lastMousePosition.X;
                float deltaY = e.Y - lastMousePosition.Y;

                // El desplazamiento horizontal altera el eje Y. El vertical altera el eje X.
                // 0.005f funciona como factor de sensibilidad física. Puedes ajustarlo.
                rotY += deltaX * 0.005f;
                rotX += deltaY * 0.005f;

                lastMousePosition = e.Location;
                Invalidate(); // Fuerza el redibujado de la proyección con los nuevos ángulos
            }
        }

        private void Form1_MouseUp(object sender, MouseEventArgs e)
        {
            draggedVertexIndex = -1;
            isRotating = false;
            Invalidate();
        }
    }
}
