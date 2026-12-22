using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace ParticleOnTextCursor
{
    /// <summary>
    /// Проверка новых версий и самообновление из GitHub Releases.
    /// Релиз должен содержать файл-ассет ParticleOnTextCursor.exe.
    /// </summary>
    public static class Updater
    {
        private const string Repo = "shhuzen/ParticleOnTextCursor";
        private const string LatestApiUrl = "https://api.github.com/repos/" + Repo + "/releases/latest";
        private const string UserAgent = "ParticleOnTextCursor-Updater";

        static Updater()
        {
            try
            {
                // .NET 4.5.2 по умолчанию не включает TLS 1.2, а api.github.com отдаёт только его.
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            }
            catch
            {
            }
        }

        public static Version CurrentVersion
        {
            get
            {
                try
                {
                    Version assembly = Assembly.GetExecutingAssembly().GetName().Version;
                    if (assembly != null)
                    {
                        return assembly;
                    }
                }
                catch
                {
                }
                return new Version(0, 0, 0);
            }
        }

        public class UpdateInfo
        {
            public string TagName;
            public string ReleaseUrl;
            public string DownloadUrl;
            public Version Version;

            public string VersionText
            {
                get { return Version != null ? Version.ToString() : TagName; }
            }
        }

        /// <summary>Возвращает информацию о свежем релизе, если он новее текущей версии; иначе null.</summary>
        public static UpdateInfo CheckForUpdate()
        {
            string json = HttpGet(LatestApiUrl);
            UpdateInfo info = ParseRelease(json);
            if (info == null || info.Version == null)
            {
                return null;
            }
            return info.Version > CurrentVersion ? info : null;
        }

        /// <summary>Запуск в фоне с вопросом владельцу и установкой при согласии. Ошибки - тихо.</summary>
        /// <param name="ui">Форма для маршалинга диалогов в UI-поток.</param>
        /// <param name="notify">Колбэк всплывающих уведомлений (заголовок, текст); может быть null.</param>
        public static void CheckOnStartupAsync(Control ui, Action<string, string> notify)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    UpdateInfo info = CheckForUpdate();
                    if (info == null || !ui.IsHandleCreated)
                    {
                        return;
                    }

                    ui.BeginInvoke((Action)delegate
                    {
                        try
                        {
                            string text = string.Format(
                                "Доступна новая версия {0} (у вас {1}).{2}{2}Скачать и установить сейчас?",
                                info.VersionText, CurrentVersion.ToString(), Environment.NewLine);
                            DialogResult answer = MessageBox.Show(ui, text, "Обновление ParticleOnTextCursor",
                                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                            if (answer != DialogResult.Yes)
                            {
                                return;
                            }

                            Notify(notify, "Обновление", "Скачиваю версию " + info.VersionText + "...");
                            ThreadPool.QueueUserWorkItem(delegate
                            {
                                try
                                {
                                    string file = DownloadAsset(info);
                                    ApplyUpdate(file, ui);
                                }
                                catch
                                {
                                    Notify(notify, "Обновление", "Не удалось скачать обновление. Попробуйте позже.");
                                }
                            });
                        }
                        catch
                        {
                        }
                    });
                }
                catch
                {
                }
            });
        }

        /// <summary>Скачивает exe-ассет релиза во временную папку рядом с программой, возвращает путь.</summary>
        public static string DownloadAsset(UpdateInfo info)
        {
            string exePath = Application.ExecutablePath;
            string tempFile = exePath + ".update";

            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(info.DownloadUrl);
            request.UserAgent = UserAgent;
            request.Timeout = 120000;
            request.ReadWriteTimeout = 120000;

            using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
            using (Stream source = response.GetResponseStream())
            using (FileStream target = new FileStream(tempFile, FileMode.Create, FileAccess.Write))
            {
                byte[] buffer = new byte[65536];
                int read;
                while ((read = source.Read(buffer, 0, buffer.Length)) > 0)
                {
                    target.Write(buffer, 0, read);
                }
            }
            return tempFile;
        }

        /// <summary>
        /// Подменяет запущенный exe скачанным и перезапускает программу.
        /// Работающий exe можно переименовать, поэтому файл-апдейтер не нужен.
        /// </summary>
        public static void ApplyUpdate(string downloadedFile, Control ui)
        {
            string exePath = Application.ExecutablePath;
            if (string.Equals(downloadedFile, exePath, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Update file matches running exe");
            }

            string oldFile = exePath + ".old";
            if (File.Exists(oldFile))
            {
                File.Delete(oldFile);
            }

            File.Move(exePath, oldFile);
            try
            {
                File.Move(downloadedFile, exePath);
            }
            catch
            {
                // Откат, чтобы программа не осталась без exe.
                File.Move(oldFile, exePath);
                throw;
            }

            Process.Start(exePath, "--updated");

            ui.BeginInvoke((Action)delegate
            {
                Application.Exit();
            });
        }

        /// <summary>Удаляет .old от прошлого обновления (вызывать после захвата мьютекса).</summary>
        public static void CleanupOldFiles()
        {
            try
            {
                string oldFile = Application.ExecutablePath + ".old";
                if (File.Exists(oldFile))
                {
                    File.Delete(oldFile);
                }
                string updateFile = Application.ExecutablePath + ".update";
                if (File.Exists(updateFile))
                {
                    File.Delete(updateFile);
                }
            }
            catch
            {
            }
        }

        private static UpdateInfo ParseRelease(string json)
        {
            var serializer = new JavaScriptSerializer();
            Dictionary<string, object> release = serializer.Deserialize<Dictionary<string, object>>(json);
            if (release == null || !release.ContainsKey("tag_name"))
            {
                return null;
            }

            var info = new UpdateInfo();
            info.TagName = Convert.ToString(release["tag_name"]);
            if (release.ContainsKey("html_url"))
            {
                info.ReleaseUrl = Convert.ToString(release["html_url"]);
            }

            try
            {
                info.Version = new Version(info.TagName.TrimStart('v', 'V'));
            }
            catch
            {
                info.Version = null;
            }

            object assetsRaw;
            if (release.TryGetValue("assets", out assetsRaw) && assetsRaw is IEnumerable<object>)
            {
                foreach (object assetRaw in (IEnumerable<object>)assetsRaw)
                {
                    Dictionary<string, object> asset = assetRaw as Dictionary<string, object>;
                    if (asset == null)
                    {
                        continue;
                    }

                    string name = asset.ContainsKey("name") ? Convert.ToString(asset["name"]) : null;
                    string url = asset.ContainsKey("browser_download_url") ? Convert.ToString(asset["browser_download_url"]) : null;
                    if (name != null && url != null && name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    {
                        info.DownloadUrl = url;
                        break;
                    }
                }
            }

            return info;
        }

        private static void Notify(Action<string, string> notify, string title, string text)
        {
            try
            {
                if (notify != null)
                {
                    notify(title, text);
                }
            }
            catch
            {
            }
        }

        private static string HttpGet(string url)
        {
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
            request.UserAgent = UserAgent;
            request.Accept = "application/vnd.github+json";
            request.Timeout = 15000;
            request.ReadWriteTimeout = 15000;

            using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
            using (Stream source = response.GetResponseStream())
            using (var reader = new StreamReader(source))
            {
                return reader.ReadToEnd();
            }
        }
    }
}
