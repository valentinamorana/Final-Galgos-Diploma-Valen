using System;

namespace CarreraGalgos.Core
{
    /// <summary>
    /// Prototipo concreto de galgo de carrera (equivale a FiatPrototype del ejemplo de cátedra).
    /// </summary>
    public class GalgoCarreraPrototype : GalgoPrototype
    {
        /// <summary>
        /// Clona el galgo con MemberwiseClone (copia superficial), igual que el ejemplo de cátedra.
        /// Alcanza con copia superficial porque todos los campos son tipos por valor
        /// (int, double, TimeSpan, ThreadPriority) o string, que es inmutable:
        /// el clon no comparte con el prototipo nada que se pueda modificar.
        /// El clon sale con 0 metros porque los prototipos del catálogo nunca corren
        /// (su estado de carrera queda siempre en cero).
        /// </summary>
        /// <returns>Un objeto nuevo con el mismo nombre, peso y ranking.</returns>
        public override GalgoPrototype Clonar()
        {
            return (GalgoCarreraPrototype)this.MemberwiseClone();
        }

        /// <summary>
        /// Suma metros al recorrido sin pasarse de la meta.
        /// Solo lo llama el hilo de este galgo, por eso no hay dos hilos escribiendo el mismo campo.
        /// </summary>
        /// <param name="metros">Metros a avanzar en este paso.</param>
        /// <param name="meta">Distancia total de la carrera (2000 m).</param>
        public override void Avanzar(int metros, int meta)
        {
            _metrosRecorridos = Math.Min(_metrosRecorridos + metros, meta);
        }
    }
}
