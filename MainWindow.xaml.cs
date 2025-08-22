using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Text.RegularExpressions;

namespace WpfPatcher
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            // Enable process button only when all fields are filled
            FindTextBox.TextChanged += UpdateProcessButtonState;
            ReplaceTextBox.TextChanged += UpdateProcessButtonState;
            FolderPathTextBox.TextChanged += UpdateProcessButtonState;

            // Initialize function description
            UpdateFunctionDescription();
        }

        private void UpdateProcessButtonState(object sender, TextChangedEventArgs e)
        {
            ProcessButton.IsEnabled = !string.IsNullOrEmpty(FolderPathTextBox.Text) &&
                                     !string.IsNullOrEmpty(FindTextBox.Text) &&
                                     !string.IsNullOrEmpty(ReplaceTextBox.Text);
        }

        private void BrowseButton_Click(object sender, RoutedEventArgs e)
        {
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Select folder to search for files";
                dialog.ShowNewFolderButton = false;

                if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    FolderPathTextBox.Text = dialog.SelectedPath;
                }
            }
        }

        private void FunctionComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateFunctionDescription();
        }

        private void UpdateFunctionDescription()
        {
            // Check if the TextBlock exists to prevent null reference errors
            if (FunctionDescriptionText == null)
            {
                // Try to find it if it wasn't initialized properly
                FunctionDescriptionText = FindName("FunctionDescriptionText") as TextBlock;
                if (FunctionDescriptionText == null)
                {
                    // If still not found, show a message and return
                    System.Diagnostics.Debug.WriteLine("FunctionDescriptionText not found in XAML");
                    return;
                }
            }

            string[] descriptions = {
        "Basic text replacement function. Replaces all occurrences of the text.",
        "Case-sensitive text replacement. Only replaces exact case matches.",
        "Whole word replacement. Replaces only complete words, not partial matches.",
        "Regex pattern replacement. Uses regular expressions for advanced patterns.",
        "Multi-line replacement. Handles text spanning multiple lines.",
        "XML tag replacement. Specialized for XML/XAML tag content replacement.",
        "C# method replacement. Specifically for C# method signatures and calls.",
        "Namespace replacement. For replacing namespace declarations and usings.",
        "Custom pattern replacement. Advanced pattern matching with custom rules."
    };

            if (FunctionComboBox.SelectedIndex >= 0 && FunctionComboBox.SelectedIndex < descriptions.Length)
            {
                FunctionDescriptionText.Text = descriptions[FunctionComboBox.SelectedIndex];
            }
        }

        private async void ProcessButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Disable UI during processing
                SetUiEnabled(false);
                StatusListBox.Items.Clear();

                string folderPath = FolderPathTextBox.Text;
                string searchText = FindTextBox.Text;
                string replaceText = ReplaceTextBox.Text;
                int functionIndex = FunctionComboBox.SelectedIndex;

                if (!Directory.Exists(folderPath))
                {
                    AddStatusMessage("Error: Selected folder does not exist.");
                    return;
                }

                // Determine file patterns based on selection
                List<string> filePatterns = new List<string>();
                switch (FileTypeComboBox.SelectedIndex)
                {
                    case 0: // XAML Files
                        filePatterns.Add("*.xaml");
                        break;
                    case 1: // C# Files
                        filePatterns.Add("*.xaml.cs");
                        break;
                    case 2: // All Supported Types
                        filePatterns.Add("*.xaml");
                        filePatterns.Add("*.xaml.cs");
                        break;
                }

                // Get all files matching patterns
                List<string> files = new List<string>();
                foreach (string pattern in filePatterns)
                {
                    try
                    {
                        files.AddRange(Directory.GetFiles(folderPath, pattern, SearchOption.AllDirectories));
                    }
                    catch (Exception ex)
                    {
                        AddStatusMessage($"Error searching for {pattern} files: {ex.Message}");
                    }
                }

                if (files.Count == 0)
                {
                    AddStatusMessage("No files found matching the selected file types.");
                    return;
                }

                AddStatusMessage($"Found {files.Count} files to process with Function {functionIndex + 1}.");

                // Setup progress bar
                ProgressBar.Maximum = files.Count;
                ProgressBar.Value = 0;

                // Process files asynchronously
                int processedCount = 0;
                int replacementCount = 0;
                int errorCount = 0;

                await Task.Run(() =>
                {
                    foreach (string file in files)
                    {
                        // Process on UI thread to update progress
                        Dispatcher.Invoke(() =>
                        {
                            ProgressBar.Value++;
                            StatusTextBlock.Text = $"Processing: {Path.GetFileName(file)}";
                        });

                        try
                        {
                            string fileExtension = Path.GetExtension(file).ToLower();
                            int fileReplacements = ProcessFileWithFunction(file, searchText, replaceText, fileExtension, functionIndex);
                            replacementCount += fileReplacements;

                            Dispatcher.Invoke(() =>
                            {
                                if (fileReplacements > 0)
                                {
                                    AddStatusMessage($"✓ {Path.GetFileName(file)}: {fileReplacements} replacements made (F{functionIndex + 1})");
                                }
                                else
                                {
                                    AddStatusMessage($"○ {Path.GetFileName(file)}: No replacements needed");
                                }
                            });
                        }
                        catch (Exception ex)
                        {
                            errorCount++;
                            Dispatcher.Invoke(() =>
                            {
                                AddStatusMessage($"✗ ERROR processing {Path.GetFileName(file)}: {ex.Message}");
                            });
                        }

                        processedCount++;
                    }
                });

                AddStatusMessage($"Processing complete. {replacementCount} replacements in {processedCount} files. {errorCount} errors.");
                StatusTextBlock.Text = "Ready";
            }
            catch (Exception ex)
            {
                AddStatusMessage($"Fatal error: {ex.Message}");
            }
            finally
            {
                SetUiEnabled(true);
            }
        }

        private int ProcessFileWithFunction(string filePath, string searchText, string replaceText, string fileType, int functionIndex)
        {
            // Check if file is read-only
            FileAttributes attributes = File.GetAttributes(filePath);
            if ((attributes & FileAttributes.ReadOnly) == FileAttributes.ReadOnly)
            {
                throw new Exception("File is read-only");
            }

            string content = File.ReadAllText(filePath, Encoding.UTF8);
            string originalContent = content;

            // Call the appropriate replacement function
            switch (functionIndex)
            {
                case 0:
                    content = ReplaceFunction_1(content, searchText, replaceText, fileType);
                    break;
                case 1:
                    content = ReplaceFunction_2(content, searchText, replaceText, fileType);
                    break;
                case 2:
                    content = ReplaceFunction_3(content, searchText, replaceText, fileType);
                    break;
                case 3:
                    content = ReplaceFunction_4(content, searchText, replaceText, fileType);
                    break;
                case 4:
                    content = ReplaceFunction_5(content, searchText, replaceText, fileType);
                    break;
                case 5:
                    content = ReplaceFunction_6(content, searchText, replaceText, fileType);
                    break;
                case 6:
                    content = ReplaceFunction_7(content, searchText, replaceText, fileType);
                    break;
                case 7:
                    content = ReplaceFunction_8(content, searchText, replaceText, fileType);
                    break;
                case 8:
                    content = ReplaceFunction_9(content, searchText, replaceText, fileType);
                    break;
                default:
                    content = ReplaceFunction_1(content, searchText, replaceText, fileType);
                    break;
            }

            int replacementCount = 0;
            if (content != originalContent)
            {
                // Count replacements by comparing original and modified content
                replacementCount = CountReplacements(originalContent, content, searchText);

                // Create backup before modifying
                string backupPath = filePath + ".backup";
                if (!File.Exists(backupPath))
                {
                    File.Copy(filePath, backupPath);
                }

                File.WriteAllText(filePath, content, Encoding.UTF8);
            }

            return replacementCount;
        }

        private int CountReplacements(string original, string modified, string searchText)
        {
            // Simple way to count replacements - can be enhanced
            int count = 0;
            int index = 0;
            while ((index = original.IndexOf(searchText, index, StringComparison.Ordinal)) != -1)
            {
                count++;
                index += searchText.Length;
            }
            return count;
        }

        // ========== REPLACEMENT FUNCTIONS ==========

        private string ReplaceFunction_1(string content, string textToReplace, string replaceWith, string fileType)
        {
            // Basic text replacement
            return content.Replace(textToReplace, replaceWith);
        }

        private string ReplaceFunction_2(string content, string textToReplace, string replaceWith, string fileType)
        {
            // Case-sensitive replacement using string comparison
            int index = 0;
            while ((index = content.IndexOf(textToReplace, index, StringComparison.Ordinal)) != -1)
            {
                content = content.Remove(index, textToReplace.Length).Insert(index, replaceWith);
                index += replaceWith.Length;
            }
            return content;
        }

        private string ReplaceFunction_3(string content, string textToReplace, string replaceWith, string fileType)
        {
            // Whole word replacement using regex
            string pattern = $@"\b{Regex.Escape(textToReplace)}\b";
            return Regex.Replace(content, pattern, replaceWith);
        }

        private string ReplaceFunction_4(string content, string textToReplace, string replaceWith, string fileType)
        {
            // Regex pattern replacement - treat textToReplace as regex pattern
            try
            {
                return Regex.Replace(content, textToReplace, replaceWith);
            }
            catch
            {
                // Fallback to basic replacement if regex is invalid
                return content.Replace(textToReplace, replaceWith);
            }
        }

        private string ReplaceFunction_5(string content, string textToReplace, string replaceWith, string fileType)
        {
            // Multi-line replacement handling
            return content.Replace(textToReplace, replaceWith);
        }

        private string ReplaceFunction_6(string content, string textToReplace, string replaceWith, string fileType)
        {
            // XML tag replacement - specialized for XAML files
            if (fileType == ".xaml")
            {
                string pattern = $@"<([^>]+)>{Regex.Escape(textToReplace)}</\1>";
                return Regex.Replace(content, pattern, match =>
                {
                    string tag = match.Groups[1].Value;
                    return $"<{tag}>{replaceWith}</{tag}>";
                });
            }
            return content.Replace(textToReplace, replaceWith);
        }

        private string ReplaceFunction_7(string content, string textToReplace, string replaceWith, string fileType)
        {
            // C# method replacement - specialized for .cs files
            if (fileType == ".cs")
            {
                // Example: Replace method names but not other occurrences
                string pattern = $@"\b(void|int|string|bool|double|float)\s+{Regex.Escape(textToReplace)}\s*\(";
                return Regex.Replace(content, pattern, match =>
                {
                    return match.Value.Replace(textToReplace, replaceWith);
                });
            }
            return content.Replace(textToReplace, replaceWith);
        }

        private string ReplaceFunction_8(string content, string textToReplace, string replaceWith, string fileType)
        {
            // Namespace replacement
            string pattern = $@"\bnamespace\s+{Regex.Escape(textToReplace)}\b";
            return Regex.Replace(content, pattern, $"namespace {replaceWith}");
        }

        private string ReplaceFunction_9(string content, string textToReplace, string replaceWith, string fileType)
        {
            // Custom pattern replacement - can be extended based on file type
            switch (fileType)
            {
                case ".xaml":
                    // For XAML files, replace in specific contexts
                    string xamlPattern = $@"(""{Regex.Escape(textToReplace)}"")";
                    return Regex.Replace(content, xamlPattern, $"\"{replaceWith}\"");

                case ".cs":
                    // For C# files, replace in different contexts
                    string csPattern = $@"(\b{Regex.Escape(textToReplace)}\b)";
                    return Regex.Replace(content, csPattern, replaceWith);

                default:
                    return content.Replace(textToReplace, replaceWith);
            }
        }

        private void AddStatusMessage(string message)
        {
            StatusListBox.Items.Add($"{DateTime.Now:HH:mm:ss} - {message}");
            StatusListBox.ScrollIntoView(StatusListBox.Items[StatusListBox.Items.Count - 1]);
        }

        private void SetUiEnabled(bool enabled)
        {
            BrowseButton.IsEnabled = enabled;
            FileTypeComboBox.IsEnabled = enabled;
            FunctionComboBox.IsEnabled = enabled;
            FindTextBox.IsEnabled = enabled;
            ReplaceTextBox.IsEnabled = enabled;
            ProcessButton.IsEnabled = enabled && !string.IsNullOrEmpty(FolderPathTextBox.Text) &&
                                     !string.IsNullOrEmpty(FindTextBox.Text) &&
                                     !string.IsNullOrEmpty(ReplaceTextBox.Text);

            // Update button appearance
            if (ProcessButton.IsEnabled)
            {
                ProcessButton.Background = System.Windows.Media.Brushes.DodgerBlue;
            }
            else
            {
                ProcessButton.Background = System.Windows.Media.Brushes.LightGray;
            }
        }
    }
}