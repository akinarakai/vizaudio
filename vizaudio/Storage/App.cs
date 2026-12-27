namespace vizaudio.Storage
{
    public static class App
    {
        private static readonly string FolderPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "vizaudio");

        public static string GetPath(string fileName) => Path.Combine(FolderPath, fileName);
    }
}