using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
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
				// txtName.CaretIndex = 0;
				// txtName.Text = DEFAULT_TEXT;
				
				//txtName.Select(0, txtName.Text.Length);


				// Add ComboBoxItem with text "David" to ComboBox named txtName
				txtName.Items.Add("David");

				// Add all directories from the project root to the combobox
				AddProjectDirectoriesToComboBox();


				txtName.PreviewKeyDown += (a, b) =>
				{
					if (b.Key == Key.Escape)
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
					else if (txtName.Text == DEFAULT_TEXT)
					{
						txtName.Text = string.Empty;
						btnCreate.IsEnabled = true;
					}
				};

			};
		}

		public string Input => txtName.Text.Trim();

		private void SetRandomTip()
		{
			Random rnd = new Random(DateTime.Now.GetHashCode());
			int index = rnd.Next(_tips.Count);
			lblTips.Content = _tips[index];
		}

		private void AddProjectDirectoriesToComboBox()
		{
			try
			{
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
						.ToList();						foreach (string directory in directories)
						{
							txtName.Items.Add(directory.Replace("\\", "/") + "/");
						}
					}
				}
			}
			catch (Exception ex)
			{
				// Log error but don't break the dialog
				System.Diagnostics.Debug.WriteLine($"Error adding project directories: {ex.Message}");
			}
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
