using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace MadsKristensen.AddAnyFile
{
	public partial class FileNameDialog : Window
	{
		private const string DEFAULT_TEXT = "Enter a file name";
		private static readonly List<string> _tips = new List<string> {
			"Tip: 'folder/file.ext' also creates a new folder for the file",
			"Tip: You can create files starting with a dot, like '.gitignore'",
			"Tip: You can create files without file extensions, like 'LICENSE'",
			"Tip: Create folder by ending the name with a forward slash",
			"Tip: Use glob style syntax to add related files, like 'widget.(html,js)'",
			"Tip: Separate names with commas to add multiple files and folders"
		};

		private List<string> directoryList;

		public FileNameDialog(string folder)
		{
			InitializeComponent();

			// lblFolder.Content = string.Format("{0}/", folder);

			Loaded += (s, e) =>
			{
				Icon = BitmapFrame.Create(new Uri("pack://application:,,,/AddAnyFile;component/Resources/icon.png", UriKind.RelativeOrAbsolute));
				Title = Vsix.Name;
				SetRandomTip();

				txtName.Text = string.Format("{0}/", folder);
				txtName.Focus();
				txtName.CaretIndex = txtName.Text.Length;
				// txtName.CaretIndex = 0;
				// txtName.Text = DEFAULT_TEXT;
				
				//txtName.Select(0, txtName.Text.Length);

				// Add all directories from the project root
				AddProjectDirectoriesToList();

				// Show popup with all directories initially
				UpdateSuggestions(txtName.Text);

				// Add event handlers for text searching and key navigation
				txtName.TextChanged += TextBox_TextChanged;
				txtName.PreviewKeyDown += TextBox_PreviewKeyDown;

				// ListBox event handlers
				suggestionsList.MouseDoubleClick += (a, b) => SelectCurrentSuggestion();
				suggestionsList.PreviewKeyDown += SuggestionsList_PreviewKeyDown;
				suggestionsList.MouseUp += SuggestionsList_MouseUp;

			};
		}

		private void TextBox_TextChanged(object sender, TextChangedEventArgs e)
		{
			if (directoryList == null)
				return;

			string searchText = txtName.Text;
			UpdateSuggestions(searchText);
		}

		private void TextBox_PreviewKeyDown(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Down)
			{
				if (suggestionsList.Items.Count > 0)
				{
					suggestionPopup.IsOpen = true;
					suggestionsList.Focus();
					if (suggestionsList.SelectedIndex < 0)
						suggestionsList.SelectedIndex = 0;
					e.Handled = true;
				}
			}
			else if (e.Key == Key.Escape)
			{
				if (string.IsNullOrWhiteSpace(txtName.Text) || txtName.Text == DEFAULT_TEXT)
				{
					Close();
				}
				else
				{
					txtName.Text = string.Empty;
				}
			}
		}

		private void SuggestionsList_PreviewKeyDown(object sender, KeyEventArgs e)
		{
			if (e.Key == Key.Enter)
			{
				SelectCurrentSuggestion();
				e.Handled = true;
			}
			else if (e.Key == Key.Escape)
			{
				txtName.Focus();
				e.Handled = true;
			}
			else if (e.Key == Key.Up && suggestionsList.SelectedIndex == 0)
			{
				txtName.Focus();
				e.Handled = true;
			}
		}

		private void SuggestionsList_MouseUp(object sender, MouseButtonEventArgs e)
		{
			// Select on single click
			if (suggestionsList.SelectedItem != null)
			{
				SelectCurrentSuggestion();
			}
		}

		private void SelectCurrentSuggestion()
		{
			if (suggestionsList.SelectedItem != null)
			{
				txtName.Text = suggestionsList.SelectedItem.ToString();
				txtName.CaretIndex = txtName.Text.Length;
				txtName.Focus();
			}
		}

		private void UpdateSuggestions(string searchText)
		{
			if (directoryList == null) return;

			var filteredItems = new List<string>();

			if (string.IsNullOrEmpty(searchText))
			{
				filteredItems = directoryList.ToList();
			}
			else
			{
				// Get matches first, ordered by match position and then alphabetically
				var matches = directoryList
					.Where(item => item.IndexOf(searchText, StringComparison.OrdinalIgnoreCase) >= 0)
					.OrderBy(item => item.IndexOf(searchText, StringComparison.OrdinalIgnoreCase))
					.ThenBy(item => item)
					.ToList();

				filteredItems = matches;
			}

			// Update ListBox items
			suggestionsList.Items.Clear();
			foreach (string item in filteredItems.Take(10)) // Limit to 10 items for performance
			{
				suggestionsList.Items.Add(item);
			}

			// Always show popup if there are items to show
			if (filteredItems.Count > 0)
			{
				suggestionPopup.IsOpen = true;
			}
		}

		private void AddProjectDirectoriesToList()
		{
			try
			{
				directoryList = new List<string> { "" }; // Add empty string as first item

				var activeProject = ProjectHelpers.GetActiveProject();
				if (activeProject != null)
				{
					string projectRoot = activeProject.GetRootFolder();
					if (!string.IsNullOrEmpty(projectRoot) && Directory.Exists(projectRoot))
					{
						var directories = Directory.GetDirectories(projectRoot, "*", SearchOption.AllDirectories)
							.Select(dir => GetRelativePath(projectRoot, dir))
							.Where(relPath => !relPath.StartsWith(".") && !relPath.Contains("bin") && !relPath.Contains("obj"))
							.OrderBy(path => path)
							.Select(directory => directory.Replace("\\", "/") + "/")
							.ToList();

						directoryList.AddRange(directories);
					}
				}
			}
			catch (Exception ex)
			{
				System.Diagnostics.Debug.WriteLine($"Error adding project directories: {ex.Message}");
			}
		}

		public string Input => txtName.Text.Trim();

		private void SetRandomTip()
		{
			Random rnd = new Random(DateTime.Now.GetHashCode());
			int index = rnd.Next(_tips.Count);
			lblTips.Content = _tips[index];
		}

		private void Button_Click(object sender, RoutedEventArgs e)
		{
			DialogResult = true;
			Close();
		}

		private string GetRelativePath(string fromPath, string toPath)
		{
			if (string.IsNullOrEmpty(fromPath) || string.IsNullOrEmpty(toPath))
				return toPath;

			Uri fromUri = new Uri(AppendDirectorySeparatorChar(fromPath));
			Uri toUri = new Uri(AppendDirectorySeparatorChar(toPath));

			if (fromUri.Scheme != toUri.Scheme)
				return toPath;

			Uri relativeUri = fromUri.MakeRelativeUri(toUri);
			string relativePath = Uri.UnescapeDataString(relativeUri.ToString());

			if (string.Equals(toUri.Scheme, Uri.UriSchemeFile, StringComparison.OrdinalIgnoreCase))
			{
				relativePath = relativePath.Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar);
			}

			return relativePath.TrimEnd(Path.DirectorySeparatorChar);
		}

		private string AppendDirectorySeparatorChar(string path)
		{
			if (!Path.HasExtension(path) && !path.EndsWith(Path.DirectorySeparatorChar.ToString()))
			{
				return path + Path.DirectorySeparatorChar;
			}
			return path;
		}
	}
}
