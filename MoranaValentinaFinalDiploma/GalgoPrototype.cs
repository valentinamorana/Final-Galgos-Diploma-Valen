using System;
using System.Threading;

namespace MoranaValentinaFinalDiploma
{
    // Prototipo abstracto: tiene los datos del galgo y su estado durante la carrera
    public abstract class GalgoPrototype
    {
        // Datos del galgo, vienen cargados desde el catálogo
        protected string _nombre;
        protected double _peso;
        protected int _ranking;

        // Estado de la carrera, cada clon tiene el suyo
        protected int _metrosRecorridos;
        protected ThreadPriority _prioridad;
        protected TimeSpan _tiempo;
        protected int _posicionLlegada;

        // Propiedades para leer y cargar los datos desde afuera
        public string Nombre { get => _nombre; set => _nombre = value; }
        public double Peso { get => _peso; set => _peso = value; }
        public int Ranking { get => _ranking; set => _ranking = value; }
        // Solo get: los metros cambian únicamente con Avanzar()
        public int MetrosRecorridos { get => _metrosRecorridos; }
        public ThreadPriority Prioridad { get => _prioridad; set => _prioridad = value; }
        public TimeSpan Tiempo { get => _tiempo; set => _tiempo = value; }
        public int PosicionLlegada { get => _posicionLlegada; set => _posicionLlegada = value; }

        // Cada prototipo concreto define cómo se clona
        public abstract GalgoPrototype Clonar();

        // Suma los metros de un paso de la carrera
        public abstract void Avanzar(int metros, int meta);
    }
}
