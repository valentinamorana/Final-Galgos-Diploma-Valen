using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;

namespace CarreraGalgos
{
    // Elige y clona los galgos, crea un hilo por cada uno y controla la largada y las llegadas
    public class Carrera
    {
        public const int DistanciaMetros = 2000;
        public const int CantidadGalgos = 10;

        private CatalogoGalgos _catalogo;
        private Random _random = new Random();
        private List<GalgoPrototype> _participantes = new List<GalgoPrototype>();
        private List<Thread> _hilos = new List<Thread>();

        private ManualResetEventSlim _senalLargada = new ManualResetEventSlim(false);
        private Stopwatch _cronometro = new Stopwatch();
        private int _contadorLlegadas = 0;

        public Carrera(CatalogoGalgos catalogo)
        {
            _catalogo = catalogo;
        }

        public List<GalgoPrototype> Participantes
        {
            get { return _participantes; }
        }

        public bool TodosLlegaron
        {
            get { return _contadorLlegadas == CantidadGalgos; }
        }

        // Clona 10 galgos distintos, crea un hilo por clon y le sortea una prioridad
        public void PrepararParticipantes()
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
        public void Largar()
        {
            foreach (Thread hilo in _hilos)
            {
                hilo.Start();
            }

            _cronometro.Start();
            _senalLargada.Set();
        }

        public void EsperarFin()
        {
            foreach (Thread hilo in _hilos)
            {
                hilo.Join();
            }
        }

        public List<GalgoPrototype> ObtenerResultados()
        {
            return _participantes.OrderBy(g => g.PosicionLlegada).ToList();
        }

        // Lo que hace cada hilo: espera la largada, corre hasta la meta y registra su llegada
        private void CorrerGalgo(GalgoPrototype galgo, Random random)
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
    }
}
