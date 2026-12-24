namespace Nodo.Core
{
    // Los dieciséis niveles de la historia, en dos capítulos. Los valores salieron de buscar con LevelSolver
    // configuraciones donde el nivel se gana solo si se hace lo que el nivel enseña.
    // Cada nivel trae una solución conocida (Sol* o Plan), que las pruebas revisan.
    public static class Levels
    {
        public static readonly LevelDef[] All = Build();
        public static int Count { get { return All.Length; } }
        public const int PerChapter = 8;

        static LevelDef[] Build()
        {
            return new[]
            {
                L1(), L2(), L3(), L4(), L5(), L6(), L7(), L8(),
                L9(), L10(), L11(), L12(), L13(), L14(), L15(), L16()
            };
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
                Skills = Skill.Reflejos | Skill.Espacial,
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
                Skills = Skill.Reflejos | Skill.Espacial,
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

        // 5. Afinar. Dos bocinas graves dejan los canales muy separados. Al subirles el tono se juntan
        // y se puede brincar de uno a otro. El motor suena bajito (0.25) y solo los hace ondular.
        static LevelDef L5()
        {
            return new LevelDef
            {
                Theme = 1, Title = "Afinar",
                SpawnX = -7.1f, SpawnY = 0.12f, ExitX = 7f, ExitY = -1.8f,
                AllowMove = true, AllowTune = true,
                MotorX = -21.2f, MotorY = -21.2f, MotorHarmonic = 1, MotorAmplitude = 0.25f,
                Walls = new[]
                {
                    new WallDef(-2.7f, 3.74f, 0.6f, 1.51f), new WallDef(-2.7f, -1.76f, 0.6f, 5.49f),
                    new WallDef(2.7f, 3.62f, 0.6f, 1.76f), new WallDef(2.7f, -1.88f, 0.6f, 5.24f)
                },
                Speakers = new[] { SpeakerDef.Fixed(-0.36f, 2.06f, 1, 5), SpeakerDef.Fixed(5.64f, 3.07f, 1, 1) },
                SolH = new[] { 2, 2 },
                Skills = Skill.Flexibilidad | Skill.Memoria | Skill.Espacial,
                ParAdjustments = 2
            };
        }

        // 6. A contratiempo. Dos bocinas en rieles y el desfase. La salida se abre desfasando, sin mover.
        static LevelDef L6()
        {
            return new LevelDef
            {
                Theme = 1, Title = "A contratiempo",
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
                Skills = Skill.Espacial | Skill.Planeacion | Skill.Reflejos,
                ParAdjustments = 4
            };
        }

        // 7. El latido. Al subir el tono de dos bocinas el piso empieza a latir y el hueco del muro
        // se abre a ratos. Hay que esperar la ventana.
        static LevelDef L7()
        {
            return new LevelDef
            {
                Theme = 1, Title = "El latido",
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
                Skills = Skill.Ritmo | Skill.Memoria | Skill.Reflejos,
                ParAdjustments = 3
            };
        }

        // 8. El motor. Se gana dejando toda la sala en silencio.
        static LevelDef L8()
        {
            return new LevelDef
            {
                Theme = 1, Title = "El motor",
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

        // ==================== Capítulo 2: El núcleo ====================
        // Aquí los niveles tienen vida propia: bocinas que se mueven solas, compuertas, espejos y persecuciones.

        // 9. La corriente. Una bocina se mueve sola y arrastra los canales. No se ajusta nada: se lee y se camina a tiempo.
        static LevelDef L9()
        {
            return new LevelDef
            {
                Title = "La corriente", Chapter = 2, Theme = 2,
                SpawnX = -7.1f, SpawnY = -3.24f, ExitX = 7f, ExitY = -3.2f,
                MotorX = 0f, MotorY = 30f, MotorHarmonic = 1,
                Walls = new[] { new WallDef(0f, 2.88f, 0.6f, 3.23f), new WallDef(0f, -2.72f, 0.6f, 3.57f) },
                Speakers = new[] { SpeakerDef.Drift(-2.03f, 3.8f, 0.78f, 0.38f, 19.68f, 0.5f, 1, 2) },
                Skills = Skill.Ritmo | Skill.Reflejos,
                ParTime = 30f
            };
        }

        // 10. Las chispas. La salida no abre hasta juntar las tres. Hay que planear en qué orden mover la bocina.
        static LevelDef L10()
        {
            return new LevelDef
            {
                Title = "Las chispas", Chapter = 2, Theme = 2,
                SpawnX = -7.1f, SpawnY = 1.72f, ExitX = 7f, ExitY = -0.38f,
                AllowMove = true,
                MotorX = -21.2f, MotorY = -21.2f, MotorHarmonic = 1,
                Walls = new[] { new WallDef(0f, 2.81f, 0.6f, 3.39f), new WallDef(0f, -2.8f, 0.6f, 3.41f) },
                Speakers = new[] { SpeakerDef.Rail(-6.5f, -0.96f, 6.5f, 2.62f, 0.1667f, 1, 5) },
                Sparks = new[] { new SparkDef(-3.13f, -2.11f), new SparkDef(0.84f, -1.61f), new SparkDef(4.01f, -0.2f) },
                Sentinels = new[] { new SentinelDef(2.6f, 3.6f, 2.6f, -3.6f, 7f) },
                Plan = new[]
                {
                    new PlanStep { T = new[] { 0.1667f }, H = new[] { 1 }, Ph = new[] { 5 }, X = -5.1f, Y = -2f, Sparks = 1 },
                    new PlanStep { T = new[] { 0f }, H = new[] { 1 }, Ph = new[] { 5 }, X = 1.3f, Y = -0.6f, Sparks = 1 },
                    new PlanStep { T = new[] { 0.0833f }, H = new[] { 1 }, Ph = new[] { 5 }, ToExit = true, Sparks = 7 }
                },
                Skills = Skill.Planeacion | Skill.Espacial | Skill.Reflejos,
                ParAdjustments = 2
            };
        }

        // 11. La compuerta. La puerta solo se abre mientras su oído está en silencio.
        static LevelDef L11()
        {
            return new LevelDef
            {
                Title = "La compuerta", Chapter = 2, Theme = 2,
                SpawnX = -7.1f, SpawnY = 1.36f, ExitX = 7f, ExitY = 1.83f,
                AllowMove = true, AllowPhase = true,
                MotorX = 0f, MotorY = -30f, MotorHarmonic = 1,
                Walls = new[] { new WallDef(1.15f, 2.25f, 0.6f, 4.5f), new WallDef(1.15f, -3.25f, 0.6f, 2.5f) },
                Speakers = new[] { SpeakerDef.Rail(-6f, -3.6f, 5f, -3.6f, 0.5f, 1, 4) },
                Gates = new[] { new GateDef(new WallDef(1.15f, -1f, 0.5f, 2f), -5.3f, 3.01f) },
                Ecos = new[] { new EcoDef(4.6f, -2.6f) },
                Plan = new[]
                {
                    new PlanStep { T = new[] { 0.5f }, H = new[] { 1 }, Ph = new[] { 4 }, X = -7.3f, Y = 3.2f },
                    new PlanStep { T = new[] { 0.5f }, H = new[] { 1 }, Ph = new[] { 3 }, X = -4.7f, Y = 1f },
                    new PlanStep { T = new[] { 0.5f }, H = new[] { 1 }, Ph = new[] { 2 }, X = 4.9f, Y = 4f },
                    new PlanStep { T = new[] { 0.6667f }, H = new[] { 1 }, Ph = new[] { 2 }, ToExit = true }
                },
                Skills = Skill.Planeacion | Skill.Flexibilidad,
                ParAdjustments = 3
            };
        }

        // 12. El espejo. Un muro rígido refleja a la bocina: al moverla, su reflejo se mueve al revés.
        static LevelDef L12()
        {
            return new LevelDef
            {
                Title = "El espejo", Chapter = 2, Theme = 2,
                SpawnX = -7.1f, SpawnY = 0.47f, ExitX = 7f, ExitY = 0.78f,
                AllowMove = true, AllowPhase = true, HasMirror = true, MirrorX = 0f,
                MotorX = 0f, MotorY = -30f, MotorHarmonic = 2,
                Walls = new[] { new WallDef(0f, 3.36f, 0.5f, 2.29f), new WallDef(0f, -2.19f, 0.5f, 4.61f), new WallDef(3.45f, -1.14f, 0.6f, 3f) },
                Speakers = new[] { SpeakerDef.Rail(-2.09f, 3.8f, -2.09f, -3.8f, 0.9167f, 2, 2) },
                Ecos = new[] { new EcoDef(1.6f, 3.2f) },
                Plan = new[]
                {
                    new PlanStep { T = new[] { 0.9167f }, H = new[] { 2 }, Ph = new[] { 2 }, X = -4.9f, Y = -2.2f },
                    new PlanStep { T = new[] { 0.6667f }, H = new[] { 2 }, Ph = new[] { 2 }, X = 4.3f, Y = -2.4f },
                    new PlanStep { T = new[] { 0.6667f }, H = new[] { 2 }, Ph = new[] { 1 }, ToExit = true }
                },
                Skills = Skill.Espacial | Skill.Flexibilidad,
                ParAdjustments = 2
            };
        }

        // 13. Intermitente. Dos bocinas se turnan. Hay que saltar de un canal a otro en el cambio.
        static LevelDef L13()
        {
            return new LevelDef
            {
                Title = "Intermitente", Chapter = 2, Theme = 3,
                SpawnX = -7.1f, SpawnY = 1.2f, ExitX = 7f, ExitY = -1.86f,
                MotorX = 30f, MotorY = 0f, MotorHarmonic = 1,
                Walls = new[]
                {
                    new WallDef(-2.7f, 1.92f, 0.6f, 5.15f), new WallDef(-2.7f, -3.72f, 0.6f, 1.55f),
                    new WallDef(2.7f, 2.21f, 0.6f, 4.57f), new WallDef(2.7f, -3.43f, 0.6f, 2.13f)
                },
                Speakers = new[]
                {
                    SpeakerDef.Pulse(2.29f, 3.56f, 6.31f, 0.5f, 0f, 1, 7),
                    SpeakerDef.Pulse(-2.76f, -2.7f, 6.31f, 0.5f, 0.5f, 1, 3)
                },
                Skills = Skill.Ritmo | Skill.Reflejos | Skill.Memoria,
                ParTime = 26f
            };
        }

        // 14. A oscuras. El camino solo se ve cuando pasa el pulso del sonar. Se memoriza y se camina.
        static LevelDef L14()
        {
            return new LevelDef
            {
                Title = "A oscuras", Chapter = 2, Theme = 3, SonarPeriod = 5f,
                SpawnX = -7.1f, SpawnY = 2.2f, ExitX = 7f, ExitY = -0.55f,
                MotorX = 0f, MotorY = -30f, MotorHarmonic = 2,
                Walls = new[]
                {
                    new WallDef(-4f, 2.88f, 0.6f, 3.25f), new WallDef(-4f, -2.58f, 0.6f, 3.85f),
                    new WallDef(0f, 3.28f, 0.6f, 2.43f), new WallDef(0f, -2.16f, 0.6f, 4.67f),
                    new WallDef(4f, 2.4f, 0.6f, 4.2f), new WallDef(4f, -3.05f, 0.6f, 2.9f)
                },
                Speakers = new[] { SpeakerDef.Fixed(4.33f, -0.35f, 2, 2), SpeakerDef.Fixed(-1.1f, 3.32f, 2, 6) },
                Skills = Skill.Memoria | Skill.Espacial,
                ParTime = 25f
            };
        }

        // 15. La ola. Un pasillo largo y un muro de ruido que viene detrás. A correr.
        static LevelDef L15()
        {
            return new LevelDef
            {
                Title = "La ola", Chapter = 2, Theme = 3, Width = 40f,
                SpawnX = -18.6f, SpawnY = -1.8f, ExitX = 18.6f, ExitY = -1.59f,
                MotorX = 0f, MotorY = -60f, MotorHarmonic = 1,
                FrontSpeed = 2.1f, FrontDelay = 2.5f,
                Walls = new[]
                {
                    new WallDef(-12.75f, 2.21f, 0.6f, 4.58f), new WallDef(-12.75f, -3.44f, 0.6f, 2.12f),
                    new WallDef(-7.36f, 2.49f, 0.6f, 4.01f), new WallDef(-7.36f, -3.15f, 0.6f, 2.69f),
                    new WallDef(-1.86f, 2.49f, 0.6f, 4.01f), new WallDef(-1.86f, -3.15f, 0.6f, 2.69f),
                    new WallDef(5.02f, 3.22f, 0.6f, 2.55f), new WallDef(5.02f, -2.42f, 0.6f, 4.15f),
                    new WallDef(11.07f, 2.94f, 0.6f, 3.12f), new WallDef(11.07f, -2.71f, 0.6f, 3.58f)
                },
                Speakers = new[] { SpeakerDef.Drift(-20f, 3.32f, 20f, 3.41f, 37.93f, 0f, 1, 2) },
                Skills = Skill.Reflejos | Skill.Ritmo,
                ParTime = 17f
            };
        }

        // 16. El núcleo. Tres etapas: callarlo, seguirle el cambio de voz y callar su segundo corazón.
        static LevelDef L16()
        {
            return new LevelDef
            {
                Title = "El núcleo", Chapter = 2, Theme = 3,
                SpawnX = -7f, SpawnY = -3f, ExitX = 2.2f, ExitY = 0.4f,
                AllowMove = true, AllowTune = true, AllowPhase = true,
                MotorX = 2.2f, MotorY = 0.4f, MotorHarmonic = 2, Motor2X = 6f, Motor2Y = -2.8f,
                MotorVisible = true, WinBySilence = true, DamageScale = 0.6f,
                Stages = new[] { new CoreStage(1, 2, 0), new CoreStage(1, 3, 2), new CoreStage(2, 3, 2, 2, 3, 3f) },
                Speakers = new[]
                {
                    SpeakerDef.Rail(-6.6f, 0.4f, 2.2f, 0.4f, 0f, 2, 2, 1f, 0.35f),
                    SpeakerDef.Rail(6f, 2.8f, 6f, -2.8f, 0f, 1, 1, 3f, 0.35f)
                },
                Ecos = new[] { new EcoDef(0f, 3.4f), new EcoDef(-1.5f, -3.4f) },
                Sentinels = new[] { new SentinelDef(-3.4f, 3.7f, -3.4f, -3.7f, 9f) },
                // un paso por etapa: con esa configuración toda la sala queda callada
                Plan = new[]
                {
                    new PlanStep { T = new[] { 1f, 0f }, H = new[] { 2, 1 }, Ph = new[] { 4, 1 } },
                    new PlanStep { T = new[] { 1f, 0f }, H = new[] { 3, 1 }, Ph = new[] { 6, 1 } },
                    new PlanStep { T = new[] { 1f, 1f }, H = new[] { 3, 2 }, Ph = new[] { 6, 7 } }
                },
                Skills = Skill.Planeacion | Skill.Flexibilidad | Skill.Reflejos | Skill.Espacial,
                ParAdjustments = 10
            };
        }
    }
}
