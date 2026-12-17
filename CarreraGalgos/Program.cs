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

/*
ANÁLISIS

1) APLICACIÓN DEL PATRÓN PROTOTYPE E INDEPENDENCIA DEL ESTADO DE CADA CLON

- Se siguió la estructura del ejemplo de cátedra:
    AutoPrototype  -> GalgoPrototype          (clase abstracta con los campos protected,
                                               las propiedades y el método abstracto Clonar())
    FiatPrototype  -> GalgoCarreraPrototype   (implementa Clonar() con
                                               (GalgoCarreraPrototype)this.MemberwiseClone())
    Cliente        -> Program                 (el cliente del patrón es Program, como en el
                                               ejemplo de la cátedra)
- CatalogoGalgos funciona como registro de prototipos: tiene los 20 galgos del enunciado
  ya cargados. Program.PrepararParticipantes() mezcla el catálogo, toma los primeros 10
  y llama a Clonar() sobre cada uno: un clon por galgo, sin repetidos.
- Diferencia con el ejemplo: en el ejemplo el prototipo está vacío y
  al clon se le cargan modelo y color después de clonar. Acá el clon debe CONSERVAR nombre,
  peso y ranking, así que los prototipos vienen cargados y el clon no se modifica después,
  salvo su estado de carrera. También se agregaron getters, que el ejemplo no tiene.
- MemberwiseClone hace una copia superficial: crea un objeto nuevo y copia campo por campo.
  Alcanza porque todos los campos son tipos por valor (int, double, TimeSpan, ThreadPriority)
  o string, que es inmutable. Por eso cada clon tiene su propia copia de _metrosRecorridos,
  _tiempo, _prioridad y _posicionLlegada: cuando un galgo avanza, cambia solo su objeto,
  no el prototipo ni los otros clones.
- Con una clonación profunda el resultado sería el mismo: todos los campos son tipos valor o
  string (inmutable), así que no hay objetos compartidos que copiar. Solo cambiaría si el
  galgo tuviera un objeto modificable, como una List.
- El clon arranca con 0 metros porque los prototipos del catálogo nunca corren: su estado
  de carrera queda siempre en cero y eso es lo que se copia.
- Si hubiera un campo por referencia (por ejemplo una List<int> con los parciales, o el
  propio Thread), la copia superficial copiaría solo la referencia: prototipo y clones
  apuntarían al MISMO objeto y un galgo modificaría los datos de otro. En ese caso habría
  que hacer copia profunda (crear una lista nueva dentro de Clonar()).
- Por eso el Thread no está dentro del prototipo: se crea en Program después de clonar,
  uno por clon. Además un Thread no se puede clonar ni volver a iniciar.

2) COORDINACIÓN DE LA LARGADA, DEL PROGRESO EN CONSOLA Y DE LAS LLEGADAS

- Largada: se usa un ManualResetEventSlim (_senalLargada) que empieza cerrado. Largar()
  hace Start() de los 10 hilos; cada uno ejecuta CorrerGalgo y queda bloqueado en Wait().
  Después se inicia un Stopwatch común y se hace Set(): la señal se abre y libera a los
  10 a la vez. Todos los tiempos se miden con ese mismo cronómetro.
- Carrera: todos los galgos usan la misma regla: en cada paso suman
  entre 10 y 30 metros al azar y duermen 100 ms. El peso y el ranking no influyen, para
  que la única diferencia entre hilos sea la prioridad. Cada hilo tiene su propio Random
  con semilla distinta. El contador de metros nunca pasa de 2000 (Math.Min).
- Llegada: al llegar a 2000 m el galgo guarda _cronometro.Elapsed como su tiempo y toma su
  número con Interlocked.Increment sobre un contador compartido. Es atómico: si dos galgos
  llegan al mismo tiempo, uno recibe 3 y el otro 4, nunca los dos el mismo número.
  Por eso en la tabla puede haber dos galgos con el mismo tiempo y distinto puesto:
  terminaron en el mismo paso de 100 ms y el orden lo da quién ejecutó primero
  Interlocked.Increment.
- Consola: los hilos de los galgos NO escriben en pantalla (si lo hicieran, se mezclarían
  las posiciones del cursor). Solo actualizan su estado. El hilo principal
  redibuja las 10 líneas cada 100 ms con SetCursorPosition, sobrescribiendo sin Clear() para
  que no parpadee. Cuando un galgo tiene posición de llegada, se muestra al final de su barra
  y queda visible mientras los demás siguen.
- Fin: cuando el contador llega a 10 se hace Join() de todos los hilos (asegura que todos
  terminaron y guardaron tiempo y posición) y un último redibujado. Recién ahí se muestra
  la pausa "Ver resultados (S) / Finalizar simulación (F)".

3) COMPARACIÓN RANKING INICIAL / PRIORIDAD SORTEADA / POSICIÓN DE LLEGADA
   (resultados reales de 5 ejecuciones, copiados de la tabla final)

   Corrida 1                                  Corrida 2
   Lleg. | Galgo      | Rank | Prioridad      Lleg. | Galgo      | Rank | Prioridad
     1   | Brisa      |    8 | Lowest           1   | Rayo       |   10 | Highest
     2   | Huracán    |    5 | Normal           2   | Vértigo    |   12 | Highest
     3   | Meteoro    |   20 | Lowest           3   | Huracán    |    5 | BelowNormal
     4   | Relámpago  |    1 | Normal           4   | Tormenta   |   14 | Highest
     5   | Fénix      |   15 | AboveNormal      5   | Vendaval   |    3 | BelowNormal
     6   | Rayo       |   10 | BelowNormal      6   | Duna       |   19 | Lowest
     7   | Vendaval   |    3 | AboveNormal      7   | Centella   |    2 | AboveNormal
     8   | Niebla     |   16 | Highest          8   | Zafiro     |   17 | Normal
     9   | Flecha     |    4 | AboveNormal      9   | Niebla     |   16 | Lowest
    10   | Aurora     |   11 | BelowNormal     10   | Sombra     |    6 | Lowest

   Corrida 3                                  Corrida 4
   Lleg. | Galgo      | Rank | Prioridad      Lleg. | Galgo      | Rank | Prioridad
     1   | Relámpago  |    1 | Normal           1   | Sombra     |    6 | Normal
     2   | Cometa     |    9 | Normal           2   | Fénix      |   15 | BelowNormal
     3   | Eclipse    |   13 | Highest          3   | Trueno     |    7 | Highest
     4   | Tormenta   |   14 | Lowest           4   | Centella   |    2 | Lowest
     5   | Sombra     |    6 | Lowest           5   | Vértigo    |   12 | BelowNormal
     6   | Brisa      |    8 | AboveNormal      6   | Zafiro     |   17 | Highest
     7   | Huracán    |    5 | Normal           7   | Rayo       |   10 | Highest
     8   | Centella   |    2 | Highest          8   | Aurora     |   11 | Lowest
     9   | Zafiro     |   17 | AboveNormal      9   | Ícaro      |   18 | Normal
    10   | Fénix      |   15 | Lowest          10   | Relámpago  |    1 | BelowNormal

   Corrida 5
   Lleg. | Galgo      | Rank | Prioridad
     1   | Vendaval   |    3 | Lowest
     2   | Fénix      |   15 | Normal
     3   | Relámpago  |    1 | AboveNormal
     4   | Rayo       |   10 | BelowNormal
     5   | Ícaro      |   18 | Highest
     6   | Sombra     |    6 | Highest
     7   | Trueno     |    7 | Normal
     8   | Huracán    |    5 | BelowNormal
     9   | Zafiro     |   17 | BelowNormal
    10   | Meteoro    |   20 | Highest

   Resumen de las 5 corridas (50 participaciones)
   Prioridad      | Cantidad de galgos | Posición de llegada promedio
   Highest        | 12                 | 5,25
   AboveNormal    | 7                  | 6,57
   Normal         | 10                 | 4,30
   BelowNormal    | 10                 | 6,20
   Lowest         | 11                 | 5,55

   Ranking inicial vs. llegada: como el ranking y el peso no afectan la velocidad, no se
   espera relación entre el ranking y la posición de llegada.
   Observado: los galgos del ranking 1 a 10 llegaron en promedio en el puesto 4,93 y los
   del 11 al 20 en el 6,23, y los 5 ganadores estaban entre los 10 primeros del ranking.
   Pero Relámpago (ranking 1) ganó una corrida y salió último en otra. Como el ranking no
   interviene en el avance, la diferencia se explica por el azar.

4) ¿LOS DE MAYOR PRIORIDAD TENDIERON A LLEGAR ANTES? LÍMITES DE LA OBSERVACIÓN

   Observado en las 5 corridas: no hubo una tendencia clara. El mejor promedio de llegada
   fue el de Normal (4,30), seguido por Highest (5,25) y Lowest (5,55), y el peor fue el
   de AboveNormal (6,57). Dos corridas las ganó un Lowest, dos un Normal y una sola un
   Highest.

   Límites para interpretar el efecto de Thread.Priority:
   - La prioridad es solo una sugerencia al planificador (scheduler) del sistema operativo.
     Decide qué hilo usa la CPU cuando hay varios listos para ejecutarse y compiten por ella.
     No garantiza un orden de llegada ni que un hilo corra más rápido.
   - En esta simulación los hilos pasan casi todo el tiempo dormidos en Thread.Sleep(100)
     y trabajan apenas microsegundos por paso. Con una PC de varios núcleos hay CPU de sobra
     para los 10, así que casi nunca compiten y la prioridad casi no tiene ocasión de actuar.
   - Lo que define al ganador es la suma de los metros aleatorios (10 a 30 por paso): ese
     azar pesa mucho más que cualquier diferencia de planificación.
   - Windows aplica un aumento dinámico de prioridad (priority boost), por ejemplo a un hilo
     que se despierta de una espera, lo que achica la diferencia entre niveles.
   - Como la prioridad se sortea con repetición, varios galgos pueden tener el mismo nivel:
     entre ellos la prioridad no puede explicar ninguna diferencia, y puede haber corridas
     sin ningún Highest o sin ningún Lowest.
   - Otros procesos de la PC (antivirus, navegador, el propio Visual Studio) generan ruido
     y cambian los resultados de una ejecución a otra.
   - 5 corridas de 10 galgos es una muestra muy chica: cualquier tendencia que aparezca
     puede ser casualidad y no alcanza para sacar una conclusión general.
   Conclusión: si los de mayor prioridad llegaron antes, no se puede afirmar que fue por la
   prioridad. El efecto de Thread.Priority solo se notaría con hilos que usan la CPU todo
   el tiempo y con más hilos que núcleos disponibles.
*/
