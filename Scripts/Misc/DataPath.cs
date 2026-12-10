#region References
using System;
using System.IO;

using Microsoft.Win32;

using Ultima;
#endregion

namespace Server.Misc
{
    public class DataPath
    {
        /* If you have not installed Ultima Online,
        * or wish the server to use a separate set of datafiles,
        * change the 'CustomPath' value.
        * Example:
        *  private static string CustomPath = @"C:\Program Files\Ultima Online";
        */
        private static readonly string CustomPath = Config.Get(@"DataPath.CustomPath", default(string));

		static DataPath()
		{
			string path = null;
			var homeDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
			var classicPath = Path.Combine(homeDir, "UOClassic");

			// 1. Сначала ищем ~/UOClassic
			if (Directory.Exists(classicPath))
			{
				path = classicPath;
			}
			// 2. Потом берём из конфига, если папка существует
			else if (!string.IsNullOrWhiteSpace(CustomPath) && Directory.Exists(CustomPath))
			{
				path = CustomPath;
			}
			// 3. Если ничего не найдено — path останется null

			if (!string.IsNullOrWhiteSpace(path))
			{
				Core.DataDirectories.Add(path);
			}
		}



        /* The following is a list of files which a required for proper execution:
        *
        * Multi.idx
        * Multi.mul
        * VerData.mul
        * TileData.mul
        * Map*.mul or Map*LegacyMUL.uop
        * StaIdx*.mul
        * Statics*.mul
        * MapDif*.mul
        * MapDifL*.mul
        * StaDif*.mul
        * StaDifL*.mul
        * StaDifI*.mul
        */
        public static void Configure()
        {
			if (Core.DataDirectories.Count == 0 && !Core.Service)
			{
				Console.WriteLine("Enter the Ultima Online directory:");
	            Console.Write("> ");

	            Core.DataDirectories.Add(Console.ReadLine());
			}

			foreach (var path in Core.DataDirectories)
			{
				Files.SetMulPath(path);
			}

			Utility.PushColor(ConsoleColor.DarkYellow);
			Console.WriteLine("DataPath: " + Core.DataDirectories[0]);
			Utility.PopColor();
        }
    }
}
