using System;
using System.Threading;

namespace CarreraGalgos.Core
{
    /// <summary>
    /// Prototipo abstracto de un galgo (equivale a AutoPrototype del ejemplo de cátedra).
    /// Define los datos del galgo, su estado de carrera y la operación Clonar().
    /// </summary>
    /// <remarks>
    /// Diferencia con el ejemplo: además de setters se agregan getters, porque la
    /// carrera y la pantalla necesitan leer los datos del clon.
    /// </remarks>
    public abstract class GalgoPrototype
    {
        // ---------- Datos que el clon conserva del prototipo ----------
        protected string _nombre;
        protected double _peso;
        protected int _ranking;

        // ---------- Estado de carrera (propio de cada clon) ----------
        // _metrosRecorridos y _posicionLlegada son volatile porque los escribe el hilo
        // del galgo y los lee el hilo principal para dibujar: así siempre lee el valor actual.
        protected volatile int _metrosRecorridos;
        protected ThreadPriority _prioridad;
        protected TimeSpan _tiempo;
        protected volatile int _posicionLlegada;

        /// <summary>Nombre del galgo.</summary>
        public string Nombre { get => _nombre; set => _nombre = value; }

        /// <summary>Peso en kg.</summary>
        public double Peso { get => _peso; set => _peso = value; }

        /// <summary>Posición original en el ranking (1 = mejor clasificado).</summary>
        public int Ranking { get => _ranking; set => _ranking = value; }

        /// <summary>Metros recorridos (solo lectura: se modifica con Avanzar).</summary>
        public int MetrosRecorridos { get => _metrosRecorridos; }

        /// <summary>Prioridad sorteada para el hilo de este galgo.</summary>
        public ThreadPriority Prioridad { get => _prioridad; set => _prioridad = value; }

        /// <summary>Tiempo desde la señal de largada hasta llegar a la meta.</summary>
        public TimeSpan Tiempo { get => _tiempo; set => _tiempo = value; }

        /// <summary>Número de llegada (1 = primero). Vale 0 mientras no llegó.</summary>
        public int PosicionLlegada { get => _posicionLlegada; set => _posicionLlegada = value; }

        /// <summary>Indica si el galgo ya cruzó la meta.</summary>
        public bool Llego { get => _posicionLlegada > 0; }

        /// <summary>
        /// Operación del patrón Prototype: cada clase concreta devuelve una copia de sí misma.
        /// </summary>
        public abstract GalgoPrototype Clonar();

        /// <summary>
        /// Avanza la cantidad de metros indicada sin pasarse de la meta.
        /// </summary>
        public abstract void Avanzar(int metros, int meta);
    }
}
