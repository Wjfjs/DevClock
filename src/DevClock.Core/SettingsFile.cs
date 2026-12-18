using System.IO;

namespace DevClock.Core
{
    public sealed class SettingsFile : ISettingsFile
    {
        private readonly string _path;

        public SettingsFile(string path) => _path = path;

        public string? Read() => File.Exists(_path) ? File.ReadAllText(_path) : null;

        /// <summary>저장 중 꺼져도 원본이 깨지지 않도록, 임시 파일에 쓴 뒤 교체한다.</summary>
        public void Write(string content)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            var temporary = _path + ".tmp";
            File.WriteAllText(temporary, content);
            if (File.Exists(_path)) File.Replace(temporary, _path, null);
            else File.Move(temporary, _path);
        }

        public void Backup()
        {
            if (File.Exists(_path)) File.Copy(_path, Path.ChangeExtension(_path, ".backup.json"), overwrite: true);
        }
    }
}
