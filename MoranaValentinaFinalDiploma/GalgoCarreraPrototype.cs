using System;

namespace MoranaValentinaFinalDiploma
{
    // Prototipo concreto
    public class GalgoCarreraPrototype : GalgoPrototype
    {
        // Copia superficial: alcanza porque todos los campos son tipos valor o string
        public override GalgoPrototype Clonar()
        {
            return (GalgoCarreraPrototype)this.MemberwiseClone();
        }

        // Suma los metros sin pasarse de la meta
        public override void Avanzar(int metros, int meta)
        {
            _metrosRecorridos = Math.Min(_metrosRecorridos + metros, meta);
        }
    }
}
