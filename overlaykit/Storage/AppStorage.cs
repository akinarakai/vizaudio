using System.Text.Json;
using System.Text.Json.Serialization;

namespace overlaykit.Storage
{
    public static class AppStorage
    {
        private static readonly JsonSerializerOptions Options = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() }
        };

        public static T Load<T>(string filePath) where T : new()
        {
            bool created = false;
            T result;

            try
            {
                if (!File.Exists(filePath))
                {
                    result = new T();
                    created = true;
                }
                else
                {
                    var json = File.ReadAllText(filePath);
                    result = JsonSerializer.Deserialize<T>(json, Options) ?? new T();
                }
            }
            catch
            {
                result = new T();
            }

            if (result is IClampable c)
                c.Clamp();

            if (created)
                Save(result, filePath);

            return result;
        }

        public static void Save<T>(T file, string filePath)
        {
            var directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var json = JsonSerializer.Serialize(file, Options);
            File.WriteAllText(filePath, json);
        }
    }
}