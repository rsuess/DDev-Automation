using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Text.RegularExpressions;
using System.Windows.Input;

namespace DDev_Automation
{
    public partial class WSLInstanceSelector : Window
    {
        public string SelectedInstance { get; private set; }
        public string SelectedPath { get; private set; }

        private class DirectoryBrowserWindow : Window
        {
            private readonly TreeView folderTreeView;
            private readonly TextBlock currentPathTextBlock;
            private readonly string wslInstance;

            public string SelectedPath { get; private set; }

            public class FolderItem
            {
                public string Name { get; set; }
                public string FullPath { get; set; }
                public bool IsLoaded { get; set; }
            }

            public DirectoryBrowserWindow(string wslInstance)
            {
                this.wslInstance = wslInstance;
                Title = $"Select Folder - {wslInstance}";
                Width = 500;
                Height = 600;
                WindowStartupLocation = WindowStartupLocation.CenterOwner;

                var grid = new Grid
                {
                    Margin = new Thickness(10)
                };

                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

                currentPathTextBlock = new TextBlock
                {
                    Text = "Current Path: /",
                    Margin = new Thickness(0, 0, 0, 10),
                    TextWrapping = TextWrapping.Wrap
                };
                Grid.SetRow(currentPathTextBlock, 0);

                folderTreeView = new TreeView
                {
                    Margin = new Thickness(0, 0, 0, 10)
                };
                folderTreeView.SelectedItemChanged += FolderTreeView_SelectedItemChanged;
                Grid.SetRow(folderTreeView, 1);

                var buttonPanel = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right
                };
                var selectButton = new Button
                {
                    Content = "Select Folder",
                    Width = 100,
                    Height = 25,
                    Margin = new Thickness(0, 0, 10, 0)
                };
                selectButton.Click += SelectButton_Click;
                var cancelButton = new Button
                {
                    Content = "Cancel",
                    Width = 75,
                    Height = 25
                };
                cancelButton.Click += CancelButton_Click;
                buttonPanel.Children.Add(selectButton);
                buttonPanel.Children.Add(cancelButton);
                Grid.SetRow(buttonPanel, 2);

                grid.Children.Add(currentPathTextBlock);
                grid.Children.Add(folderTreeView);
                grid.Children.Add(buttonPanel);

                Content = grid;

                Loaded += (s, e) => InitializeRootFolder();
            }

            private string ExecuteWslCommand(string command)
            {
                try
                {
                    var process = new Process
                    {
                        StartInfo = new ProcessStartInfo
                        {
                            FileName = "wsl.exe",
                            Arguments = $"-d {wslInstance} {command}",
                            UseShellExecute = false,
                            RedirectStandardOutput = true,
                            RedirectStandardError = true,
                            CreateNoWindow = true,
                            // Change encoding to UTF8 for WSL output
                            StandardOutputEncoding = System.Text.Encoding.UTF8,
                            StandardErrorEncoding = System.Text.Encoding.UTF8
                        },
                        EnableRaisingEvents = true
                    };

                    string output = string.Empty;
                    string error = string.Empty;

                    using (process)
                    {
                        process.Start();

                        // Read the output synchronously to avoid encoding issues
                        output = process.StandardOutput.ReadToEnd();
                        error = process.StandardError.ReadToEnd();
                        process.WaitForExit();

                        if (!string.IsNullOrEmpty(error))
                        {
                            MessageBox.Show($"WSL Error: {error}", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                        }

                        // Clean up any potential BOM or invalid characters
                        if (!string.IsNullOrEmpty(output))
                        {
                            output = new string(output.Where(c => !char.IsControl(c) || c == '\n' || c == '\r').ToArray());
                        }
                    }

                    return output;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error executing WSL command: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    return string.Empty;
                }
            }

            private void InitializeRootFolder()
            {
                try
                {
                    var rootItem = new TreeViewItem
                    {
                        Header = "/",
                        IsExpanded = true
                    };
                    rootItem.Tag = new FolderItem { Name = "/", FullPath = "/" };
                    folderTreeView.Items.Add(rootItem);

                    string output = ExecuteWslCommand("ls -la /");
                    if (string.IsNullOrEmpty(output))
                    {
                        MessageBox.Show("No folders found in root directory", "Information", MessageBoxButton.OK, MessageBoxImage.Information);
                        return;
                    }

                    var folders = ParseFolderOutput(output, "/");
                    foreach (var folder in folders)
                    {
                        var treeItem = new TreeViewItem
                        {
                            Header = folder.Name,
                            Tag = folder
                        };
                        treeItem.Expanded += TreeViewItem_Expanded;
                        treeItem.Items.Add(new TreeViewItem()); // Dummy item
                        rootItem.Items.Add(treeItem);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error initializing root folder: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }

            private List<FolderItem> ParseFolderOutput(string output, string parentPath)
            {
                var folders = new List<FolderItem>();
                int lineCount = 0;
                foreach (var line in output.Split('\n'))
                {
                    lineCount++;
                    if (string.IsNullOrWhiteSpace(line) || line.StartsWith("total")) continue;

                    var match = Regex.Match(line, @"^([d-])(?:[rwx-]{9})\s+\d+\s+\w+\s+\w+\s+\d+\s+\w+\s+\d+\s+[\d:]+\s+(.+)$");
                    if (match.Success)
                    {
                        var isDirectory = match.Groups[1].Value == "d";
                        var name = match.Groups[2].Value.Trim();

                        if (isDirectory && name != "." && name != "..")
                        {
                            var fullPath = parentPath == "/" ? $"/{name}" : $"{parentPath}/{name}";
                            folders.Add(new FolderItem
                            {
                                Name = name,
                                FullPath = fullPath
                            });
                        }
                    }
                    else
                    {
                        //MessageBox.Show($"Failed to parse line {lineCount}: {line}", "Debug", MessageBoxButton.OK);
                    }
                }

                //MessageBox.Show($"Found {folders.Count} folders in {parentPath}", "Debug", MessageBoxButton.OK);
                return folders;
            }

            private void TreeViewItem_Expanded(object sender, RoutedEventArgs e)
            {
                var treeItem = (TreeViewItem)sender;
                if (!(treeItem.Tag is FolderItem folderItem))
                {
                    MessageBox.Show("TreeItem.Tag is not a FolderItem", "Debug", MessageBoxButton.OK);
                    return;
                }

                //MessageBox.Show($"Expanding folder: {folderItem.FullPath}", "Debug", MessageBoxButton.OK);

                // Only load if we haven't loaded this folder before
                if (treeItem.Items.Count == 1 && ((TreeViewItem)treeItem.Items[0]).Header == null)
                {
                    try
                    {
                        treeItem.Items.Clear();

                        string output = ExecuteWslCommand($"ls -la \"{folderItem.FullPath}\"");
                        if (string.IsNullOrEmpty(output))
                        {
                            MessageBox.Show("No output from ls command", "Debug", MessageBoxButton.OK);
                            return;
                        }

                        var folders = ParseFolderOutput(output, folderItem.FullPath);
                        foreach (var folder in folders)
                        {
                            var subTreeItem = new TreeViewItem
                            {
                                Header = folder.Name,
                                Tag = folder
                            };
                            subTreeItem.Expanded += TreeViewItem_Expanded;
                            subTreeItem.Items.Add(new TreeViewItem()); // Dummy item
                            treeItem.Items.Add(subTreeItem);
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error loading subfolders: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }

            private void FolderTreeView_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
            {
                if (folderTreeView.SelectedItem is TreeViewItem treeItem && treeItem.Tag is FolderItem folderItem)
                {
                    currentPathTextBlock.Text = $"Current Path: {folderItem.FullPath}";
                    SelectedPath = folderItem.FullPath;
                }
            }

            private void SelectButton_Click(object sender, RoutedEventArgs e)
            {
                if (string.IsNullOrEmpty(SelectedPath))
                {
                    MessageBox.Show("Please select a folder.", "Selection Required", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                DialogResult = true;
            }

            private void CancelButton_Click(object sender, RoutedEventArgs e)
            {
                DialogResult = false;
            }
        }

        public WSLInstanceSelector()
        {
            InitializeComponent();
            LoadWSLInstances();
        }

        private void LoadWSLInstances()
        {
            try
            {
                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "wsl.exe",
                        Arguments = "--list --verbose",
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true,
                        StandardOutputEncoding = System.Text.Encoding.Unicode,
                        StandardErrorEncoding = System.Text.Encoding.Unicode
                    }
                };

                process.Start();
                var output = process.StandardOutput.ReadToEnd();
                var error = process.StandardError.ReadToEnd();
                process.WaitForExit();

                var lines = output.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
                var startIndex = lines.Any(l => l.Contains("NAME")) ? 1 : 0;

                var instances = lines
                    .Skip(startIndex)
                    .Where(line => !string.IsNullOrWhiteSpace(line))
                    .Select(line =>
                    {
                        var trimmedLine = line.TrimStart('*', ' ');
                        var name = trimmedLine.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
                        return name;
                    })
                    .Where(name => !string.IsNullOrEmpty(name) && name != "Distributions:")
                    .ToList();

                if (!instances.Any())
                {
                    MessageBox.Show("No WSL instances found. Please make sure WSL is installed and at least one distribution is available.",
                                  "No WSL Instances",
                                  MessageBoxButton.OK,
                                  MessageBoxImage.Warning);
                    return;
                }

                wslInstancesComboBox.ItemsSource = instances;

                // Try to select the last used instance
                var lastInstance = App.LastWslInstance;
                if (!string.IsNullOrEmpty(lastInstance) && instances.Contains(lastInstance))
                {
                    wslInstancesComboBox.SelectedItem = lastInstance;
                }
                else
                {
                    wslInstancesComboBox.SelectedIndex = 0;
                }

                // Set the last used folder path if available
                if (!string.IsNullOrEmpty(App.LastWslFolder))
                {
                    selectedPathTextBox.Text = App.LastWslFolder;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading WSL instances: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void WslInstancesComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            selectedPathTextBox.Text = string.Empty;
        }

        private void BrowseButton_Click(object sender, RoutedEventArgs e)
        {
            if (wslInstancesComboBox.SelectedItem == null)
            {
                MessageBox.Show("Please select a WSL instance first.", "Selection Required", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var browser = new DirectoryBrowserWindow(wslInstancesComboBox.SelectedItem.ToString())
            {
                Owner = this
            };

            if (browser.ShowDialog() == true)
            {
                selectedPathTextBox.Text = browser.SelectedPath;
                
                // Save the selected path immediately
                App.LastWslFolder = browser.SelectedPath;
                App.LastWslInstance = wslInstancesComboBox.SelectedItem.ToString();
            }
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            if (wslInstancesComboBox.SelectedItem == null)
            {
                MessageBox.Show("Please select a WSL instance.", "Selection Required", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(selectedPathTextBox.Text))
            {
                MessageBox.Show("Please select a directory.", "Selection Required", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            SelectedInstance = wslInstancesComboBox.SelectedItem.ToString();
            SelectedPath = selectedPathTextBox.Text;

            // Save the selected values
            App.LastWslInstance = SelectedInstance;
            App.LastWslFolder = SelectedPath;

            DialogResult = true;
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}