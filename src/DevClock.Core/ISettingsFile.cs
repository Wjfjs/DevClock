namespace DevClock.Core
{
    public interface ISettingsFile
    {
        /// <summary>파일이 없으면 null을 돌려준다.</summary>
        string? Read();
        void Write(string content);
        void Backup();
    }
}
