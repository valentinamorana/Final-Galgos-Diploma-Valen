using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;

namespace CarreraGalgos.Core
{
    /// <summary>
    /// Organiza la carrera: elige y clona los participantes, crea un hilo por clon,
    /// sortea prioridades, da la largada y registra tiempos y posiciones de llegada.
    /// </summary>
    public class Carrera
    {
        /// <summary>Distancia de la carrera en metros.</summary>
        public const int DistanciaMetros = 2000;

        /// <summary>Cantidad de galgos que corren.</summary>
        public const int CantidadParticipantes = 10;

        // Regla de avance, IGUAL para todos los galgos.
        // Decisión de diseño: el peso y el ranking NO afectan la velocidad, para que
        // la única diferencia entre hilos sea la prioridad sorteada y el análisis no quede contaminado.
        private const int MetrosMinimosPorPaso = 10;
        private const int MetrosMaximosPorPaso = 30;
        private const int PausaPorPasoMs = 100;

        private static readonly ThreadPriority[] NivelesDePrioridad =
        {
            ThreadPriority.Lowest,
            ThreadPriority.BelowNormal,
            ThreadPriority.Normal,
            ThreadPriority.AboveNormal,
            ThreadPriority.Highest
        };

        private readonly CatalogoGalgos _catalogo;
        private readonly Random _random = new Random();   // selección de galgos y sorteo de prioridades
        private readonly List<GalgoPrototype> _participantes = new List<GalgoPrototype>();
        private readonly List<Thread> _hilos = new List<Thread>();

        private readonly ManualResetEventSlim _senalLargada = new ManualResetEventSlim(false);
        private readonly Stopwatch _cronometro = new Stopwatch();
        private int _contadorLlegadas = 0;

        /// <summary>
        /// Crea una carrera que toma los galgos del catálogo indicado.
        /// </summary>
        public Carrera(CatalogoGalgos catalogo)
        {
            _catalogo = catalogo;
        }

        /// <summary>Clones que participan, en el orden en que se sortearon.</summary>
        public IReadOnlyList<GalgoPrototype> Participantes
        {
            get { return _participantes; }
        }

        /// <summary>Indica si los 10 galgos ya cruzaron la meta.</summary>
        public bool TodosLlegaron
        {
            get { return Volatile.Read(ref _contadorLlegadas) == _participantes.Count; }
        }

        /// <summary>
        /// Elige 10 galgos distintos al azar, clona cada uno (Prototype), crea un hilo
        /// por clon y le asigna una prioridad aleatoria e independiente.
        /// </summary>
        public void PrepararParticipantes()
        {
            // 1) Selección de 10 galgos DISTINTOS: se mezclan las posiciones del catálogo
            //    (Fisher-Yates) y se toman las 10 primeras.
            List<int> indices = Enumerable.Range(0, _catalogo.Prototipos.Count).ToList();
            for (int i = indices.Count - 1; i > 0; i--)
            {
                int j = _random.Next(i + 1);
                int aux = indices[i];
                indices[i] = indices[j];
                indices[j] = aux;
            }

            for (int i = 0; i < CantidadParticipantes; i++)
            {
                // 2) Clon del prototipo: conserva nombre, peso y ranking; arranca en 0 metros.
                GalgoPrototype galgo = _catalogo.Prototipos[indices[i]].Clonar();

                // 3) Un hilo por participante. El hilo NO forma parte del prototipo:
                //    se crea recién acá, uno para cada clon.
                //    Cada hilo tiene su propio Random con semilla distinta (sacada del Random
                //    principal) porque en .NET Framework varios "new Random()" seguidos
                //    toman la misma semilla del reloj y generan la misma secuencia.
                Random randomDelHilo = new Random(_random.Next());
                Thread hilo = new Thread(() => CorrerGalgo(galgo, randomDelHilo));
                hilo.Name = galgo.Nombre;

                // 4) Prioridad aleatoria e independiente; se puede repetir y el ranking no interviene.
                ThreadPriority prioridad = NivelesDePrioridad[_random.Next(NivelesDePrioridad.Length)];
                hilo.Priority = prioridad;
                galgo.Prioridad = prioridad;   // se guarda en el galgo para mostrarla en la tabla final

                _participantes.Add(galgo);
                _hilos.Add(hilo);
            }
        }

        /// <summary>
        /// Arranca los 10 hilos (quedan esperando la señal) y luego da la largada:
        /// pone en marcha el cronómetro común y libera a todos a la vez con Set().
        /// </summary>
        public void Largar()
        {
            foreach (Thread hilo in _hilos)
            {
                hilo.Start();
            }

            _cronometro.Start();
            _senalLargada.Set();
        }

        /// <summary>
        /// Espera con Join() a que terminen todos los hilos.
        /// </summary>
        public void EsperarFin()
        {
            foreach (Thread hilo in _hilos)
            {
                hilo.Join();
            }
        }

        /// <summary>
        /// Devuelve los participantes ordenados por posición de llegada (1 a 10).
        /// </summary>
        public List<GalgoPrototype> ObtenerResultados()
        {
            return _participantes.OrderBy(g => g.PosicionLlegada).ToList();
        }

        /// <summary>
        /// Trabajo de cada hilo: espera la largada, avanza hasta 2000 m,
        /// guarda su tiempo y toma su número de llegada. No escribe en la consola.
        /// </summary>
        private void CorrerGalgo(GalgoPrototype galgo, Random random)
        {
            _senalLargada.Wait();   // todos quedan bloqueados acá hasta el Set()

            while (true)
            {
                galgo.Avanzar(random.Next(MetrosMinimosPorPaso, MetrosMaximosPorPaso + 1), DistanciaMetros);
                if (galgo.MetrosRecorridos >= DistanciaMetros)
                {
                    break;
                }
                Thread.Sleep(PausaPorPasoMs);
            }

            galgo.Tiempo = _cronometro.Elapsed;
            // Interlocked.Increment suma y devuelve el valor en una sola operación atómica:
            // dos galgos que llegan juntos nunca reciben el mismo número.
            galgo.PosicionLlegada = Interlocked.Increment(ref _contadorLlegadas);
        }
    }
}
