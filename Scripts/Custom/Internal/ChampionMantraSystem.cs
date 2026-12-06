using System;
using System.Collections.Generic;
using Server;
using Server.Commands;
using Server.Mobiles;
using Server.Network;

namespace Server.Engines.CannedEvil
{
	public class ChampionMantraSystem
	{
		private static Timer m_WatchdogTimer;

		public static void Configure()
		{
			// Подписываемся на загрузку мира, чтобы перехватить настройки после стандартного ChampionSystem
			EventSink.WorldLoad += OnWorldLoad;
		}

        public static void Initialize()
        {
            EventSink.Speech += OnPlayerSpeech;

            Timer.DelayCall(TimeSpan.FromSeconds(1.0), () =>
            {
                DeactivateAllOnFirstGen();
            });

            // Команда для принудительного перевода всех алтарей в режим мантры
            CommandSystem.Register("SyncMantraAltar", AccessLevel.GameMaster, e =>
            {
                EnforceMantraRules();
                e.Mobile.SendMessage(0x58, "Все алтари чемпионов переведены в режим пробуждения по мантре (AutoRestart отключен).");
            });

            // Запускаем фоновую проверку раз в минуту, чтобы ChampionSystem.Rotate() 
            // случайно не включил AutoRestart обратно при суточной ротации
            m_WatchdogTimer = Timer.DelayCall(TimeSpan.FromMinutes(1.0), TimeSpan.FromMinutes(1.0), EnforceMantraRules);
        }

        private static bool m_FirstGenHandled = false;

        private static void DeactivateAllOnFirstGen()
		{
			// Проверяем, есть ли папка Saves/Champions. Если ее нет — это первая генерация мира.
			string savePath = System.IO.Path.Combine("Saves", "Champions", "ChampionSystem.bin");
			
			if (!System.IO.File.Exists(savePath) && !m_FirstGenHandled)
			{
				m_FirstGenHandled = true;
				ForceSleepAllAltars();
				Console.WriteLine("ChampionMantraSystem: Первая генерация мира — все алтари чемпионов переведены в неактивный режим.");
			}
		}

        public static void ForceSleepAllAltars()
        {
            if (ChampionSystem.AllSpawns == null)
                return;

            foreach (ChampionSpawn spawn in ChampionSystem.AllSpawns)
            {
                if (spawn == null || spawn.Deleted)
                    continue;

                spawn.AutoRestart = false;
                if (spawn.Active)
                {
                    spawn.Active = false;
                }
            }
        }
		
		private static void OnWorldLoad()
		{
			// Срабатывает сразу после загрузки сейвов
			EnforceMantraRules();
		}

		/// <summary>
		/// Отключает автоматический запуск у всех алтарей, оставляя только пробуждение по мантре или Valor.
		/// </summary>
		public static void EnforceMantraRules()
		{
			if (ChampionSystem.AllSpawns == null)
				return;

			foreach (ChampionSpawn spawn in ChampionSystem.AllSpawns)
			{
				if (spawn == null || spawn.Deleted)
					continue;

				// Запрещаем автозапуск после окончания кулдауна
				if (spawn.AutoRestart)
				{
					spawn.AutoRestart = false;
				}
			}
		}

        private static void OnPlayerSpeech(SpeechEventArgs e)
        {
            PlayerMobile pm = e.Mobile as PlayerMobile;
            if (pm == null || !pm.Alive || pm.NetState == null || string.IsNullOrWhiteSpace(e.Speech))
                return;

            string text = e.Speech.Trim();

            foreach (ChampionSpawn spawn in ChampionSystem.AllSpawns)
            {
                if (spawn == null || spawn.Deleted || spawn.Active || pm.Map != spawn.Map || !pm.InRange(spawn.Location, 5))
                    continue;

                string requiredMantra = GetRequiredMantra(spawn.Type);

                if (requiredMantra != null && string.Equals(text, requiredMantra, StringComparison.OrdinalIgnoreCase))
                {
                    e.Blocked = true;

                    // Проверка кулдауна (во время кулдауна работает только Valor)
                    if (spawn.RestartTime != DateTime.MinValue && DateTime.UtcNow < spawn.RestartTime)
                    {
                        pm.SendMessage(0x22, "Алтарь находится на стадии перезарядки. Сейчас пробудить его может только Рыцарь Доблести (Knight of Valor).");
                        continue;
                    }

                    // Гарантируем, что после будущей смерти босса алтарь снова уйдет в спячку, а не перезапустится сам
                    spawn.AutoRestart = false;
                    spawn.Active = true;

                    pm.PlaySound(0x243);
                    Effects.SendLocationEffect(spawn.Location, spawn.Map, 0x3709, 30, 10, 1161, 0);
                    pm.FixedParticles(0x375A, 9, 20, 5027, EffectLayer.Waist);

                    spawn.PublicOverheadMessage(MessageType.Regular, 0x35, false, "*Мантра принята древними силами*");
                    pm.SendMessage(0x58, $"[Алтарь {spawn.SpawnName}]: Заклинание сработало! Первая волна монстров пробуждается...");
                    break;
                }
            }
        }

        public static string GetRequiredMantra(ChampionSpawnType type)
		{
			switch (type)
			{
				case ChampionSpawnType.UnholyTerror: return "corp por";
				case ChampionSpawnType.VerminHorde: return "des mani";
				case ChampionSpawnType.ColdBlood: return "an ex por";
				case ChampionSpawnType.Abyss: return "kal vas flam";
				case ChampionSpawnType.Arachnid: return "an mani";
				case ChampionSpawnType.ForestLord: return "vas corp sanct";
				case ChampionSpawnType.Infuse: return "wis corp";
				case ChampionSpawnType.Terror: return "an tym";
				case ChampionSpawnType.SleepingDragon: return "in san por";
				case ChampionSpawnType.Glade: return "drak por";
				case ChampionSpawnType.Corrupt: return "nox por";
				case ChampionSpawnType.DragonTurtle: return "vas ort flam";
				case ChampionSpawnType.Khaldun: return "in nox";
				default: return null;
			}
		}
	}
}
