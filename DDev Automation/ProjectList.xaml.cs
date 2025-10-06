using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using DDev_Automation.Models;
using DDev_Automation.Converters;

namespace DDev_Automation
{
    /// <summary>
    /// Interaction logic for ProjectList.xaml
    /// </summary>
    public partial class ProjectList : Window
    {
        private string selectedWslInstance;
        private string selectedWslPath;
        private ObservableCollection<DdevProject> projects;
        private DispatcherTimer statusTimer;
        private bool isCheckingStatus;

        public ProjectList()
        {
            InitializeComponent();
            projects = new ObservableCollection<DdevProject>();
            projectListView.ItemsSource = projects;
            
            // Initialize and start the status timer
            statusTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(30)
            };
            statusTimer.Tick += StatusTimer_Tick;
            statusTimer.Start();

            UpdateProjectInfo();
            ScanForDdevProjects();
        }

        private async void StatusTimer_Tick(object sender, EventArgs e)
        {
            if (isCheckingStatus) return;
            await UpdateProjectStatuses();
        }

        private async Task UpdateProjectStatuses()
        {
            if (string.IsNullOrEmpty(AppSettings.LastWslInstance) || !projects.Any())
                return;

            isCheckingStatus = true;
            try
            {
                foreach (var project in projects)
                {
                    await UpdateProjectStatus(project);
                }
            }
            finally
            {
                isCheckingStatus = false;
            }
        }

        private async Task UpdateProjectStatus(DdevProject project)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "wsl",
                    Arguments = $"-d {AppSettings.LastWslInstance} ddev describe {project.Name} --json-output",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using (var process = Process.Start(psi))
                {
                    if (process == null)
                    {
                        project.Status = "invalid";
                        return;
                    }

                    string output = await process.StandardOutput.ReadToEndAsync();
                    await process.WaitForExitAsync();

                    if (process.ExitCode != 0 || string.IsNullOrEmpty(output))
                    {
                        project.Status = "invalid";
                        return;
                    }

                    try
                    {
                        // Remove any leading/trailing whitespace and validate JSON
                        output = output.Trim();
                        if (!output.StartsWith("{") || !output.EndsWith("}"))
                        {
                            Debug.WriteLine($"Invalid JSON format for {project.Name}: {output}");
                            project.Status = "invalid";
                            return;
                        }

                        var options = new System.Text.Json.JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        };

                        var status = System.Text.Json.JsonSerializer.Deserialize<Models.DdevStatus>(output, options);
                        
                        if (status == null)
                        {
                            project.Status = "invalid";
                            return;
                        }

                        // Map the status
                        project.Status = status.raw.status.ToLower() switch
                        {
                            "running" => "running",
                            "stopped" => "stopped",
                            "paused" => "paused",
                            _ => "invalid"
                        };

                        Debug.WriteLine($"Project {project.Name} status updated to: {project.Status}");
                    }
                    catch (System.Text.Json.JsonException ex)
                    {
                        Debug.WriteLine($"JSON parsing error for {project.Name}: {ex.Message}");
                        Debug.WriteLine($"Raw output: {output}");
                        project.Status = "invalid";
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error checking status for {project.Name}: {ex.Message}");
                project.Status = "invalid";
            }
        }

        private void UpdateProjectInfo()
        {
            string wslInstance = AppSettings.LastWslInstance;
            string wslFolder = AppSettings.LastWslFolder;

            if (string.IsNullOrEmpty(wslInstance) || string.IsNullOrEmpty(wslFolder))
            {
                projectListView.Visibility = Visibility.Collapsed;
                projects.Clear();
            }
            else
            {
                projectListView.Visibility = Visibility.Visible;
                ScanForDdevProjects();
            }
        }

        private async void ScanForDdevProjects()
        {
            string wslInstance = AppSettings.LastWslInstance;
            string wslFolder = AppSettings.LastWslFolder;

            if (string.IsNullOrEmpty(wslInstance) || string.IsNullOrEmpty(wslFolder))
                return;

            try
            {
                var newProjects = new List<DdevProject>();
                
                using (var process = new Process())
                {
                    process.StartInfo = new ProcessStartInfo
                    {
                        FileName = "wsl.exe",
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true,
                        StandardOutputEncoding = System.Text.Encoding.UTF8,
                        StandardErrorEncoding = System.Text.Encoding.UTF8
                    };

                    // Get list of subdirectories in the WSL folder
                    process.StartInfo.Arguments = $"-d {wslInstance} ls -1 \"{wslFolder}\"";
                    process.Start();
                    var folderList = process.StandardOutput.ReadToEnd();
                    process.WaitForExit();

                    foreach (var folder in folderList.Split('\n', StringSplitOptions.RemoveEmptyEntries))
                    {
                        var folderPath = Path.Combine(wslFolder, folder.Trim());
                        folderPath = folderPath.Replace("\\", "/");
                        var configPath = $"{folderPath}/.ddev/config.yaml";

                        // Check if .ddev folder exists
                        process.StartInfo.Arguments = $"-d {wslInstance} test -d \"{folderPath}/.ddev\" && echo \"exists\"";
                        process.Start();
                        var hasDdev = process.StandardOutput.ReadToEnd().Trim() == "exists";
                        process.WaitForExit();

                        if (!hasDdev)
                            continue;

                        // Read config.yaml
                        process.StartInfo.Arguments = $"-d {wslInstance} cat \"{configPath}\"";
                        process.Start();
                        var configContent = process.StandardOutput.ReadToEnd();
                        process.WaitForExit();

                        if (string.IsNullOrEmpty(configContent))
                            continue;

                        // Save config to temp file for parsing
                        var tempConfigPath = Path.GetTempFileName();
                        File.WriteAllText(tempConfigPath, configContent);

                        var config = DdevConfig.LoadFromFile(tempConfigPath);
                        File.Delete(tempConfigPath);

                        if (config != null)
                        {
                            var project = new DdevProject
                            {
                                FolderPath = folderPath,
                                Name = folder.Trim(),
                                Config = config,
                                Status = "unknown"
                            };

                            // Check if OpenSearch is installed
                            process.StartInfo.Arguments = $"-d {wslInstance} cd '{folderPath}' && ddev add-on list --installed";
                            process.Start();
                            var addons = await process.StandardOutput.ReadToEndAsync();
                            await process.WaitForExitAsync();

                            project.HasOpenSearch = addons.Contains("opensearch");
                            
                            newProjects.Add(project);
                        }
                    }
                }

                // Update UI on the UI thread
                Dispatcher.Invoke(() =>
                {
                    projects.Clear();
                    foreach (var project in newProjects)
                    {
                        projects.Add(project);
                    }
                    projectListView.Visibility = projects.Any() ? Visibility.Visible : Visibility.Collapsed;

                    if (projects.Any())
                    {
                        Task.Run(() => UpdateProjectStatuses());
                    }
                });
            }
            catch (Exception ex)
            {
                Dispatcher.Invoke(() =>
                {
                    MessageBox.Show($"Error scanning for DDEV projects: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    projects.Clear();
                    projectListView.Visibility = Visibility.Collapsed;
                });
            }
        }

        private void ProjectFolder_Click(object sender, RoutedEventArgs e)
        {
            var wslSelector = new WSLInstanceSelector
            {
                Owner = this
            };

            if (wslSelector.ShowDialog() == true)
            {
                selectedWslInstance = wslSelector.SelectedInstance;
                selectedWslPath = wslSelector.SelectedPath;
                
                // Set the static properties
                AppSettings.LastWslInstance = selectedWslInstance;
                AppSettings.LastWslFolder = selectedWslPath;
                AppSettings.SaveSettings();

                UpdateProjectInfo();
            }
        }

        private void ProjectListView_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (projectListView.SelectedItem is DdevProject selectedProject)
            {
                var configForm = new ProjectConfigForm(selectedProject)
                {
                    Owner = this
                };

                if (configForm.ShowDialog() == true)
                {
                    ScanForDdevProjects();
                }
            }
        }

        private async void AddNewInstance_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(AppSettings.LastWslInstance) || string.IsNullOrEmpty(AppSettings.LastWslFolder))
            {
                MessageBox.Show("Please select a WSL instance and project folder first.", 
                              "Configuration Required", 
                              MessageBoxButton.OK, 
                              MessageBoxImage.Warning);
                return;
            }

            var configForm = new ProjectConfigForm
            {
                Owner = this
            };

            if (configForm.ShowDialog() == true)
            {
                try
                {
                    var projectType = ((ComboBoxItem)configForm.projectTypeCombo.SelectedItem).Content.ToString();
                    var handler = ProjectTypeHandlerFactory.GetHandler(projectType);

                    await handler.CreateNew(
                        projectType,
                        AppSettings.LastWslFolder,
                        configForm.projectNameText.Text,
                        ((ComboBoxItem)configForm.phpVersionCombo.SelectedItem).Content.ToString(),
                        ((ComboBoxItem)configForm.webserverTypeCombo.SelectedItem).Content.ToString(),
                        configForm.additionalFqdnsText.Text,
                        ((ComboBoxItem)configForm.databaseTypeCombo.SelectedItem).Content.ToString(),
                        configForm.databaseVersionText.Text,
                        configForm.composerVersionText.Text,
                        configForm.enableOpenSearchCheck.IsChecked ?? false,
                        configForm.enableVarnishCheck.IsChecked ?? false,
                        configForm.enableRabbitMqCheck.IsChecked ?? false,
                        configForm.docRootText.Text
                    );

                    ScanForDdevProjects();
                }
                catch (NotImplementedException niex)
                {
                    MessageBox.Show(niex.Message, "Not Implemented", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error creating project: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void OpenWebpage_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is DdevProject project)
            {
                try
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = "wsl",
                        Arguments = $"-d {AppSettings.LastWslInstance} ddev describe {project.Name} --json-output",
                        RedirectStandardOutput = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };

                    using (var process = Process.Start(psi))
                    {
                        if (process != null)
                        {
                            string output = process.StandardOutput.ReadToEnd();
                            process.WaitForExit();

                            if (!string.IsNullOrEmpty(output))
                            {
                                var options = new System.Text.Json.JsonSerializerOptions
                                {
                                    PropertyNameCaseInsensitive = true
                                };

                                var status = System.Text.Json.JsonSerializer.Deserialize<Models.DdevStatus>(output, options);
                                if (status?.HttpsUrl != null)
                                {
                                    Process.Start(new ProcessStartInfo
                                    {
                                        FileName = status.HttpsUrl,
                                        UseShellExecute = true
                                    });
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error opening webpage: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private async void OpenHeidiSQL_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is DdevProject project)
            {
                try
                {
                    // First, verify Docker is available and running in WSL
                    var dockerPsi = new ProcessStartInfo
                    {
                        FileName = "wsl",
                        Arguments = $"-d {AppSettings.LastWslInstance} docker ps",
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        StandardOutputEncoding = System.Text.Encoding.UTF8,
                        StandardErrorEncoding = System.Text.Encoding.UTF8
                    };

                    using (var dockerProcess = Process.Start(dockerPsi))
                    {
                        if (dockerProcess != null)
                        {
                            var dockerErr = await dockerProcess.StandardError.ReadToEndAsync();
                            await dockerProcess.WaitForExitAsync();

                            if (dockerProcess.ExitCode != 0)
                            {
                                MessageBox.Show("Docker is not running or not accessible. Please ensure Docker Desktop is running.",
                                                "Docker Not Available",
                                                MessageBoxButton.OK,
                                                MessageBoxImage.Warning);
                                return;
                            }
                        }
                    }

                    // Safely quote the WSL path for bash -lc
                    var escapedPath = EscapeForSingleQuotes(project.FolderPath);
                    var psi = new ProcessStartInfo
                    {
                        FileName = "wsl",
                        Arguments = $"-d {AppSettings.LastWslInstance} bash -lc \"cd '{escapedPath}' && ddev heidisql\"",
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        StandardOutputEncoding = System.Text.Encoding.UTF8,
                        StandardErrorEncoding = System.Text.Encoding.UTF8
                    };

                    using var heidiProcess = Process.Start(psi);
                    if (heidiProcess != null)
                    {
                        var output = await heidiProcess.StandardOutput.ReadToEndAsync();
                        var error = await heidiProcess.StandardError.ReadToEndAsync();
                        await heidiProcess.WaitForExitAsync();

                        if (heidiProcess.ExitCode != 0)
                        {
                            Debug.WriteLine($"HeidiSQL command failed. Exit code: {heidiProcess.ExitCode}");
                            Debug.WriteLine($"Error output: {error}");
                            Debug.WriteLine($"Standard output: {output}");

                            if (error.Contains("Docker") || error.Contains("docker"))
                            {
                                MessageBox.Show("Docker is not properly configured. Please ensure Docker Desktop is running and properly integrated with WSL.",
                                                "Docker Error",
                                                MessageBoxButton.OK,
                                                MessageBoxImage.Warning);
                            }
                            else
                            {
                                MessageBox.Show($"Error launching HeidiSQL: {error}",
                                                "Error",
                                                MessageBoxButton.OK,
                                                MessageBoxImage.Error);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Exception in OpenHeidiSQL_Click: {ex}");
                    MessageBox.Show($"Error launching HeidiSQL: {ex.Message}",
                                    "Error",
                                    MessageBoxButton.OK,
                                    MessageBoxImage.Error);
                }
            
            }
        }

        private void OpenConfigEditor_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is DdevProject project)
            {
                try
                {
                    var configPath = $"{project.FolderPath}/.ddev/config.yaml";
                    var psi = new ProcessStartInfo
                    {
                        FileName = "wsl",
                        Arguments = $"-d {AppSettings.LastWslInstance} xdg-open '{configPath}'",
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };

                    using var process = Process.Start(psi);
                    if (process != null)
                    {
                        process.WaitForExit();
                        if (process.ExitCode != 0)
                        {
                            var error = process.StandardError.ReadToEnd();
                            MessageBox.Show($"Error opening config file: {error}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error opening config file: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private async void StartStop_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is DdevProject project)
            {
                try
                {
                    bool isRunning = project.Status.ToLower() == "running";
                    
                    if (isRunning)
                    {
                        // Show confirmation dialog for stopping
                        var result = MessageBox.Show(
                            $"Are you sure you want to stop the DDEV instance '{project.Name}'?",
                            "Confirm Stop",
                            MessageBoxButton.YesNo,
                            MessageBoxImage.Question);

                        if (result != MessageBoxResult.Yes)
                            return;
                    }

                    var action = isRunning ? "stop" : "start";

                    // Use bash -lc with safely single-quoted path to prevent EOF errors
                    var escapedPath = EscapeForSingleQuotes(project.FolderPath);
                    var psi = new ProcessStartInfo
                    {
                        FileName = "wsl",
                        Arguments = $"-d {AppSettings.LastWslInstance} bash -lc \"cd '{escapedPath}' && ddev {action}\"",
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        StandardOutputEncoding = System.Text.Encoding.UTF8,
                        StandardErrorEncoding = System.Text.Encoding.UTF8
                    };

                    using var process = Process.Start(psi);
                    if (process != null)
                    {
                        var stdOut = await process.StandardOutput.ReadToEndAsync();
                        var error = await process.StandardError.ReadToEndAsync();
                        await process.WaitForExitAsync();

                        if (process.ExitCode != 0)
                        {
                            Debug.WriteLine($"ddev {action} failed. Exit code: {process.ExitCode}");
                            Debug.WriteLine($"STDOUT: {stdOut}");
                            Debug.WriteLine($"STDERR: {error}");
                            MessageBox.Show($"Error {action}ing DDEV instance: {error}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                            return;
                        }

                        // Update the project status
                        await UpdateProjectStatus(project);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error controlling DDEV instance: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            statusTimer.Stop();
            base.OnClosed(e);
        }

        private static string EscapeForSingleQuotes(string input)
        {
            return input?.Replace("'", "'\"'\"'");
        }
    }
}