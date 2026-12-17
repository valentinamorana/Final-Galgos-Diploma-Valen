using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;

namespace CarreraGalgos
{
    // Cliente del patrón: clona los galgos, crea un hilo por cada uno y maneja la carrera
    class Program
    {
        const int DistanciaMetros = 2000;
        const int CantidadGalgos = 10;

        static CatalogoGalgos _catalogo = new CatalogoGalgos();
        static Random _random = new Random();
        static List<GalgoPrototype> _participantes = new List<GalgoPrototype>();
        static List<Thread> _hilos = new List<Thread>();

        static ManualResetEventSlim _senalLargada = new ManualResetEventSlim(false);
        static Stopwatch _cronometro = new Stopwatch();
        static int _contadorLlegadas = 0;

        static bool TodosLlegaron
        {
            get { return _contadorLlegadas == CantidadGalgos; }
        }

        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            // Para que los decimales salgan con coma
            CultureInfo.CurrentCulture = new CultureInfo("es-AR", false);

            PrepararParticipantes();

            Console.Clear();
            Console.CursorVisible = false;
            Console.WriteLine("CARRERA DE GALGOS (" + DistanciaMetros + " m)");
            Console.WriteLine();
            int filaInicial = Console.CursorTop;

            Largar();

            // Solo el hilo principal escribe en la consola: redibuja las barras cada 100 ms
            while (!TodosLlegaron)
            {
                DibujarCarrera(filaInicial);
                Thread.Sleep(100);
            }

            EsperarFin();
            DibujarCarrera(filaInicial);

            Console.SetCursorPosition(0, filaInicial + _participantes.Count + 1);
            Console.CursorVisible = true;

            // Descarta las teclas apretadas durante la carrera
            while (Console.KeyAvailable)
            {
                Console.ReadKey(true);
            }

            string opcion = "";
            while (opcion != "S" && opcion != "F")
            {
                Console.Write("Ver resultados (S) / Finalizar simulación (F): ");
                opcion = Console.ReadLine().Trim().ToUpper();
            }

            if (opcion == "F")
            {
                return;
            }

            MostrarResultados(ObtenerResultados());

            Console.WriteLine();
            Console.Write("Presione Enter para salir...");
            Console.ReadLine();
        }

        // Clona 10 galgos distintos, crea un hilo por clon y le sortea una prioridad
        static void PrepararParticipantes()
        {
            ThreadPriority[] prioridades =
            {
                ThreadPriority.Lowest,
                ThreadPriority.BelowNormal,
                ThreadPriority.Normal,
                ThreadPriority.AboveNormal,
                ThreadPriority.Highest
            };

            // Se mezcla el catálogo y se toman los primeros 10, así no se repiten
            List<GalgoPrototype> elegidos = _catalogo.Prototipos.OrderBy(g => _random.Next()).Take(CantidadGalgos).ToList();

            foreach (GalgoPrototype prototipo in elegidos)
            {
                GalgoPrototype galgo = prototipo.Clonar();

                // Cada hilo tiene su propio Random para que no avancen todos igual
                Random randomHilo = new Random(_random.Next());
                Thread hilo = new Thread(() => CorrerGalgo(galgo, randomHilo));

                galgo.Prioridad = prioridades[_random.Next(prioridades.Length)];
                hilo.Priority = galgo.Prioridad;

                _participantes.Add(galgo);
                _hilos.Add(hilo);
            }
        }

        // Arranca los hilos, que quedan esperando la señal, y después da la largada
        static void Largar()
        {
            foreach (Thread hilo in _hilos)
            {
                hilo.Start();
            }

            _cronometro.Start();
            _senalLargada.Set();
        }

        // Lo que hace cada hilo: espera la largada, corre hasta la meta y registra su llegada
        static void CorrerGalgo(GalgoPrototype galgo, Random random)
        {
            _senalLargada.Wait();

            while (galgo.MetrosRecorridos < DistanciaMetros)
            {
                Thread.Sleep(100);
                galgo.Avanzar(random.Next(10, 31), DistanciaMetros);
            }

            galgo.Tiempo = _cronometro.Elapsed;

            // Interlocked para que dos galgos que llegan juntos no tengan el mismo número
            galgo.PosicionLlegada = Interlocked.Increment(ref _contadorLlegadas);
        }

        static void EsperarFin()
        {
            foreach (Thread hilo in _hilos)
            {
                hilo.Join();
            }
        }

        static List<GalgoPrototype> ObtenerResultados()
        {
            return _participantes.OrderBy(g => g.PosicionLlegada).ToList();
        }

        // Dibuja una línea por galgo: los metros mientras corre y el puesto cuando llega
        static void DibujarCarrera(int filaInicial)
        {
            for (int i = 0; i < _participantes.Count; i++)
            {
                GalgoPrototype galgo = _participantes[i];
                int puesto = galgo.PosicionLlegada;
                int metros = galgo.MetrosRecorridos;
                int lleno = metros * 20 / DistanciaMetros;
                string barra = new string('#', lleno) + new string('-', 20 - lleno);

                string linea = "[" + barra + "] " + metros + " m - " + galgo.Nombre + " (" + galgo.Ranking + ")";
                if (puesto > 0)
                {
                    linea = "[" + barra + "] -> " + puesto + "º - " + galgo.Nombre + " (" + galgo.Ranking + ")";
                }

                // Los espacios del final borran lo que quede de la línea anterior
                Console.SetCursorPosition(0, filaInicial + i);
                Console.Write(linea + "          ");
            }
        }

        static void MostrarResultados(List<GalgoPrototype> resultados)
        {
            Console.WriteLine();
            Console.WriteLine("RESULTADOS (ordenados por posición de llegada)");
            Console.WriteLine("----------------------------------------------");

            foreach (GalgoPrototype galgo in resultados)
            {
                double segundos = galgo.Tiempo.TotalSeconds;
                double velocidad = DistanciaMetros / segundos;

                Console.WriteLine(galgo.PosicionLlegada + "º " + galgo.Nombre + " | Ranking inicial: " + galgo.Ranking
                    + " | Prioridad: " + galgo.Prioridad + " | Tiempo total: " + segundos.ToString("F3")
                    + " s | Velocidad promedio: " + velocidad.ToString("F2") + " m/s");
            }
        }
    }
}

// El análisis está en AnalisisFinal.cs
