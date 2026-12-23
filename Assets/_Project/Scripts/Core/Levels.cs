namespace Nodo.Core
{
    // Los ocho niveles de la historia. Los valores salieron de buscar con LevelSolver
    // configuraciones donde el nivel se gana solo si se hace lo que el nivel enseña.
    // Cada nivel trae una solución conocida (Sol*), que las pruebas revisan.
    public static class Levels
    {
        public static readonly LevelDef[] All = Build();
        public static int Count { get { return All.Length; } }

        static LevelDef[] Build()
        {
            return new[] { L1(), L2(), L3(), L4(), L5(), L6(), L7(), L8() };
        }

        // 1. La grieta. Solo caminar por el verde.
        static LevelDef L1()
        {
            return new LevelDef
            {
                Title = "La grieta",
                SpawnX = -7f, SpawnY = -0.6f, ExitX = 7f, ExitY = -0.6f,
                MotorX = 0f, MotorY = -30f, MotorHarmonic = 1,
                Walls = new[] { new WallDef(0f, 3.6f, 16f, 2f), new WallDef(0f, -3.6f, 16f, 2f) },
                Speakers = new[] { SpeakerDef.Fixed(0f, 1.6f, 1, 5) },
                Skills = Skill.Control | Skill.Espacial,
                ParTime = 20f
            };
        }

        // 2. El pasillo. Una franja verde que baja por debajo de los muros y vuelve a subir.
        // Las franjas de al lado parecen atajos, pero las separa ruido.
        static LevelDef L2()
        {
            return new LevelDef
            {
                Title = "El pasillo",
                SpawnX = -7f, SpawnY = 1.8f, ExitX = 7f, ExitY = 2f,
                MotorX = 0f, MotorY = -30f, MotorHarmonic = 2,
                Walls = new[] { new WallDef(-3f, 2.2f, 0.6f, 4.6f), new WallDef(3f, 2.2f, 0.6f, 4.6f) },
                Speakers = new[] { SpeakerDef.Fixed(-0.16f, 2.65f, 2, 0) },
                Skills = Skill.Control | Skill.Espacial,
                ParTime = 20f
            };
        }

        // 3. El cruce. Dos bocinas fijas en esquinas opuestas.
        static LevelDef L3()
        {
            return new LevelDef
            {
                Title = "El cruce",
                SpawnX = -7.3f, SpawnY = -2.5f, ExitX = 6.8f, ExitY = 2.9f,
                MotorX = 21.2f, MotorY = -21.2f, MotorHarmonic = 2,
                Speakers = new[] { SpeakerDef.Fixed(-6.5f, 3.5f, 2, 3), SpeakerDef.Fixed(6.5f, -3.5f, 2, 4) },
                Skills = Skill.Espacial | Skill.Planeacion,
                ParTime = 25f
            };
        }

        // 4. El riel. Se mueve una bocina.
        static LevelDef L4()
        {
            return new LevelDef
            {
                Title = "El riel",
                SpawnX = -7f, SpawnY = 0.87f, ExitX = 7f, ExitY = -3.29f,
                AllowMove = true,
                MotorX = 0f, MotorY = -30f, MotorHarmonic = 1,
                Speakers = new[]
                {
                    SpeakerDef.Fixed(-5f, -3f, 1, 0),
                    SpeakerDef.Rail(-2f, 3.2f, 6f, 3.2f, 1f, 1, 2)
                },
                SolT = new[] { 0f, 0.275f },
                Skills = Skill.Espacial | Skill.Planeacion,
                ParAdjustments = 1
            };
        }

        // 5. Afinar. Tres salas y una bocina fija en cada una. Se cambia el tono.
        // El motor suena bajito (0.3), así que el patrón lo hacen las bocinas.
        static LevelDef L5()
        {
            return new LevelDef
            {
                Title = "Afinar",
                SpawnX = -7f, SpawnY = 1.35f, ExitX = 7f, ExitY = -0.52f,
                AllowMove = true, AllowTune = true,
                MotorX = 21.2f, MotorY = -21.2f, MotorHarmonic = 1, MotorAmplitude = 0.3f,
                Walls = new[]
                {
                    new WallDef(-2.7f, 2.6f, 0.6f, 3.8f), new WallDef(-2.7f, -2.6f, 0.6f, 3.8f),
                    new WallDef(2.7f, 2.6f, 0.6f, 3.8f), new WallDef(2.7f, -2.6f, 0.6f, 3.8f)
                },
                Speakers = new[]
                {
                    SpeakerDef.Fixed(-6.09f, -3.3f, 1, 2), SpeakerDef.Fixed(-1f, 3.23f, 1, 2), SpeakerDef.Fixed(4.24f, 3.22f, 1, 6)
                },
                SolH = new[] { 2, 1, 1 },
                Skills = Skill.Flexibilidad | Skill.Memoria | Skill.Espacial,
                ParAdjustments = 2
            };
        }

        // 6. A contratiempo. Dos bocinas en rieles y el desfase. La salida se abre desfasando, sin mover.
        static LevelDef L6()
        {
            return new LevelDef
            {
                Title = "A contratiempo",
                SpawnX = -7f, SpawnY = -0.64f, ExitX = 4.84f, ExitY = -1.44f,
                AllowMove = true, AllowTune = true, AllowPhase = true,
                MotorX = -21.2f, MotorY = -21.2f, MotorHarmonic = 1,
                Speakers = new[]
                {
                    SpeakerDef.Rail(-5f, 3.6f, 3f, 3.6f, 0.76f, 1, 5),
                    SpeakerDef.Rail(6.8f, -3.5f, 6.8f, 1.5f, 0.38f, 1, 7)
                },
                SolPh = new[] { 0, 6 },
                Ecos = new[] { new EcoDef(1.5f, 1.5f) },
                Skills = Skill.Espacial | Skill.Planeacion | Skill.Control,
                ParAdjustments = 4
            };
        }

        // 7. El latido. Al subir el tono de dos bocinas el piso empieza a latir y el hueco del muro
        // se abre a ratos. Hay que esperar la ventana.
        static LevelDef L7()
        {
            return new LevelDef
            {
                Title = "El latido",
                SpawnX = -5.66f, SpawnY = 1.02f, ExitX = 5.65f, ExitY = -0.99f,
                AllowMove = true, AllowTune = true, AllowPhase = true,
                MotorX = 21.2f, MotorY = 21.2f, MotorHarmonic = 2,
                Walls = new[] { new WallDef(0f, 2.875f, 0.6f, 3.25f), new WallDef(0f, -2.875f, 0.6f, 3.25f) },
                Speakers = new[]
                {
                    SpeakerDef.Rail(-6f, 3.8f, -2f, 3.8f, 0.44f, 2, 5),
                    SpeakerDef.Rail(2f, -3.8f, 6f, -3.8f, 0.76f, 2, 1),
                    SpeakerDef.Rail(-4f, -3.8f, -1f, -3.8f, 0.23f, 2, 0)
                },
                SolH = new[] { 3, 3, 2 },
                Ecos = new[] { new EcoDef(-3f, -2f), new EcoDef(3.5f, 2.5f) },
                Skills = Skill.Ritmo | Skill.Memoria | Skill.Control,
                ParAdjustments = 3
            };
        }

        // 8. El motor. Se gana dejando toda la sala en silencio.
        static LevelDef L8()
        {
            return new LevelDef
            {
                Title = "El motor",
                SpawnX = -7f, SpawnY = 3f, ExitX = 6.5f, ExitY = 0f,
                AllowMove = true, AllowTune = true, AllowPhase = true,
                MotorX = 6.5f, MotorY = 0f, MotorHarmonic = 2, MotorPhase = 0, MotorAmplitude = 1f,
                MotorVisible = true, WinBySilence = true, DamageScale = 0.6f,
                Speakers = new[]
                {
                    SpeakerDef.Rail(-6f, 0f, 6.5f, 0f, 0f, 2, 0, 1f, 0.3f),
                    SpeakerDef.Rail(-3f, -3.5f, 1f, -3.5f, 0.2f, 2, 0, 0.3f)
                },
                Ecos = new[] { new EcoDef(0f, 3f), new EcoDef(2f, -2f), new EcoDef(-3f, -1.5f) },
                SolT = new[] { 1f, 0.2f },
                SolPh = new[] { 4, 0 },
                Skills = Skill.Planeacion | Skill.Flexibilidad | Skill.Espacial,
                ParAdjustments = 5
            };
        }
    }
}
