using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using CarreraGalgos.Core;

namespace CarreraGalgos.UI
{
    /// <summary>
    /// Interfaz de consola: muestra la carrera en vivo, la pausa S/F y la tabla de resultados.
    /// </summary>
    internal class Program
    {
        private const int AnchoBarraMaximo = 40;
        private const int AnchoBarraMinimo = 10;
        // Caracteres de cada línea sin contar la barra: nombre, ranking, metros y "  Llegada: 10".
        private const int AnchoTextoFijo = 45;
        private const int AnchoDeseado = 100;   // columnas que se intentan tener al iniciar
        private const int AltoDeseado = 35;     // filas que se intentan tener al iniciar
        private const int RefrescoPantallaMs = 100;

        /// <summary>
        /// Punto de entrada: prepara la carrera, la muestra en vivo y ofrece ver los resultados.
        /// </summary>
        private static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;   // para que se vean los acentos (Relámpago, Ícaro...)

            CatalogoGalgos catalogo = new CatalogoGalgos();
            Carrera carrera = new Carrera(catalogo);
            carrera.PrepararParticipantes();   // clones + hilos + prioridades, antes de la largada

            AjustarTamanioConsola();
            Console.Clear();
            Console.CursorVisible = false;
            Console.WriteLine("CARRERA DE GALGOS - {0} metros", Carrera.DistanciaMetros);
            Console.WriteLine();
            int filaInicial = Console.CursorTop;

            carrera.Largar();

            // El hilo principal es el único que escribe en la consola:
            // redibuja todas las barras cada ~100 ms hasta que llegan los 10.
            while (!carrera.TodosLlegaron)
            {
                DibujarCarrera(carrera, filaInicial);
                Thread.Sleep(RefrescoPantallaMs);
            }

            carrera.EsperarFin();                // Join(): todos los hilos terminaron del todo
            DibujarCarrera(carrera, filaInicial); // último dibujo, con las 10 posiciones de llegada

            UbicarCursorDebajoDeLaCarrera(filaInicial, carrera.Participantes.Count);
            Console.CursorVisible = true;

            if (PedirOpcion() == "F")
            {
                return;   // Finalizar simulación
            }

            MostrarResultados(carrera.ObtenerResultados());

            Console.WriteLine();
            Console.Write("Presione Enter para salir...");
            Console.ReadLine();
        }

        /// <summary>
        /// Dibuja una línea por galgo (nombre, ranking original y barra de progreso),
        /// sobrescribiendo las líneas anteriores con SetCursorPosition para que no parpadee.
        /// Si el galgo ya llegó, muestra su número de llegada al final de la barra.
        /// </summary>
        /// <remarks>
        /// Si el usuario achica la ventana, SetCursorPosition fuera del búfer tira
        /// ArgumentOutOfRangeException. Para que la carrera no se caiga: la barra se acorta
        /// según el ancho disponible y, si las 10 líneas no entran en alto, se saltea ese
        /// dibujo (los hilos siguen corriendo y se vuelve a dibujar cuando la ventana alcanza).
        /// </remarks>
        private static void DibujarCarrera(Carrera carrera, int filaInicial)
        {
            IReadOnlyList<GalgoPrototype> galgos = carrera.Participantes;

            try
            {
                if (filaInicial + galgos.Count > Console.BufferHeight)
                {
                    return;   // no entran las 10 líneas: se saltea este dibujo
                }

                int anchoLinea = Console.BufferWidth - 1;   // la última columna no se usa, así no salta de línea
                int anchoBarra = Math.Max(AnchoBarraMinimo, Math.Min(AnchoBarraMaximo, anchoLinea - AnchoTextoFijo));

                for (int i = 0; i < galgos.Count; i++)
                {
                    GalgoPrototype galgo = galgos[i];
                    int metros = galgo.MetrosRecorridos;
                    int lleno = metros * anchoBarra / Carrera.DistanciaMetros;
                    string barra = new string('█', lleno) + new string('░', anchoBarra - lleno);
                    string llegada = galgo.Llego ? "  Llegada: " + galgo.PosicionLlegada : "";

                    string linea = string.Format("{0,-10} Ranking {1,2}  [{2}] {3,4} m{4}",
                        galgo.Nombre, galgo.Ranking, barra, metros, llegada);
                    if (linea.Length > anchoLinea)
                    {
                        linea = linea.Substring(0, anchoLinea);   // ventana muy angosta: se recorta
                    }

                    Console.SetCursorPosition(0, filaInicial + i);
                    Console.Write(linea.PadRight(anchoLinea));
                }
            }
            catch (ArgumentOutOfRangeException)
            {
                // La ventana cambió de tamaño justo mientras se dibujaba: se saltea este dibujo.
            }
            catch (IOException)
            {
                // La consola no respondió al consultar su tamaño: se saltea este dibujo.
            }
        }

        /// <summary>
        /// Intenta agrandar la ventana y el búfer de la consola para que entren la carrera y la tabla.
        /// Si la consola no lo permite (por ejemplo, Windows Terminal), se sigue con el tamaño actual.
        /// </summary>
        private static void AjustarTamanioConsola()
        {
            try
            {
                int ancho = Math.Min(AnchoDeseado, Console.LargestWindowWidth);
                int alto = Math.Min(AltoDeseado, Console.LargestWindowHeight);

                // Primero el búfer: la ventana nunca puede ser más grande que el búfer.
                if (Console.BufferWidth < ancho) Console.BufferWidth = ancho;
                if (Console.BufferHeight < alto) Console.BufferHeight = alto;
                if (Console.WindowWidth < ancho) Console.WindowWidth = ancho;
                if (Console.WindowHeight < alto) Console.WindowHeight = alto;
            }
            catch (ArgumentOutOfRangeException)
            {
                // Tamaño no permitido en esta pantalla: se deja como está.
            }
            catch (IOException)
            {
                // La consola no permite cambiar el tamaño: se deja como está.
            }
        }

        /// <summary>
        /// Deja el cursor debajo de las barras para escribir la pausa S/F,
        /// sin pasarse del búfer si la ventana quedó chica.
        /// </summary>
        private static void UbicarCursorDebajoDeLaCarrera(int filaInicial, int cantidadGalgos)
        {
            try
            {
                int fila = Math.Min(filaInicial + cantidadGalgos + 1, Console.BufferHeight - 1);
                Console.SetCursorPosition(0, fila);
            }
            catch (ArgumentOutOfRangeException)
            {
                Console.WriteLine();   // si falla, simplemente se sigue en la línea siguiente
            }
            catch (IOException)
            {
                Console.WriteLine();
            }
        }

        /// <summary>
        /// Pausa de continuidad: pide S (ver resultados) o F (finalizar) hasta recibir una opción válida.
        /// </summary>
        private static string PedirOpcion()
        {
            while (true)
            {
                Console.Write("Ver resultados (S) / Finalizar simulación (F): ");
                string entrada = Console.ReadLine();
                if (entrada == null)
                {
                    return "F";
                }

                entrada = entrada.Trim().ToUpperInvariant();
                if (entrada == "S" || entrada == "F")
                {
                    return entrada;
                }

                Console.WriteLine("Opción inválida. Ingrese S o F.");
            }
        }

        /// <summary>
        /// Muestra la tabla final ordenada por posición de llegada (1 a 10).
        /// Velocidad promedio = 2000 m / tiempo total en segundos.
        /// </summary>
        private static void MostrarResultados(List<GalgoPrototype> resultados)
        {
            const string formato = "{0,-10}{1,-12}{2,-10}{3,-14}{4,11}{5,17}";

            Console.WriteLine();
            Console.WriteLine("RESULTADOS FINALES");
            Console.WriteLine();
            Console.WriteLine(formato, "Posición", "Nombre", "Ranking", "Prioridad", "Tiempo", "Velocidad");
            Console.WriteLine(formato, "de llegada", "del Galgo", "inicial", "asignada", "total (s)", "promedio (m/s)");
            Console.WriteLine(new string('-', 74));

            foreach (GalgoPrototype galgo in resultados)
            {
                double segundos = galgo.Tiempo.TotalSeconds;
                double velocidad = Carrera.DistanciaMetros / segundos;

                Console.WriteLine(formato,
                    galgo.PosicionLlegada,
                    galgo.Nombre,
                    galgo.Ranking,
                    galgo.Prioridad,
                    segundos.ToString("F2"),
                    velocidad.ToString("F2"));
            }
        }
    }
}

/*
=====================================================================================
ANÁLISIS
=====================================================================================

1) APLICACIÓN DEL PATRÓN PROTOTYPE E INDEPENDENCIA DEL ESTADO DE CADA CLON

- Se siguió la estructura del ejemplo de cátedra:
    AutoPrototype  -> GalgoPrototype          (clase abstracta con los campos protected,
                                               las propiedades y el método abstracto Clonar())
    FiatPrototype  -> GalgoCarreraPrototype   (implementa Clonar() con
                                               (GalgoCarreraPrototype)this.MemberwiseClone())
    Cliente        -> Carrera / Program
- CatalogoGalgos funciona como registro de prototipos: tiene los 20 galgos del enunciado
  ya cargados. Carrera.PrepararParticipantes() mezcla las posiciones del catálogo, toma
  10 distintas y llama a Clonar() sobre cada prototipo: un clon por galgo, sin repetidos.
- Diferencia con el ejemplo (manda la consigna): en el ejemplo el prototipo está vacío y
  al clon se le cargan modelo y color después de clonar. Acá el clon debe CONSERVAR nombre,
  peso y ranking, así que los prototipos vienen cargados y el clon no se modifica después,
  salvo su estado de carrera. También se agregaron getters, que el ejemplo no tiene.
- MemberwiseClone hace una copia superficial: crea un objeto nuevo y copia campo por campo.
  Alcanza porque todos los campos son tipos por valor (int, double, TimeSpan, ThreadPriority)
  o string, que es inmutable. Por eso cada clon tiene su propia copia de _metrosRecorridos,
  _tiempo, _prioridad y _posicionLlegada: cuando un galgo avanza, cambia solo su objeto,
  no el prototipo ni los otros clones.
- El clon arranca con 0 metros porque los prototipos del catálogo nunca corren: su estado
  de carrera queda siempre en cero y eso es lo que se copia.
- Si hubiera un campo por referencia (por ejemplo una List<int> con los parciales, o el
  propio Thread), la copia superficial copiaría solo la referencia: prototipo y clones
  apuntarían al MISMO objeto y un galgo modificaría los datos de otro. En ese caso habría
  que hacer copia profunda (crear una lista nueva dentro de Clonar()).
- Por eso el Thread no está dentro del prototipo: se crea en Carrera después de clonar,
  uno por clon. Además un Thread no se puede clonar ni volver a iniciar.

2) COORDINACIÓN DE LA LARGADA, DEL PROGRESO EN CONSOLA Y DE LAS LLEGADAS

- Largada: se usa un ManualResetEventSlim (_senalLargada) que empieza cerrado. Largar()
  hace Start() de los 10 hilos; cada uno ejecuta CorrerGalgo y queda bloqueado en Wait().
  Después se inicia un Stopwatch común y se hace Set(): la señal se abre y libera a los
  10 a la vez. Todos los tiempos se miden con ese mismo cronómetro.
- Carrera: todos los galgos usan la misma regla (decisión de diseño): en cada paso suman
  entre 10 y 30 metros al azar y duermen 100 ms. El peso y el ranking no influyen, para
  que la única diferencia entre hilos sea la prioridad. Cada hilo tiene su propio Random
  con semilla distinta. El contador de metros nunca pasa de 2000 (Math.Min).
- Llegada: al llegar a 2000 m el galgo guarda _cronometro.Elapsed como su tiempo y toma su
  número con Interlocked.Increment sobre un contador compartido. Es atómico: si dos galgos
  llegan al mismo tiempo, uno recibe 3 y el otro 4, nunca los dos el mismo número.
- Consola: los hilos de los galgos NO escriben en pantalla (si lo hicieran, se mezclarían
  las posiciones del cursor). Solo actualizan su estado (campos volatile). El hilo principal
  redibuja las 10 líneas cada 100 ms con SetCursorPosition, sobrescribiendo sin Clear() para
  que no parpadee. Cuando un galgo tiene posición de llegada, se muestra al final de su barra
  y queda visible mientras los demás siguen.
- Fin: cuando el contador llega a 10 se hace Join() de todos los hilos (asegura que todos
  terminaron y guardaron tiempo y posición) y un último redibujado. Recién ahí se muestra
  la pausa "Ver resultados (S) / Finalizar simulación (F)".

3) COMPARACIÓN RANKING INICIAL / PRIORIDAD SORTEADA / POSICIÓN DE LLEGADA
   (completar con los resultados reales de 5 ejecuciones; copiar de la tabla final)

   Corrida 1                                  Corrida 2
   Lleg. | Galgo      | Rank | Prioridad      Lleg. | Galgo      | Rank | Prioridad
     1   |            |      |                  1   |            |      |
     2   |            |      |                  2   |            |      |
     3   |            |      |                  3   |            |      |
     4   |            |      |                  4   |            |      |
     5   |            |      |                  5   |            |      |
     6   |            |      |                  6   |            |      |
     7   |            |      |                  7   |            |      |
     8   |            |      |                  8   |            |      |
     9   |            |      |                  9   |            |      |
    10   |            |      |                 10   |            |      |

   Corrida 3                                  Corrida 4
   Lleg. | Galgo      | Rank | Prioridad      Lleg. | Galgo      | Rank | Prioridad
     1   |            |      |                  1   |            |      |
     2   |            |      |                  2   |            |      |
     3   |            |      |                  3   |            |      |
     4   |            |      |                  4   |            |      |
     5   |            |      |                  5   |            |      |
     6   |            |      |                  6   |            |      |
     7   |            |      |                  7   |            |      |
     8   |            |      |                  8   |            |      |
     9   |            |      |                  9   |            |      |
    10   |            |      |                 10   |            |      |

   Corrida 5
   Lleg. | Galgo      | Rank | Prioridad
     1   |            |      |
     2   |            |      |
     3   |            |      |
     4   |            |      |
     5   |            |      |
     6   |            |      |
     7   |            |      |
     8   |            |      |
     9   |            |      |
    10   |            |      |

   Resumen de las 5 corridas (50 participaciones)
   Prioridad      | Cantidad de galgos | Posición de llegada promedio
   Highest        |                    |
   AboveNormal    |                    |
   Normal         |                    |
   BelowNormal    |                    |
   Lowest         |                    |

   Ranking inicial vs. llegada: como el ranking y el peso no afectan la velocidad, no se
   espera relación entre el ranking y la posición de llegada. Observado: ________________
   ___________________________________________________________________________________

4) ¿LOS DE MAYOR PRIORIDAD TENDIERON A LLEGAR ANTES? LÍMITES DE LA OBSERVACIÓN

   Observado en las 5 corridas: _______________________________________________________
   ___________________________________________________________________________________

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
