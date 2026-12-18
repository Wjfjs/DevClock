using System;

namespace DevClock.Core
{
    public static class SettingsLoader
    {
        /// <summary>설정을 읽는다. 어떤 문제가 있어도 쓸 수 있는 설정을 돌려준다.</summary>
        public static AppSettings Load(ISettingsFile file, Action<Exception> onError)
        {
            try
            {
                var json = file.Read();
                if (json == null) return new AppSettings();

                var settings = SettingsJson.Read(json, out var isNewer);
                if (isNewer) TryBackup(file, onError);
                return settings;
            }
            catch (Exception error)
            {
                onError(error);
                TryBackup(file, onError);
                return new AppSettings();
            }
        }

        private static void TryBackup(ISettingsFile file, Action<Exception> onError)
        {
            try
            {
                file.Backup();
            }
            catch (Exception error)
            {
                onError(error);
            }
        }
    }
}
