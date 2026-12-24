using System;

namespace Nodo.Core
{
    // Las seis habilidades que Nodo pone a trabajar. Es un enum de banderas para que un nivel marque varias.
    [Flags]
    public enum Skill
    {
        None = 0,
        Espacial = 1,
        Planeacion = 2,
        Memoria = 4,
        Ritmo = 8,
        Flexibilidad = 16,
        Reflejos = 32
    }

    public static class Skills
    {
        public const int Count = 6;

        public static readonly Skill[] All =
        {
            Skill.Espacial, Skill.Planeacion, Skill.Memoria,
            Skill.Ritmo, Skill.Flexibilidad, Skill.Reflejos
        };

        public static readonly string[] Names =
        {
            "Visión espacial", "Planeación", "Memoria", "Ritmo", "Flexibilidad", "Reflejos"
        };

        public static readonly string[] Icons =
        {
            "hab_espacial", "hab_planeacion", "hab_memoria", "hab_ritmo", "hab_flexibilidad", "hab_reflejos"
        };

        public static bool Has(Skill set, int index)
        {
            return (set & All[index]) != 0;
        }
    }
}
