using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DDev_Automation.Models;

namespace DDev_Automation
{
    class Magento
    {
        public static async Task CreateNew(
           string projectType,
           string projectDirectory,
           string projectName,
           string phpVersion,
           string webserverType,
           string additionalFqdns,
           string databaseType,
           string databaseVersion,
           string composerVersion,
           bool enableVarnish,
           bool enableRabbitMq,
           string docroot

       )
        {
            if (string.IsNullOrWhiteSpace(projectDirectory) || string.IsNullOrWhiteSpace(projectName))
                throw new ArgumentException("Project directory and name are required.");
            string newPath = Path.Combine(projectDirectory, projectName);
            if (!Directory.Exists(newPath))
            {
                Directory.CreateDirectory(newPath);
            }

            // Build ddev config command
            string ddevConfigCmd = $"ddev config --project-type=magento2 --php-version={phpVersion} --webserver-type={webserverType} --docroot={docroot} --project-name={projectName}";
            if (!string.IsNullOrWhiteSpace(additionalFqdns))
                ddevConfigCmd += $" --additional-fqdns=\"{additionalFqdns.Replace("\n", ",").Replace("\r", "")}\"";
            if (!string.IsNullOrWhiteSpace(databaseType))
                ddevConfigCmd += $" --database={databaseType}";
            // Run ddev config
            await RunWslCommand(newPath, ddevConfigCmd);

            // Optionally set composer version
            if (!string.IsNullOrWhiteSpace(composerVersion))
            {
                await RunWslCommand(newPath, $"ddev composer self-update {composerVersion}");
            }

            // Enable Varnish and RabbitMQ if selected
            if (enableVarnish)
                await RunWslCommand(newPath, "ddev get ddev/ddev-addon-varnish");
            if (enableRabbitMq)
                await RunWslCommand(newPath, "ddev get ddev/ddev-addon-rabbitmq");

        }

        private static async Task RunWslCommand(string workingDir, string command)
        {
            var psi = new ProcessStartInfo
            {
                FileName = "wsl",
                Arguments = $"cd '{workingDir.Replace("\\", "/")}' && {command}",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using (var process = Process.Start(psi))
            {
                await process.StandardOutput.ReadToEndAsync();
                await process.StandardError.ReadToEndAsync();
                process.WaitForExit();
            }
        }

        // New method to get project info for Magento projects (moved logic from MainWindow.GetProjectInfo)
        public static ProjectInfo GetProjectInfo(string wslPath, string folderName)
        {
            string configPath = wslPath.TrimEnd('/') + "/" + folderName + "/.ddev/config.yaml";
            string projectName = "", projectType = "", phpVersion = "", dbType = "", dbVersion = "", composerVersion = "";
            bool projectTypeSet = false;
            bool inDbSection = false;
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "wsl",
                    Arguments = $"cat '{configPath}'",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using (var process = Process.Start(psi))
                {
                    string output = process.StandardOutput.ReadToEnd();
                    process.WaitForExit();
                    var lines = output.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (var line in lines)
                    {
                        var trimmed = line.TrimStart();
                        if (trimmed.StartsWith("name:")) projectName = trimmed.Split(':', 2)[1].Trim();
                        if (!projectTypeSet && trimmed.StartsWith("type:")) { projectType = trimmed.Split(':', 2)[1].Trim(); projectTypeSet = true; }
                        if (trimmed.StartsWith("php_version:")) phpVersion = trimmed.Split(':', 2)[1].Trim();
                        if (trimmed.StartsWith("database:")) dbType = trimmed.Split(':', 2)[1].Trim();
                        if (trimmed.StartsWith("composer_version:")) composerVersion = trimmed.Split(':', 2)[1].Trim();
                        // Handle nested db: section
                        if (trimmed.StartsWith("db:")) { inDbSection = true; continue; }
                        if (inDbSection)
                        {
                            if (trimmed.StartsWith("type:")) dbType = trimmed.Split(':', 2)[1].Trim();
                            if (trimmed.StartsWith("version:")) dbVersion = trimmed.Split(':', 2)[1].Trim();
                            // End of db section if indentation is 0 or line is not indented
                            if (!line.StartsWith(" ") && !line.StartsWith("\t")) inDbSection = false;
                        }
                        else
                        {
                            if (trimmed.StartsWith("version:") && string.IsNullOrEmpty(dbVersion)) dbVersion = trimmed.Split(':', 2)[1].Trim();
                        }
                    }
                }
            }
            catch { /* ignore errors, just show blank fields */ }
            return new ProjectInfo
            {
                Folder = folderName,
                ProjectName = projectName,
                ProjectType = projectType,
                PhpVersion = phpVersion,
                DatabaseType = dbType,
                DatabaseVersion = dbVersion,
                ComposerVersion = composerVersion,
                Status = "invalid" // Set default status
            };
        }
    
    }
}
