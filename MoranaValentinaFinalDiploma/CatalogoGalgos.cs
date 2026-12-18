using System.Collections.Generic;

namespace MoranaValentinaFinalDiploma
{
    // Catálogo con los 20 galgos del enunciado, que se usan como prototipos para clonar
    public class CatalogoGalgos
    {
        // Los prototipos nunca corren, solo se usan para clonar
        private List<GalgoPrototype> _prototipos;

        public CatalogoGalgos()
        {
            // Los 20 galgos de la consigna con su ranking, nombre y peso
            _prototipos = new List<GalgoPrototype>
            {
                new GalgoCarreraPrototype { Ranking = 1, Nombre = "Relámpago", Peso = 31.8 },
                new GalgoCarreraPrototype { Ranking = 2, Nombre = "Centella", Peso = 28.4 },
                new GalgoCarreraPrototype { Ranking = 3, Nombre = "Vendaval", Peso = 32.2 },
                new GalgoCarreraPrototype { Ranking = 4, Nombre = "Flecha", Peso = 27.9 },
                new GalgoCarreraPrototype { Ranking = 5, Nombre = "Huracán", Peso = 33.1 },
                new GalgoCarreraPrototype { Ranking = 6, Nombre = "Sombra", Peso = 29.6 },
                new GalgoCarreraPrototype { Ranking = 7, Nombre = "Trueno", Peso = 34.0 },
                new GalgoCarreraPrototype { Ranking = 8, Nombre = "Brisa", Peso = 26.8 },
                new GalgoCarreraPrototype { Ranking = 9, Nombre = "Cometa", Peso = 30.5 },
                new GalgoCarreraPrototype { Ranking = 10, Nombre = "Rayo", Peso = 31.2 },
                new GalgoCarreraPrototype { Ranking = 11, Nombre = "Aurora", Peso = 28.1 },
                new GalgoCarreraPrototype { Ranking = 12, Nombre = "Vértigo", Peso = 32.6 },
                new GalgoCarreraPrototype { Ranking = 13, Nombre = "Eclipse", Peso = 30.9 },
                new GalgoCarreraPrototype { Ranking = 14, Nombre = "Tormenta", Peso = 29.3 },
                new GalgoCarreraPrototype { Ranking = 15, Nombre = "Fénix", Peso = 33.4 },
                new GalgoCarreraPrototype { Ranking = 16, Nombre = "Niebla", Peso = 27.5 },
                new GalgoCarreraPrototype { Ranking = 17, Nombre = "Zafiro", Peso = 30.1 },
                new GalgoCarreraPrototype { Ranking = 18, Nombre = "Ícaro", Peso = 31.6 },
                new GalgoCarreraPrototype { Ranking = 19, Nombre = "Duna", Peso = 26.9 },
                new GalgoCarreraPrototype { Ranking = 20, Nombre = "Meteoro", Peso = 32.0 }
            };
        }

        // Program lo usa para elegir y clonar los galgos
        public List<GalgoPrototype> Prototipos
        {
            get { return _prototipos; }
        }
    }
}
