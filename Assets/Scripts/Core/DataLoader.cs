using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Loads JSON data files from Assets/Resources/Data. Pass the path without the "Data/" prefix
    /// and without the extension, for example Load&lt;ShopData&gt;("shop").
    /// Classes must be [Serializable] with public fields (JsonUtility rules).
    /// </summary>
    public static class DataLoader
    {
        /// <summary>Returns the raw text of a data file, or null if it does not exist.</summary>
        public static string LoadText(string path)
        {
            var asset = Resources.Load<TextAsset>("Data/" + path);
            if (asset == null)
            {
                Debug.LogWarning("DataLoader: missing data file Resources/Data/" + path);
                return null;
            }
            return asset.text;
        }

        /// <summary>Parses a data file into <typeparamref name="T"/>, or returns null.</summary>
        public static T Load<T>(string path) where T : class
        {
            string text = LoadText(path);
            if (string.IsNullOrEmpty(text)) return null;

            try
            {
                return JsonUtility.FromJson<T>(text);
            }
            catch (System.ArgumentException exception)
            {
                Debug.LogError("DataLoader: could not parse Resources/Data/" + path + ": " + exception.Message);
                return null;
            }
        }
    }
}
