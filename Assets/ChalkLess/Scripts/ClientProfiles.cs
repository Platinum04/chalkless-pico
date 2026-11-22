using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ChalkLess
{
    /// <summary>One client's saved measurements for one garment.</summary>
    [Serializable]
    public sealed class ClientProfile
    {
        public string name;
        public string garment;
        public int[] values;
        public long savedTicks;
    }

    /// <summary>
    /// Saved client measurements, kept on the device in a JSON file under persistentDataPath.
    /// Newest first. Reads and writes never throw; a damaged file starts an empty list.
    /// </summary>
    public sealed class ClientProfiles
    {
        [Serializable]
        private sealed class Store
        {
            public List<ClientProfile> profiles = new List<ClientProfile>();
        }

        private readonly string path;
        private Store store = new Store();

        public ClientProfiles(string filePath)
        {
            path = filePath;
            try
            {
                if (File.Exists(path)) store = JsonUtility.FromJson<Store>(File.ReadAllText(path)) ?? new Store();
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Client profiles could not be read; starting empty. {exception.Message}");
                store = new Store();
            }
            store.profiles.RemoveAll(profile => profile == null || profile.values == null || string.IsNullOrEmpty(profile.garment));
        }

        public static ClientProfiles Load() =>
            new ClientProfiles(Path.Combine(Application.persistentDataPath, "chalkless-clients.json"));

        public int Count => store.profiles.Count;
        public ClientProfile this[int index] => store.profiles[index];

        public string NextDefaultName()
        {
            int number = store.profiles.Count + 1;
            while (store.profiles.Exists(profile => profile.name == $"Client {number}")) number++;
            return $"Client {number}";
        }

        /// <summary>Saves or replaces the profile with the same name and garment, and moves it to the top.</summary>
        public void Save(string name, string garment, int[] values)
        {
            name = string.IsNullOrWhiteSpace(name) ? NextDefaultName() : name.Trim();
            store.profiles.RemoveAll(profile => profile.name == name && profile.garment == garment);
            store.profiles.Insert(0, new ClientProfile
            {
                name = name, garment = garment, values = (int[])values.Clone(), savedTicks = DateTime.UtcNow.Ticks
            });
            Write();
        }

        public void Delete(int index)
        {
            if (index < 0 || index >= store.profiles.Count) return;
            store.profiles.RemoveAt(index);
            Write();
        }

        private void Write()
        {
            try
            {
                File.WriteAllText(path, JsonUtility.ToJson(store, true));
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Client profiles could not be saved. {exception.Message}");
            }
        }
    }
}
