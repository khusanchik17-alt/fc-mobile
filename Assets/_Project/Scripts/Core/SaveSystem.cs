using System;
using System.IO;
using UF.Data;
using UnityEngine;

namespace UF.Core
{
    /// <summary>
    /// Tiny JSON persistence layer. Saves live next to the game's other persistent data so a
    /// career or tournament survives a restart without needing a database or a save slot UI.
    /// </summary>
    public static class SaveSystem
    {
        private static string DirectoryPath => Application.persistentDataPath;
        private static string CareerPath => Path.Combine(DirectoryPath, "uf_career.json");
        private static string TournamentPath => Path.Combine(DirectoryPath, "uf_tournament.json");

        public static bool CareerExists => File.Exists(CareerPath);
        public static bool TournamentExists => File.Exists(TournamentPath);

        public static void SaveCareer(CareerSave save)
        {
            Save(CareerPath, save);
        }

        public static CareerSave LoadCareer()
        {
            return Load<CareerSave>(CareerPath);
        }

        public static void DeleteCareer()
        {
            Delete(CareerPath);
        }

        public static void SaveTournament(TournamentState state)
        {
            Save(TournamentPath, state);
        }

        public static TournamentState LoadTournament()
        {
            return Load<TournamentState>(TournamentPath);
        }

        public static void DeleteTournament()
        {
            Delete(TournamentPath);
        }

        private static void Save<T>(string path, T data)
        {
            try
            {
                Directory.CreateDirectory(DirectoryPath);
                File.WriteAllText(path, JsonUtility.ToJson(data, true));
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Could not save " + path + ": " + exception.Message);
            }
        }

        private static T Load<T>(string path) where T : class
        {
            try
            {
                if (!File.Exists(path))
                {
                    return null;
                }

                return JsonUtility.FromJson<T>(File.ReadAllText(path));
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Could not load " + path + ": " + exception.Message);
                return null;
            }
        }

        private static void Delete(string path)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
