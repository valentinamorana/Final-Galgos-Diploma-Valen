using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;

namespace CarreraGalgos
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            // Para que los decimales salgan con coma
            CultureInfo.CurrentCulture = new CultureInfo("es-AR", false);

            CatalogoGalgos catalogo = new CatalogoGalgos();
            Carrera carrera = new Carrera(catalogo);
            carrera.PrepararParticipantes();

            Console.Clear();
            Console.CursorVisible = false;
            Console.WriteLine("CARRERA DE GALGOS ({0} m)", Carrera.DistanciaMetros);
            Console.WriteLine();
            int filaInicial = Console.CursorTop;

            carrera.Largar();

            // Solo el hilo principal escribe en la consola: redibuja las barras cada 100 ms
            while (!carrera.TodosLlegaron)
            {
                DibujarCarrera(carrera, filaInicial);
                Thread.Sleep(100);
            }

            carrera.EsperarFin();
            DibujarCarrera(carrera, filaInicial);

            Console.SetCursorPosition(0, filaInicial + carrera.Participantes.Count + 1);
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

            MostrarResultados(carrera.ObtenerResultados());

            Console.WriteLine();
            Console.Write("Presione Enter para salir...");
            Console.ReadLine();
        }

        // Dibuja una línea por galgo con su nombre, ranking y barra de progreso
        static void DibujarCarrera(Carrera carrera, int filaInicial)
        {
            for (int i = 0; i < carrera.Participantes.Count; i++)
            {
                GalgoPrototype galgo = carrera.Participantes[i];
                int metros = galgo.MetrosRecorridos;
                int lleno = metros * 20 / Carrera.DistanciaMetros;
                string barra = new string('#', lleno) + new string('-', 20 - lleno);

                string nombre = galgo.Nombre + " (" + galgo.Ranking + ")";
                string linea = string.Format("{0,-16}[{1}] {2,5} m", nombre, barra, metros);
                if (galgo.PosicionLlegada > 0)
                {
                    linea += "  -> " + galgo.PosicionLlegada + "º";
                }

                Console.SetCursorPosition(0, filaInicial + i);
                Console.Write(linea.PadRight(70));
            }
        }

        // Tabla final, ordenada por posición de llegada
        static void MostrarResultados(List<GalgoPrototype> resultados)
        {
            string formato = "{0,-10}{1,-18}{2,-17}{3,-20}{4,-18}{5}";

            Console.WriteLine();
            Console.WriteLine("RESULTADOS");
            Console.WriteLine();
            Console.WriteLine(formato, "Posición", "Nombre del galgo", "Ranking inicial", "Prioridad asignada", "Tiempo total (s)", "Velocidad promedio (m/s)");
            Console.WriteLine(new string('-', 107));

            foreach (GalgoPrototype galgo in resultados)
            {
                double segundos = galgo.Tiempo.TotalSeconds;
                double velocidad = Carrera.DistanciaMetros / segundos;

                Console.WriteLine(formato, galgo.PosicionLlegada + "º", galgo.Nombre, galgo.Ranking, galgo.Prioridad,
                    segundos.ToString("F3"), velocidad.ToString("F2"));
            }
        }
    }
}

// El análisis está en AnalisisFinal.cs
