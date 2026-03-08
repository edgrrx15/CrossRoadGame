using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CrossRoad
{
    public partial class Form1 : Form
    {

        //Constantes
        const int WIDTH_FORMULARIO = 420;
        const int HEIGHT_FORMULARIO = 680;
        const int PLAYER_SIZE = 52;
        const int VEHICLE_W = 85;
        const int VEHICLE_H = 48;
        const int CARRIL_ALTURA = 90; // altura de cada fila (pasto O carretera)

        // ─── Colores ──────────────────────────────────────────────
        static readonly Color COLOR_PASTO = Color.FromArgb(90, 160, 70);
        static readonly Color COLOR_PASTO_OSC = Color.FromArgb(75, 135, 58);
        static readonly Color COLOR_CARRETERA = Color.FromArgb(55, 60, 65);
        static readonly Color COLOR_CARRETERA_OSC = Color.FromArgb(45, 50, 55);
        static readonly Color COLOR_LINEA_CARRT = Color.FromArgb(255, 220, 0);
        static readonly Color COLOR_ACENTO = Color.FromArgb(255, 210, 0);
        static readonly Color COLOR_UI_BG = Color.FromArgb(210, 15, 15, 25);

        //Temporaziador
        Timer juegoTimer = new Timer();
        Timer animacionTimer = new Timer();

        //Jugador
        PictureBox jugador = new PictureBox();
        float posicionJugadorX = 200f;
        float posicionJugadorY = 630f;
        float velocidadJugador = 5f;
        bool moverArriba, moverAbajo, moverIzquierda, moverDerecha;
        bool juegoActivo = true;

        //Obstaculos
        List<PictureBox> vehiculos = new List<PictureBox>();
        public float posicionVehiculoY = 0f;
        public float posicionVehiculoX = 0f;
        public float velocidadVehiculos = 3f;
        List<int> direcciones = new List<int>();
        List<float> velocidades = new List<float>();
        // Guardamos en qué carril (Y) está cada vehículo para saber si es carretera
        List<int> carrilesPosY = new List<int>();


        //Camara 
        public float posicionCamaraY = 0f;

        // ─── Layout de filas ──────────────────────────────────────
        // Cada fila es: y (en coords mundo), esCarretera
        // Las generamos infinitamente al hacer scroll
        List<(float y, bool esCarretera)> filas = new List<(float, bool)>();
        float mundoOffsetAcumulado = 0f; // total desplazado para saber qué filas generar


        //Variables de juego
        Random rnd = new Random();
        int puntaje = 0;
        int nivel = 1;
        int nivelDificultad = 1;
        float velocidadBase = 2.2f;


        private readonly object[] imagenesVehiculos = new Image[]
            {
                Properties.Resources.bus,
                Properties.Resources.bus_school,
                Properties.Resources.ambulance,
                Properties.Resources.convertible
            };


        public void ConfiguracionFormulario()
        {
            this.Text = "Cross Road";
            this.Width = WIDTH_FORMULARIO;
            this.Height = HEIGHT_FORMULARIO;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.MinimizeBox = false;
            this.MaximizeBox = false;
            this.KeyPreview = true;
            this.BackColor = COLOR_PASTO;
            this.KeyDown += MovimientoTeclado;
            this.Paint += FormPaint;
            this.KeyUp += (s, e) =>
            {
                if (e.KeyCode == Keys.W) moverArriba = false;
                if (e.KeyCode == Keys.S) moverAbajo = false;
                if (e.KeyCode == Keys.A) moverIzquierda = false;
                if (e.KeyCode == Keys.D) moverDerecha = false;
            };

        }


        public Form1()
        {
            InitializeComponent();
            ConfiguracionFormulario();
            IniciarFilas();
            IniciarJuego();

            //Configurar temporizador de juego
            juegoTimer.Interval = 20;
            juegoTimer.Tick += JugadorTimer_Tick;
            juegoTimer.Start();

            this.DoubleBuffered = true;
        }


        public void JugadorTimer_Tick(object sender, EventArgs e)
        {
            MoverJugador();
            MoverVehiculos();
            VerificarColision();
            this.Invalidate();
        }

        void FormPaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;

            foreach (var fila in filas)
            {
                int fy = (int)(fila.y - posicionCamaraY);
                if (fy > HEIGHT_FORMULARIO + CARRIL_ALTURA) continue;
                if (fy < -CARRIL_ALTURA) continue;

                if (fila.esCarretera)
                    DibujarCarretera(g, fy);
                else
                    DibujarPasto(g, fy);
            }
        }

        void DibujarCarretera(Graphics g, int y)
        {
            // Fondo asfalto
            g.FillRectangle(new SolidBrush(COLOR_CARRETERA), 0, y, WIDTH_FORMULARIO, CARRIL_ALTURA);

            // Franja más oscura arriba y abajo (bordillo)
            g.FillRectangle(new SolidBrush(Color.FromArgb(35, 38, 42)), 0, y, WIDTH_FORMULARIO, 6);
            g.FillRectangle(new SolidBrush(Color.FromArgb(35, 38, 42)), 0, y + CARRIL_ALTURA - 6, WIDTH_FORMULARIO, 6);

            // Línea discontinua central amarilla
            int centroY = y + CARRIL_ALTURA / 2 - 2;
            using (var pen = new Pen(COLOR_LINEA_CARRT, 4))
            {
                pen.DashStyle = DashStyle.Custom;
                pen.DashPattern = new float[] { 4f, 3f };
                g.DrawLine(pen, 0, centroY, WIDTH_FORMULARIO, centroY);
            }
        }

        void DibujarPasto(Graphics g, int y)
        {
            // Alternar franjas de pasto para dar textura
            for (int x = 0; x < WIDTH_FORMULARIO; x += 30)
            {
                bool impar = (x / 30) % 2 == 0;
                Color c = impar ? COLOR_PASTO : COLOR_PASTO_OSC;
                g.FillRectangle(new SolidBrush(c), x, y, 30, CARRIL_ALTURA);
            }
        }

        void IniciarFilas()
        {
            filas.Clear();
            int totalFilas = HEIGHT_FORMULARIO / CARRIL_ALTURA + 3;
            for (int i = 0; i < totalFilas; i++)
            {
                bool esCarretera = (i % 2 == 0);
                filas.Add((i * CARRIL_ALTURA, esCarretera));
            }
        }

        void IniciarJuego()
        {
            IniciarJugador();
            IniciarVehiculos();
            jugador.BringToFront();
            juegoActivo = true;
            juegoTimer.Start();
        }

        public void IniciarJugador()
        {
            jugador.Size = new System.Drawing.Size(35, 35);
            jugador.Location = new System.Drawing.Point((int)posicionJugadorX, (int)posicionJugadorY);
            jugador.Image = Properties.Resources.player_back;
            //Coloca la imagen del tamaño del cuadro del jugador
            jugador.SizeMode = PictureBoxSizeMode.StretchImage;
            //Hace que el fondo del jugador sea transparente
            jugador.BackColor = System.Drawing.Color.Transparent;
            jugador.Parent = this;
            this.Controls.Add(jugador);

        }

        public void IniciarVehiculos()
        {
            foreach (var v in vehiculos)
                this.Controls.Remove(v);

            vehiculos.Clear();
            direcciones.Clear();
            velocidades.Clear();
            carrilesPosY.Clear();

            float velMax = velocidadBase + nivelDificultad * 0.5f;

            foreach (var fila in filas)
            {
                // Solo generar en carreteras
                if (!fila.esCarretera) continue;

                int filaY = (int)fila.y;

                // Zona segura donde empieza el jugador
                if (filaY >= posicionJugadorY - 80 && filaY <= posicionJugadorY + 80)
                    continue;

                int idxCarril = (int)(fila.y / CARRIL_ALTURA);
                int dir = (idxCarril % 2 == 0) ? 1 : -1;

                float vel = velocidadBase + (float)(rnd.NextDouble() * velMax);

                int cantidad = 2 + rnd.Next(0, nivel + 1);
                int espacio = (WIDTH_FORMULARIO + VEHICLE_W) / cantidad;

                for (int i = 0; i < cantidad; i++)
                {
                    PictureBox v = new PictureBox();
                    v.Size = new Size(VEHICLE_W, VEHICLE_H);
                    v.SizeMode = PictureBoxSizeMode.StretchImage;
                    v.BackColor = Color.Transparent;

                    Image img = (Image)imagenesVehiculos[rnd.Next(imagenesVehiculos.Length)];

                    if (dir == -1)
                    {
                        Bitmap bmp = new Bitmap(img);
                        bmp.RotateFlip(RotateFlipType.RotateNoneFlipX);
                        v.Image = bmp;
                    }
                    else
                    {
                        v.Image = img;
                    }

                    int startX;

                    if (dir == 1)
                        startX = -VEHICLE_W - (i * espacio);
                    else
                        startX = WIDTH_FORMULARIO + (i * espacio);

                    // Posición real del carril (mundo)
                    int carrilY = filaY + (CARRIL_ALTURA - VEHICLE_H) / 2;

                    // Posición en pantalla considerando cámara
                    int pantallaY = (int)(carrilY - posicionCamaraY);

                    v.Location = new Point(startX, pantallaY);

                    this.Controls.Add(v);

                    vehiculos.Add(v);
                    direcciones.Add(dir);
                    velocidades.Add(vel);
                    carrilesPosY.Add(carrilY);
                }
            }

            jugador.BringToFront();
        }
        void GameLoop(object sender, EventArgs e)
        {
            MoverJugador();
            MoverVehiculos();
            VerificarColision();
            this.Invalidate(); // redibujar fondo
        }

        public void MoverJugador()
        {
            if (!juegoActivo) return;
            if (moverArriba)
            {
                posicionJugadorY -= velocidadJugador;
                jugador.Image = Properties.Resources.player_back;
            }
            if (moverAbajo)
            {
                posicionJugadorY += velocidadJugador;
                jugador.Image = Properties.Resources.player_walk1;
            }
            if (moverIzquierda)
            {
                posicionJugadorX -= velocidadJugador;
                jugador.Image = Properties.Resources.player_walk1;
                Bitmap copia = new Bitmap(Properties.Resources.player_walk1);
                copia.RotateFlip(System.Drawing.RotateFlipType.RotateNoneFlipX);
                jugador.Image = copia;
            }
            if (moverDerecha)
            {
                posicionJugadorX += velocidadJugador;
                jugador.Image = Properties.Resources.player_walk2;
            }

            //Limitar bordes

            posicionJugadorX = Math.Max(Math.Min(posicionJugadorX, WIDTH_FORMULARIO - jugador.Width), 0);
            posicionJugadorY = Math.Max(Math.Min(posicionJugadorY, HEIGHT_FORMULARIO - jugador.Height), 0);
            jugador.Location = new System.Drawing.Point((int)posicionJugadorX, (int)posicionJugadorY);

            //Actualizar posición de la cámara para seguir al jugador
            // ── Cámara scroll ──
            float limite = HEIGHT_FORMULARIO * 0.42f;
            if (posicionJugadorY < limite)
            {
                float delta = limite - posicionJugadorY;
                posicionJugadorY = limite;
                posicionCamaraY += delta;
                puntaje += (int)(delta * 0.25f);
                MostrarPuntaje();

                // Mover vehículos con el mundo
                for (int i = 0; i < vehiculos.Count; i++)
                {
                    vehiculos[i].Location = new Point(
                        vehiculos[i].Location.X,
                        (int)(carrilesPosY[i] - posicionCamaraY)
                    );
                }

                // Mover filas del fondo


                // Reciclar filas que salieron por abajo → subirlas arriba
                float minY = float.MaxValue;
                foreach (var f in filas) if (f.y < minY) minY = f.y;

                for (int i = 0; i < filas.Count; i++)
                {
                    if (filas[i].y > HEIGHT_FORMULARIO + CARRIL_ALTURA)
                    {
                        filas[i] = (minY - CARRIL_ALTURA, filas[i].esCarretera);
                        minY = filas[i].y;
                    }
                }

                if (posicionCamaraY > HEIGHT_FORMULARIO * nivel * 0.85f)
                    PasarNivel();
            }

            jugador.Location = new Point((int)posicionJugadorX, (int)posicionJugadorY);
            jugador.BringToFront();
        }

        public void MovimientoTeclado(object sender, KeyEventArgs e)
        {
            if (!juegoActivo) return;

            if (e.KeyCode == Keys.W) moverArriba = true;
            if (e.KeyCode == Keys.S) moverAbajo = true;
            if (e.KeyCode == Keys.A) moverIzquierda = true;
            if (e.KeyCode == Keys.D) moverDerecha = true;

        }

        public void MoverVehiculos()
        {
            if (!juegoActivo) return;

            for (int i = 0; i < vehiculos.Count; i++)
            {
                // mover horizontalmente
                int nx = vehiculos[i].Location.X + (int)(velocidades[i] * direcciones[i]);

                if (direcciones[i] == 1 && nx > WIDTH_FORMULARIO)
                    nx = -VEHICLE_W;

                if (direcciones[i] == -1 && nx < -VEHICLE_W)
                    nx = WIDTH_FORMULARIO;
                
                // Y SIEMPRE basada en el carril
                int ny = (int)(carrilesPosY[i] + posicionCamaraY);

                vehiculos[i].Location = new Point(nx, ny);
            }
        }

        public void VerificarColision()
        {
            //Si el picture box del vehiculo colisiona con el picture box del jugador, perder el juego
            if (!juegoActivo) return;

            for (int i = 0; i < vehiculos.Count; i++)
            {
                if (jugador.Bounds.IntersectsWith(vehiculos[i].Bounds))
                {
                    PerderJuego("¡Has sido atropellado!");
                    juegoTimer.Stop();
                    break;
                }
            }
        }

        public void ReiniciarJuego()
        {
            posicionJugadorX = 200f;
            posicionJugadorY = 600f;
            puntaje = 0; nivel = 1; nivelDificultad = 1;
            velocidadBase = 2.2f;
            moverArriba = moverAbajo = moverIzquierda = moverDerecha = false;
            posicionCamaraY = 0f;

            IniciarFilas();       // 
            IniciarVehiculos();   //
            jugador.Image = Properties.Resources.player_back;
            jugador.Location = new Point((int)posicionJugadorX, (int)posicionJugadorY);
            juegoActivo = true;
            juegoTimer.Start();
            jugador.BringToFront();
            this.Focus();
            this.Invalidate();
        }

        public void PerderJuego(string mensaje)
        {
            juegoActivo = false;
            MessageBox.Show(mensaje, "Game Over", MessageBoxButtons.OK, MessageBoxIcon.Error);
            ReiniciarJuego();
        }

        public void PasarNivel()
        {
            juegoActivo = false;
            juegoTimer.Stop();
            moverArriba = moverAbajo = moverIzquierda = moverDerecha = false;

            puntaje += 200 * nivel;
            nivel++;
            nivelDificultad++;
            velocidadBase += 0.35f;
            posicionCamaraY = 0f;
            MostrarPuntaje();

            MostrarDialogo($"🎉  NIVEL {nivel}",
                $"¡Superaste el nivel {nivel - 1}!\n+{200 * (nivel - 1)} pts bonus",
                esGameOver: false);
        }


        public void MostrarDialogo(string titulo, string mensaje, bool esGameOver)
        {
            string botonTexto = esGameOver ? "Reintentar" : "Siguiente Nivel";
            DialogResult result = MessageBox.Show(mensaje, titulo, MessageBoxButtons.OK, MessageBoxIcon.Information);
            if (result == DialogResult.OK)
            {
                if (esGameOver)
                    ReiniciarJuego();
                else
                    IniciarJuego();
            }
        }

        public void GenerarNivel()
        {
        }

        public void MostrarPuntaje()
        {
        }
    }
}