using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;

namespace DDev_Automation.Models
{
    public class MagentoHandler : ProjectTypeHandler
    {
        public override async Task CreateNew(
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
            bool enableOpenSearch,
            string docroot
            )
        {
            // Sanitize the project name for folder creation
            string safeFolderName = SanitizeFolderName(projectName);
            string newPath = Path.Combine(projectDirectory, safeFolderName);

            // Check if folder already exists
            if (Directory.Exists(newPath))
            {
                MessageBox.Show($"Project folder already exists: {newPath}", 
                              "Folder Exists", 
                              MessageBoxButton.OK, 
                              MessageBoxImage.Warning);
                return;
            }

            try
            {
                // Create the project directory
                Directory.CreateDirectory(newPath);

                // Build ddev config command
                string ddevConfigCmd = $"ddev config " +
                    $"--project-type={projectType} " +
                    $"--php-version={phpVersion} " +
                    $"--webserver-type={webserverType} " +
                    $"--docroot={docroot} " +
                    $"--project-name={safeFolderName}";

                if (!string.IsNullOrWhiteSpace(databaseType) && !string.IsNullOrWhiteSpace(databaseVersion))
                    ddevConfigCmd += $" --database={databaseType}:{databaseVersion}";

                if (!string.IsNullOrWhiteSpace(additionalFqdns))
                    ddevConfigCmd += $" --additional-fqdns=\"{additionalFqdns.Replace("\r\n", ",").Replace("\n", ",")}\"";

                if (!string.IsNullOrWhiteSpace(composerVersion))
                    ddevConfigCmd += $" --composer-version={composerVersion}";

                // Execute ddev config command
                await RunWslCommand(newPath, ddevConfigCmd);

                // Enable OpenSearch if selected
                if (enableOpenSearch)
                    await RunWslCommand(newPath, "ddev get ddev/ddev-opensearch && ddev opensearch install");

                // Enable Varnish if selected
                if (enableVarnish)
                    await RunWslCommand(newPath, "ddev get ddev/ddev-addon-varnish");

                // Enable RabbitMQ if selected
                if (enableRabbitMq)
                    await RunWslCommand(newPath, "ddev get ddev/ddev-addon-rabbitmq");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error creating project: {ex.Message}", 
                              "Error", 
                              MessageBoxButton.OK, 
                              MessageBoxImage.Error);
                
                // Try to clean up the folder if creation failed
                if (Directory.Exists(newPath))
                {
                    try
                    {
                        Directory.Delete(newPath, true);
                    }
                    catch
                    {
                        // Ignore cleanup errors
                    }
                }
                throw;
            }
        }

        private async Task RunWslCommand(string workingDir, string command)
        {
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "wsl",
                Arguments = $"cd '{workingDir.Replace("\\", "/")}' && {command}",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = System.Diagnostics.Process.Start(psi);
            if (process == null)
                throw new Exception("Failed to start WSL process");

            string output = await process.StandardOutput.ReadToEndAsync();
            string error = await process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();

            if (process.ExitCode != 0)
                throw new Exception($"Command failed: {error}");
        }
    }
}