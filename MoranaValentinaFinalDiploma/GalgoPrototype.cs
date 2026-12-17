using System;
using System.Threading;

namespace MoranaValentinaFinalDiploma
{
    // Prototipo abstracto: tiene los datos del galgo y su estado durante la carrera
    public abstract class GalgoPrototype
    {
        protected string _nombre;
        protected double _peso;
        protected int _ranking;

        // Estado de la carrera, cada clon tiene el suyo
        protected int _metrosRecorridos;
        protected ThreadPriority _prioridad;
        protected TimeSpan _tiempo;
        protected int _posicionLlegada;

        public string Nombre { get => _nombre; set => _nombre = value; }
        public double Peso { get => _peso; set => _peso = value; }
        public int Ranking { get => _ranking; set => _ranking = value; }
        public int MetrosRecorridos { get => _metrosRecorridos; }
        public ThreadPriority Prioridad { get => _prioridad; set => _prioridad = value; }
        public TimeSpan Tiempo { get => _tiempo; set => _tiempo = value; }
        public int PosicionLlegada { get => _posicionLlegada; set => _posicionLlegada = value; }

        public abstract GalgoPrototype Clonar();

        public abstract void Avanzar(int metros, int meta);
    }
}
