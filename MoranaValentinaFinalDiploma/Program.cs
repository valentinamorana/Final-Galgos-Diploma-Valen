// Valentina Morana - Final Trabajo de Diploma (Prof. Leonel Jiménez Gamboa)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;

namespace MoranaValentinaFinalDiploma
{
    // Cliente del patrón: clona los galgos, crea un hilo por cada uno y maneja la carrera
    class Program
    {
        // Datos fijos de la carrera
        const int DistanciaMetros = 2000;
        const int CantidadGalgos = 10;

        // Señal de largada: empieza cerrada y Set() la abre para todos a la vez
        static ManualResetEvent _senalLargada = new ManualResetEvent(false);
        // Cronómetro común, así todos los tiempos se miden desde la misma largada
        static Stopwatch _cronometro = new Stopwatch();
        // Cuenta los galgos que llegaron y le da el puesto a cada uno
        static int _contadorLlegadas = 0;
        // Random principal: elige los galgos, sortea las prioridades y da las semillas de los hilos
        static Random _random = new Random();

        static void Main(string[] args)
        {
            // 1) Clonar 10 galgos distintos del catálogo
            List<GalgoPrototype> galgos = ClonarGalgos(new CatalogoGalgos());
            // 2) Sortear la prioridad de cada uno antes de largar
            SortearPrioridades(galgos);

            // Título y fila donde empieza la pista
            Console.Clear();
            Console.CursorVisible = false;
            Console.WriteLine("CARRERA DE GALGOS (" + DistanciaMetros + " m)");
            Console.WriteLine();
            int filaInicial = Console.CursorTop;

            // 3) Largar y mostrar la carrera hasta que lleguen todos
            Largar(galgos, filaInicial);

            // Deja el cursor debajo de la pista
            Console.SetCursorPosition(0, filaInicial + galgos.Count + 1);
            Console.CursorVisible = true;

            // Descarta las teclas apretadas durante la carrera
            while (Console.KeyAvailable)
            {
                Console.ReadKey(true);
            }

            // 4) Pausa: se repite hasta que escriba S o F
            string opcion = "";
            while (opcion != "S" && opcion != "F")
            {
                Console.Write("Seleccione una opción: Ver resultados (S) / Finalizar simulación (F): ");
                opcion = Console.ReadLine().Trim().ToUpper();
            }

            if (opcion == "F")
            {
                return;
            }

            // 5) Tabla final con los resultados
            MostrarResultados(galgos);

            Console.WriteLine();
            Console.Write("Presione Enter para salir...");
            Console.ReadLine();
        }

        // Mezcla el catálogo, toma 10 y clona cada uno, así no se repiten
        static List<GalgoPrototype> ClonarGalgos(CatalogoGalgos catalogo)
        {
            List<GalgoPrototype> elegidos = catalogo.Prototipos.OrderBy(g => _random.Next()).Take(CantidadGalgos).ToList();
            List<GalgoPrototype> galgos = new List<GalgoPrototype>();

            // Clonar() copia nombre, peso y ranking, y el prototipo queda igual
            foreach (GalgoPrototype prototipo in elegidos)
            {
                galgos.Add(prototipo.Clonar());
            }

            return galgos;
        }

        // Le asigna a cada galgo una de las 5 prioridades al azar (se pueden repetir)
        static void SortearPrioridades(List<GalgoPrototype> galgos)
        {
            ThreadPriority[] prioridades =
            {
                ThreadPriority.Lowest,
                ThreadPriority.BelowNormal,
                ThreadPriority.Normal,
                ThreadPriority.AboveNormal,
                ThreadPriority.Highest
            };

            foreach (GalgoPrototype galgo in galgos)
            {
                galgo.Prioridad = prioridades[_random.Next(prioridades.Length)];
            }
        }

        /// Crea un hilo por galgo, los arranca y da la largada.
        /// Mientras corren, el hilo principal es el único que escribe en la consola
        /// y redibuja las barras cada 100 ms hasta que llegan todos.
        static void Largar(List<GalgoPrototype> galgos, int filaInicial)
        {
            List<Thread> hilos = new List<Thread>();

            foreach (GalgoPrototype galgo in galgos)
            {
                // Cada hilo tiene su propio Random para que no avancen todos igual
                Random randomHilo = new Random(_random.Next());
                Thread hilo = new Thread(() => CorrerGalgo(galgo, randomHilo));
                // La prioridad sorteada se aplica al hilo
                hilo.Priority = galgo.Prioridad;
                hilos.Add(hilo);
            }

            // Los hilos arrancan y quedan esperando la señal
            foreach (Thread hilo in hilos)
            {
                hilo.Start();
            }

            // Arranca el cronómetro y abre la señal: salen todos juntos
            _cronometro.Start();
            _senalLargada.Set();

            // Solo el hilo principal escribe en la consola, cada 100 ms
            while (_contadorLlegadas < CantidadGalgos)
            {
                DibujarCarrera(galgos, filaInicial);
                Thread.Sleep(100);
            }

            // Join espera a que todos los hilos terminen de guardar su tiempo y su puesto
            foreach (Thread hilo in hilos)
            {
                hilo.Join();
            }

            // Último dibujo, con todos los puestos
            DibujarCarrera(galgos, filaInicial);
        }

        // Lo que hace cada hilo: espera la largada, corre hasta la meta y registra su llegada
        static void CorrerGalgo(GalgoPrototype galgo, Random random)
        {
            _senalLargada.WaitOne();

            // Cada 100 ms avanza entre 10 y 30 metros al azar
            while (galgo.MetrosRecorridos < DistanciaMetros)
            {
                Thread.Sleep(100);
                galgo.Avanzar(random.Next(10, 31), DistanciaMetros);
            }

            // Llegó: guarda el tiempo desde la largada
            galgo.Tiempo = _cronometro.Elapsed;

            // Interlocked para que dos galgos que llegan juntos no tengan el mismo número
            galgo.PosicionLlegada = Interlocked.Increment(ref _contadorLlegadas);
        }

        // Dibuja una línea por galgo: los metros mientras corre y el puesto cuando llega
        static void DibujarCarrera(List<GalgoPrototype> galgos, int filaInicial)
        {
            for (int i = 0; i < galgos.Count; i++)
            {
                GalgoPrototype galgo = galgos[i];
                int puesto = galgo.PosicionLlegada;
                int metros = galgo.MetrosRecorridos;
                // La barra tiene 20 lugares, uno cada 100 m
                int lleno = metros * 20 / DistanciaMetros;
                string barra = new string('#', lleno) + new string('-', 20 - lleno);

                string linea = "[" + barra + "] " + metros + " m - " + galgo.Nombre + " (" + galgo.Ranking + ")";
                // Si ya llegó, muestra el puesto en vez de los metros
                if (puesto > 0)
                {
                    linea = "[" + barra + "] -> " + puesto + "º - " + galgo.Nombre + " (" + galgo.Ranking + ")";
                }

                // Los espacios del final borran lo que quede de la línea anterior
                Console.SetCursorPosition(0, filaInicial + i);
                Console.Write(linea + "          ");
            }
        }

        // Tabla final: los 6 datos de la consigna, ordenados por puesto
        static void MostrarResultados(List<GalgoPrototype> galgos)
        {
            Console.WriteLine();
            Console.WriteLine("Ver resultados (ordenados por posición de llegada)");
            Console.WriteLine("----------------------------------------------");

            foreach (GalgoPrototype galgo in galgos.OrderBy(g => g.PosicionLlegada))
            {
                double segundos = galgo.Tiempo.TotalSeconds;
                // Velocidad promedio = distancia / tiempo
                double velocidad = DistanciaMetros / segundos;

                Console.WriteLine(galgo.PosicionLlegada + "º " + galgo.Nombre + " | Ranking inicial: " + galgo.Ranking
                    + " | Prioridad: " + galgo.Prioridad + " | Tiempo total: " + segundos.ToString("F3")
                    + " s | Velocidad promedio: " + velocidad.ToString("F2") + " m/s");
            }
        }
    }
}

/*
Análisis

1) Prototype y estado de cada clon

Seguí la misma estructura que el ejemplo de la cátedra. GalgoPrototype cumple el rol de
AutoPrototype: es la clase abstracta con los campos, las propiedades y el método Clonar().
GalgoCarreraPrototype cumple el rol de FiatPrototype e implementa Clonar() con
MemberwiseClone(). Program es el cliente, igual que en el ejemplo.

La diferencia es que en el ejemplo el prototipo está vacío y los datos se cargan después
de clonar. Acá la consigna pide que el clon conserve nombre, peso y ranking, así que los
20 prototipos de CatalogoGalgos ya vienen cargados. ClonarGalgos() mezcla el
catálogo, toma 10 y clona cada uno, así no se repite ninguno.

MemberwiseClone() hace una copia superficial. Alcanza porque todos los campos son tipos
valor o string, que no se puede modificar. Cada clon tiene sus propios metros, tiempo,
prioridad y posición, y cuando avanza no cambia el prototipo ni a los otros galgos. Con una
copia profunda el resultado sería el mismo. Solo haría falta si el galgo tuviera, por
ejemplo, una List, porque ahí el prototipo y el clon compartirían la misma lista.

Los clones arrancan en 0 metros porque los prototipos nunca corren. El Thread no está
dentro del galgo: lo crea Program después de clonar, uno por clon. Si estuviera adentro se
compartiría entre todos, y además un hilo no se puede volver a iniciar.

2) Largada, consola y llegadas

Largar() arranca los 10 hilos y cada uno queda esperando en _senalLargada.WaitOne(), un
ManualResetEvent que empieza cerrado. Después arranco el Stopwatch y hago Set(), así
salen todos juntos y el tiempo se mide desde el mismo momento.

Todos avanzan con la misma regla: cada 100 ms suman entre 10 y 30 metros al azar, con un
Random propio por hilo. El peso y el ranking no influyen, para que la única diferencia
entre los hilos sea la prioridad.

Los hilos no escriben en la consola, solo actualizan sus datos. El que dibuja es el hilo
principal, que cada 100 ms reescribe las 10 líneas con SetCursorPosition. Cuando un galgo
llega, guarda su tiempo y toma su puesto con Interlocked.Increment, para que dos galgos que
llegan juntos no queden con el mismo número. Por eso puede haber dos tiempos iguales con
distinto puesto: llegaron en el mismo paso de 100 ms. Cuando llegan todos hago Join() de
los hilos y recién ahí aparece la pausa S/F.

3) Ranking, prioridad y llegada en 5 corridas

Corrida 1: ganó Brisa (ranking 8, Lowest). El único Highest, Niebla, llegó 8º.
Corrida 2: ganó Rayo (ranking 10, Highest), y los otros dos Highest llegaron 2º y 4º.
Corrida 3: ganó Relámpago (ranking 1, Normal). Los Highest llegaron 3º y 8º.
Corrida 4: ganó Sombra (ranking 6, Normal). Relámpago, ranking 1, llegó último.
Corrida 5: ganó Vendaval (ranking 3, Lowest). Uno de los Highest llegó último.

Posición promedio por prioridad: Normal 4,30 (10 galgos), Highest 5,25 (12),
Lowest 5,55 (11), BelowNormal 6,20 (10) y AboveNormal 6,57 (7).

Los de ranking 1 a 10 llegaron en promedio en el puesto 4,93 y los de 11 a 20 en el 6,23,
y los 5 ganadores eran del top 10. Pero como el ranking no interviene en el avance, lo tomo
como casualidad: Relámpago ganó una corrida y salió último en otra.

4) ¿Llegaron antes los de mayor prioridad?

No. Dos corridas las ganó un Lowest, dos un Normal y solo una un Highest, y el mejor
promedio fue el de Normal. No se ve que la prioridad haya influido, por varias razones:
- Thread.Priority es solo una sugerencia para el sistema operativo. Decide quién usa la
  CPU cuando hay competencia, pero no garantiza que un hilo termine antes.
- Los hilos pasan casi todo el tiempo dormidos en el Sleep(100) y la PC tiene varios
  núcleos, así que casi nunca compiten.
- El azar de los metros pesa mucho más que la prioridad.
- Varios galgos pueden tener la misma prioridad, y 5 corridas es una muestra chica.
La prioridad se notaría con hilos que usen la CPU todo el tiempo y más hilos que núcleos.
*/
