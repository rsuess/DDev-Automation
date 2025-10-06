using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Windows;
using System.Linq;
using System.IO;
using System.Diagnostics;

namespace DDev_Automation
{
    public partial class ProjectConfigForm : Window
    {
        private bool _isNewProject;
        private DdevProject _existingProject;

        public ProjectConfigForm(DdevProject existingProject = null)
        {
            InitializeComponent();
            _isNewProject = existingProject == null;
            _existingProject = existingProject;

            if (!_isNewProject)
            {
                Title = "Edit DDEV Project";
                //adminSettingsGroup.Visibility = Visibility.Collapsed;
                LoadExistingProject(existingProject);
            }
            else
            {
                Title = "New DDEV Project";
                // Set some defaults
                projectTypeCombo.SelectedIndex = 0;
                phpVersionCombo.SelectedIndex = phpVersionCombo.Items.Count - 1; // Latest version
                webserverTypeCombo.SelectedIndex = 0;
                databaseTypeCombo.SelectedIndex = 0;
            }
        }

        private async void LoadExistingProject(DdevProject project)
        {
            if (project?.Config == null) return;

            // Set basic properties
            projectNameText.Text = project.Name;
            docRootText.Text = project.Config.docroot;

            // Set dropdown selections
            SetComboBoxSelection(projectTypeCombo, project.Config.type);
            SetComboBoxSelection(phpVersionCombo, project.Config.php_version);
            SetComboBoxSelection(webserverTypeCombo, project.Config.webserver_type);

            // Set database info
            if (project.Config.database != null)
            {
                SetComboBoxSelection(databaseTypeCombo, project.Config.database.type);
                databaseVersionText.Text = project.Config.database.version;
            }

            // Set other properties
            composerVersionText.Text = project.Config.composer_version;
            // Handle additional FQDNs safely
            var fqdns = project.Config.additional_fqdns ?? new List<string>();
            additionalFqdnsText.Text = string.Join("\n", fqdns);

            // Check for OpenSearch
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "wsl",
                    Arguments = $"cd '{project.FolderPath.Replace("\\", "/")}' && ddev get --list",
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using (var process = Process.Start(psi))
                {
                    if (process != null)
                    {
                        string output = await process.StandardOutput.ReadToEndAsync();
                        await process.WaitForExitAsync();
                        enableOpenSearchCheck.IsChecked = output.Contains("opensearch");
                        project.HasOpenSearch = output.Contains("opensearch");
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error checking OpenSearch status: {ex.Message}");
                enableOpenSearchCheck.IsChecked = false;
                project.HasOpenSearch = false;
            }

            // Disable project name editing for existing projects
            projectNameText.IsEnabled = false;
        }

        private void SetComboBoxSelection(System.Windows.Controls.ComboBox comboBox, string value)
        {
            if (string.IsNullOrEmpty(value)) return;

            foreach (var item in comboBox.Items)
            {
                if (item is System.Windows.Controls.ComboBoxItem comboItem && 
                    comboItem.Content.ToString().Equals(value, StringComparison.OrdinalIgnoreCase))
                {
                    comboBox.SelectedItem = item;
                    break;
                }
            }
        }

        private async void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateForm()) return;

            try
            {
                if (_isNewProject)
                {
                    CreateNewProject();
                }
                else
                {
                    UpdateExistingProject();
                }

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool ValidateForm()
        {
            if (string.IsNullOrWhiteSpace(projectNameText.Text))
            {
                MessageBox.Show("Project name is required.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            return true;
        }

        private async void CreateNewProject()
        {
            var projectType = ((System.Windows.Controls.ComboBoxItem)projectTypeCombo.SelectedItem).Content.ToString();
            var phpVersion = ((System.Windows.Controls.ComboBoxItem)phpVersionCombo.SelectedItem).Content.ToString();
            var webserverType = ((System.Windows.Controls.ComboBoxItem)webserverTypeCombo.SelectedItem).Content.ToString();
            var databaseType = ((System.Windows.Controls.ComboBoxItem)databaseTypeCombo.SelectedItem).Content.ToString();

            await Magento.CreateNew(
                projectType,
                System.IO.Path.Combine(App.LastWslFolder),
                projectNameText.Text,
                phpVersion,
                webserverType,
                additionalFqdnsText.Text,
                databaseType,
                databaseVersionText.Text,
                composerVersionText.Text,
                enableVarnishCheck.IsChecked ?? false,
                enableRabbitMqCheck.IsChecked ?? false,
                docRootText.Text
            );
        }

        private async void UpdateExistingProject()
        {
            if (_existingProject == null || string.IsNullOrEmpty(_existingProject.FolderPath))
            {
                MessageBox.Show("Invalid project state", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            try
            {
                var configPath = $"{_existingProject.FolderPath}/.ddev/config.yaml";
                var projectType = ((System.Windows.Controls.ComboBoxItem)projectTypeCombo.SelectedItem).Content.ToString();
                var phpVersion = ((System.Windows.Controls.ComboBoxItem)phpVersionCombo.SelectedItem).Content.ToString();
                var webserverType = ((System.Windows.Controls.ComboBoxItem)webserverTypeCombo.SelectedItem).Content.ToString();
                var databaseType = ((System.Windows.Controls.ComboBoxItem)databaseTypeCombo.SelectedItem).Content.ToString();

                // Build ddev config command
                string ddevConfigCmd = $"ddev config --project-type={projectType} " +
                    $"--php-version={phpVersion} " +
                    $"--webserver-type={webserverType} " +
                    $"--docroot={docRootText.Text}";

                if (!string.IsNullOrWhiteSpace(databaseType) && !string.IsNullOrWhiteSpace(databaseVersionText.Text))
                    ddevConfigCmd += $" --database={databaseType}:{databaseVersionText.Text}";
                
            

                if (!string.IsNullOrWhiteSpace(additionalFqdnsText.Text))
                    ddevConfigCmd += $" --additional-fqdns=\"{additionalFqdnsText.Text.Replace("\r\n", ",").Replace("\n", ",")}\"";

                if (!string.IsNullOrWhiteSpace(composerVersionText.Text))
                    ddevConfigCmd += $" --composer-version=\"{composerVersionText.Text.Replace("\r\n", ",").Replace("\n", ",")}\"";

                // Execute the command in WSL
                var psi = new ProcessStartInfo
                {
                    FileName = "wsl",
                    Arguments = $"cd '{_existingProject.FolderPath.Replace("\\", "/")}' && {ddevConfigCmd}",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using (var process = Process.Start(psi))
                {
                    if (process == null)
                        throw new Exception("Failed to start WSL process");

                    string output =  await process.StandardOutput.ReadToEndAsync();
                    string error = await process.StandardError.ReadToEndAsync();
                     process.WaitForExitAsync();

                    if (process.ExitCode != 0)
                    {
                        throw new Exception($"Error updating config: {error}");
                    }
                }

                // Handle Varnish and RabbitMQ addons
                 HandleAddon("ddev-addon-varnish", enableVarnishCheck.IsChecked ?? false);
                 HandleAddon("ddev-addon-rabbitmq", enableRabbitMqCheck.IsChecked ?? false);

                MessageBox.Show("Project configuration updated successfully.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error updating project: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                throw;
            }
        }

        private async Task HandleAddon(string addonName, bool shouldBeEnabled)
        {
            try
            {
                // Check if addon is currently installed
                var psi = new ProcessStartInfo
                {
                    FileName = "wsl",
                    Arguments = $"cd '{_existingProject.FolderPath.Replace("\\", "/")}' && ddev get --list",
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                bool isInstalled = false;
                using (var process = Process.Start(psi))
                {
                    string output = process.StandardOutput.ReadToEnd();
                    process.WaitForExit();
                    isInstalled = output.Contains(addonName);
                }

                if (shouldBeEnabled && !isInstalled)
                {
                    // Install addon
                    psi.Arguments = $"cd '{_existingProject.FolderPath.Replace("\\", "/")}' && ddev get ddev/{addonName}";
                    using (var process = Process.Start(psi))
                    {
                        await process.WaitForExitAsync();
                    }
                }
                else if (!shouldBeEnabled && isInstalled)
                {
                    // Remove addon
                    psi.Arguments = $"cd '{_existingProject.FolderPath.Replace("\\", "/")}' && ddev remove {addonName}";
                    using (var process = Process.Start(psi))
                    {
                        await process.WaitForExitAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error handling addon {addonName}: {ex.Message}");
                // Don't throw - we want to continue even if addon management fails
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}