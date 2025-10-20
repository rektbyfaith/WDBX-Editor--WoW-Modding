using WDBXEditor.Reader;
using WDBXEditor.Storage;
using WDBXEditor.Archives.MPQ;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using static WDBXEditor.Common.Constants;
using static WDBXEditor.Forms.InputBox;
using System.Threading.Tasks;
using WDBXEditor.Forms;
using WDBXEditor.Common;
using System.Text.RegularExpressions;
using System.Net;
using System.Web.Script.Serialization;
using WDBXEditor.Reader.FileTypes;
using System.Collections;

namespace WDBXEditor
{
	public partial class Main : Form
	{
		protected DBEntry LoadedEntry;

		private BindingSource _bindingsource = new BindingSource();
		private FileSystemWatcher watcher = new FileSystemWatcher();
		
		private DataTable _clipboardData;
		private Point _dragStartPoint;
		private List<int> _selectedRows = new List<int>();
		private List<int> _selectedColumns = new List<int>();
		private bool _isCellSelectionMode = false;
		private string _lastUsedSourceId = "";
		private string _lastUsedNewId = "";

		private bool IsLoaded => (LoadedEntry != null && _bindingsource.DataSource != null);
		private DBEntry GetEntry() => Database.Entries.FirstOrDefault(x => x.FileName == txtCurEntry.Text && x.BuildName == txtCurDefinition.Text);

        public Main()
        {
            InitializeComponent();

            _bindingsource.DataSource = null;
            advancedDataGridView.DataSource = _bindingsource;
            
            DarkTheme.ApplyTheme(this);
            
            IconThemeHelper.ApplyDarkThemeToIcons(this);
            
            SetupCustomUI();
        }

        public Main(string[] filenames)
        {
            InitializeComponent();

            _bindingsource.DataSource = null;
            advancedDataGridView.DataSource = _bindingsource;
            
            DarkTheme.ApplyTheme(this);
            
            IconThemeHelper.ApplyDarkThemeToIcons(this);
            
            SetupCustomUI();

            Parallel.For(0, filenames.Length, f => InstanceManager.AutoRun.Enqueue(filenames[f]));
        }

		private void Main_Load(object sender, EventArgs e)
		{
			ApplyDarkThemeToColumnControls();
			
			DarkTheme.ForceWhiteText(this);
			
			ApplyAdditionalButtonTheming();
			
			InitializeEnhancedEditing();
			
#if DEBUG
			wdb5ParserToolStripMenuItem.Visible = true;
#endif

			if (!Directory.Exists(TEMP_FOLDER))
				Directory.CreateDirectory(TEMP_FOLDER);

			openFileDialog.Filter = string.Join("|", SupportedFileTypes.Select(x => $"{x.Key} ({x.Value})|{x.Value}"));

			Parallel.ForEach(this.Controls.Cast<Control>(), c => c.KeyDown += new KeyEventHandler(KeyDownEvent));

			Task.Run(Database.LoadDefinitions)
				.ContinueWith(x =>
				{
					Task.Run(UpdateManager.CheckForUpdate).ContinueWith(y => Watcher(), TaskScheduler.FromCurrentSynchronizationContext());

					AutoRun();
				}, 
				TaskScheduler.FromCurrentSynchronizationContext());


			InstanceManager.AutoRunAdded += delegate
			{
				this.Invoke((MethodInvoker)delegate
				{
					InstanceManager.FlashWindow(this);
					AutoRun();
				});
			};

			LoadColumnSizeDropdown();

			LoadRecentList();

			this.Text = $"WDBX Editor ({VERSION})";
		}

		private void Main_FormClosing(object sender, FormClosingEventArgs e)
		{
			if (Database.Entries.Count(x => x.Changed) > 0)
				if (MessageBox.Show("You have unsaved changes. Do you wish to exit?", "Unsaved Changes", MessageBoxButtons.YesNo) == DialogResult.No)
					e.Cancel = true;

			if (!e.Cancel)
			{
				try { Directory.Delete(TEMP_FOLDER, true); } catch { }

				ProgressBarHandle(false, "", false);
				InstanceManager.Stop();
				watcher.EnableRaisingEvents = false;
				FormHandler.Close();
			}
		}

		private void SetSource(DBEntry dt, bool resetcolumns = true)
		{
			if (dt?.Header.IsTypeOf<HTFX>() == true && lbFiles.Items.Count > 1)
			{
				if (new LoadHotfix().ShowDialog(this) != DialogResult.OK)
					return;
			}

			advancedDataGridView.RowHeadersVisible = false;
			advancedDataGridView.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
			advancedDataGridView.ColumnHeadersVisible = false;
			advancedDataGridView.SuspendLayout(); //Performance

			if (_bindingsource.IsSorted)
				_bindingsource.RemoveSort(); //Remove Sort

			if (!string.IsNullOrWhiteSpace(_bindingsource.Filter))
				_bindingsource.RemoveFilter(); //Remove Filter

			advancedDataGridView.Columns.Clear();
			_bindingsource.DataSource = null;
			_bindingsource.Clear();

			if (dt != null)
			{

				this.Tag = dt.Tag;
				this.Text = $"WDBX Editor ({VERSION}) - {dt.FileName} {dt.BuildName}";
				LoadedEntry = dt; //Set current table

				_bindingsource.DataSource = dt.Data; //Change dataset
				_bindingsource.ResetBindings(true);

				columnFilter.Reset(dt.Data.Columns, resetcolumns); //Reset column filter
				advancedDataGridView.Columns[LoadedEntry.Key].ReadOnly = true; //Set primary key as readonly
				advancedDataGridView.ClearSelection();
				advancedDataGridView.CurrentCell = advancedDataGridView.Rows[0].Cells[0];

				txtStats.Text = $"{LoadedEntry.Data.Columns.Count} fields, {LoadedEntry.Data.Rows.Count} rows";
				wotLKItemFixToolStripMenuItem.Enabled = LoadedEntry.IsFileOf("Item", Expansion.WotLK);
				colourPickerToolStripMenuItem.Enabled = (LoadedEntry.IsFileOf("LightIntBand") || LoadedEntry.IsFileOf("LightData"));
				if (!colourPickerToolStripMenuItem.Enabled)
					FormHandler.Close<ColourConverter>();
			}
			else
			{
				this.Text = $"WDBX Editor ({VERSION})";
				this.Tag = string.Empty;
				LoadedEntry = null;

				txtStats.Text = txtCurEntry.Text = txtCurDefinition.Text = "";
				columnFilter.Reset(null, true);
				FormHandler.Close();
			}

			advancedDataGridView.ClearCopyData();
			advancedDataGridView.ClearChanges();
			pasteToolStripMenuItem.Enabled = false;
			undoToolStripMenuItem.Enabled = false;
			redoToolStripMenuItem.Enabled = false;
		}

		#region Data Grid

		private void advancedDataGridView_DataBindingComplete(object sender, DataGridViewBindingCompleteEventArgs e)
		{
			advancedDataGridView.RowHeadersVisible = true;
			advancedDataGridView.ColumnHeadersVisible = true;
			advancedDataGridView.ResumeLayout(false);

			if (cbColumnMode.SelectedItem != null)
				advancedDataGridView.AutoSizeColumnsMode = ((KeyValuePair<string, DataGridViewAutoSizeColumnsMode>)cbColumnMode.SelectedItem).Value;

			ProgressBarHandle(false);
		}

		private void advancedDataGridView_FilterStringChanged(object sender, EventArgs e)
		{
			_bindingsource.Filter = advancedDataGridView.FilterString;
		}

		private void advancedDataGridView_SortStringChanged(object sender, EventArgs e)
		{
			_bindingsource.Sort = advancedDataGridView.SortString;
		}

		private void advancedDataGridView_CurrentCellChanged(object sender, EventArgs e)
		{
			var cell = advancedDataGridView.CurrentCell;
			txtCurrentCell.Text = $"X: {cell?.ColumnIndex ?? 0}, Y: {cell?.RowIndex ?? 0}";
		}

		private void advancedDataGridView_RowsRemoved(object sender, DataGridViewRowsRemovedEventArgs e)
		{
			if (IsLoaded && LoadedEntry.Data != null)
				txtStats.Text = $"{LoadedEntry.Data.Columns.Count} fields, {LoadedEntry.Data.Rows.Count} rows";
		}

		private void advancedDataGridView_RowsAdded(object sender, DataGridViewRowsAddedEventArgs e)
		{
			if (IsLoaded && LoadedEntry.Data != null)
				txtStats.Text = $"{LoadedEntry.Data.Columns.Count} fields, {LoadedEntry.Data.Rows.Count} rows";
		}

		private void columnFilter_ItemCheckChanged(object sender, ItemCheckEventArgs e)
		{
			advancedDataGridView.SetVisible(e.Index, (e.NewValue == CheckState.Checked));
		}

		private void columnFilter_HideEmptyPressed(object sender, EventArgs e)
		{
			if (!IsLoaded)
				return;

			foreach (var c in advancedDataGridView.GetEmptyColumns())
				columnFilter.SetItemChecked(c, false);
		}

		private void cbColumnMode_SelectedIndexChanged(object sender, EventArgs e)
		{
			advancedDataGridView.AutoSizeColumnsMode = ((KeyValuePair<string, DataGridViewAutoSizeColumnsMode>)cbColumnMode.SelectedItem).Value;
		}

		private void advancedDataGridView_CellValueChanged(object sender, DataGridViewCellEventArgs e)
		{
			if (!LoadedEntry.Changed)
			{
				LoadedEntry.Changed = true; //Flag changed datasets
				UpdateListBox();
			}
		}

		private void advancedDataGridView_UndoRedoChanged(object sender, EventArgs e)
		{
			undoToolStripMenuItem.Enabled = advancedDataGridView.CanUndo;
			redoToolStripMenuItem.Enabled = advancedDataGridView.CanRedo;
		}

		private void advancedDataGridView_DragEnter(object sender, DragEventArgs e)
		{
			if (e.Data.GetDataPresent(DataFormats.FileDrop))
				e.Effect = DragDropEffects.Copy;
		}

		private void advancedDataGridView_DragDrop(object sender, DragEventArgs e)
		{
			string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
			foreach (string file in files)
				if (Regex.IsMatch(file, Constants.FileRegexPattern, RegexOptions.Compiled | RegexOptions.IgnoreCase))
					InstanceManager.AutoRun.Enqueue(file);

			AutoRun();
		}
		#endregion

		#region Data Grid Context
		private void advancedDataGridView_MouseDown(object sender, MouseEventArgs e)
		{
			DataGridView.HitTestInfo info = advancedDataGridView.HitTest(e.X, e.Y);
			if (e.Button == MouseButtons.Right && (info.Type == DataGridViewHitTestType.RowHeader || info.Type == DataGridViewHitTestType.Cell))
			{
				if (info.RowIndex >= 0 && info.ColumnIndex >= 0 && advancedDataGridView.Rows[info.RowIndex].Cells[info.ColumnIndex].IsInEditMode)
					return;

				if (info.ColumnIndex == -1)
				{
					advancedDataGridView.ClearSelection();
					advancedDataGridView.SelectRow(info.RowIndex);
					viewInEditorToolStripMenuItem.Enabled = false;
				}
				else
				{
					contextMenuStrip.Tag = advancedDataGridView.Rows[info.RowIndex].Cells[info.ColumnIndex]; //Store current cell
					advancedDataGridView.CurrentCell = (DataGridViewCell)contextMenuStrip.Tag;
					viewInEditorToolStripMenuItem.Enabled = true;
				}

				contextMenuStrip.Show(Cursor.Position);
			}
			else if (contextMenuStrip.Visible)
			{
				contextMenuStrip.Tag = null;
				contextMenuStrip.Hide();
			}
		}

		private void copyToolStripMenuItem_Click(object sender, EventArgs e)
		{
			advancedDataGridView.SetCopyData();
			pasteToolStripMenuItem.Enabled = true;
		}

		private void pasteToolStripMenuItem_Click(object sender, EventArgs e)
		{
			DataRowView row;
			if (advancedDataGridView.SelectedRows.Count > 0)
				row = ((DataRowView)advancedDataGridView.CurrentRow.DataBoundItem);
			else if (advancedDataGridView.SelectedCells.Count > 0)
				row = ((DataRowView)advancedDataGridView.CurrentCell.OwningRow.DataBoundItem);
			else
				return;

			if (row?.Row != null)
			{
				advancedDataGridView.PasteCopyData(row.Row); //Update all fields
			}
			else
			{
				_bindingsource.EndEdit();
				advancedDataGridView.NotifyCurrentCellDirty(true);
				advancedDataGridView.EndEdit();
				advancedDataGridView.NotifyCurrentCellDirty(false);

				row = ((DataRowView)advancedDataGridView.CurrentRow.DataBoundItem);
				if (row?.Row != null)
					advancedDataGridView.PasteCopyData(row.Row); //Update all fields

				if (!LoadedEntry.Changed)
				{
					LoadedEntry.Changed = true;
					UpdateListBox();
				}
			}
		}

		private void gotoIdToolStripMenuItem_Click(object sender, EventArgs e)
		{
			GotoLine();
		}

		private void insertLineToolStripMenuItem_Click(object sender, EventArgs e)
		{
			InsertLine();
		}

		private void insertLineWHDToolStripMenuItem_Click(object sender, EventArgs e)
		{
			InsertLineWHD();
		}

		private void clearLineToolStripMenuItem_Click(object sender, EventArgs e)
		{
			DefaultRowValues();

			if (!LoadedEntry.Changed)
			{
				LoadedEntry.Changed = true;
				UpdateListBox();
			}
		}

		private void deleteLineToolStripMenuItem_Click(object sender, EventArgs e)
		{
			if (!IsLoaded) return;

			if (advancedDataGridView.SelectedRows.Count == 0 && advancedDataGridView.SelectedCells.Count == 0)
				return;

			if (advancedDataGridView.SelectedRows.Count == 0)
				advancedDataGridView.SelectRow(advancedDataGridView.CurrentCell.OwningRow.Index);

			SendKeys.Send("{delete}");
			if (!LoadedEntry.Changed)
			{
				LoadedEntry.Changed = true;
				UpdateListBox();
			}
		}

		private void viewInEditorToolStripMenuItem_Click(object sender, EventArgs e)
		{
			DataGridViewCell cell = (contextMenuStrip.Tag as DataGridViewCell);
			if (cell != null)
			{
				advancedDataGridView.CurrentCell = cell; //Select cell

				using (var form = new TextEditor())
				{
					form.CellValue = cell.Value.ToString();
					if (form.ShowDialog() == DialogResult.OK)
					{
						advancedDataGridView.BeginEdit(false);
						cell.Value = form.CellValue;
						advancedDataGridView.EndEdit();
					}
				}
			}
		}
		#endregion

		#region Menu Items

		private void loadFilesToolStripMenuItem_Click(object sender, EventArgs e)
		{
			if (openFileDialog.ShowDialog(this) == DialogResult.OK)
			{
				using (var loaddefs = new LoadDefinition())
				{
					loaddefs.Files = openFileDialog.FileNames;
					if (loaddefs.ShowDialog(this) != DialogResult.OK)
						return;
				}

				ProgressBarHandle(true, "Loading files...");
				Task.Run(() => Database.LoadFiles(openFileDialog.FileNames))
				.ContinueWith(x =>
				{
					if (x.Result.Count > 0)
						new ErrorReport(x.Result).ShowDialog(this);

					UpdateRecentList(openFileDialog.FileNames);
					LoadFiles(openFileDialog.FileNames);
					ProgressBarHandle(false);

				}, TaskScheduler.FromCurrentSynchronizationContext());
			}

		}

		private void loadRecentFilesToolStripMenuItem_Click(object sender, EventArgs e)
		{
			string[] files = new string[] { ((ToolStripMenuItem)sender).Tag.ToString() };

			using (var loaddefs = new LoadDefinition())
			{
				loaddefs.Files = files;
				if (loaddefs.ShowDialog(this) != DialogResult.OK)
					return;
			}

			ProgressBarHandle(true, "Loading files...");
			Task.Run(() => Database.LoadFiles(files))
			.ContinueWith(x =>
			{
				if (x.Result.Count > 0)
					new ErrorReport(x.Result).ShowDialog(this);

				UpdateRecentList(files);
				LoadFiles(files);
				ProgressBarHandle(false);

			}, TaskScheduler.FromCurrentSynchronizationContext());
		}

		private void openFromMPQToolStripMenuItem_Click(object sender, EventArgs e)
		{
			using (var mpq = new LoadMPQ())
			{
				if (mpq.ShowDialog(this) == DialogResult.OK)
				{
					using (var loaddefs = new LoadDefinition())
					{
						loaddefs.Files = mpq.Streams.Keys;
						if (loaddefs.ShowDialog(this) != DialogResult.OK)
							return;
					}

					ProgressBarHandle(true, "Loading files...");
					Task.Run(() => Database.LoadFiles(mpq.Streams))
					.ContinueWith(x =>
					{
						if (x.Result.Count > 0)
							new ErrorReport(x.Result).ShowDialog(this);

						LoadFiles(mpq.Streams.Keys);
						ProgressBarHandle(false);
					}, TaskScheduler.FromCurrentSynchronizationContext());
				}
			}
		}

		private void openFromCASCToolStripMenuItem_Click(object sender, EventArgs e)
		{
			using (var mpq = new LoadMPQ())
			{
				mpq.IsMPQ = false;

				if (mpq.ShowDialog(this) == DialogResult.OK)
				{
					using (var loaddefs = new LoadDefinition())
					{
						loaddefs.Files = mpq.FileNames.Values;
						if (loaddefs.Files.Count() == 0)
							loaddefs.Files = mpq.Streams.Keys;

						if (loaddefs.ShowDialog(this) != DialogResult.OK)
							return;
					}

					ProgressBarHandle(true, "Loading files...");
					Task.Run(() => Database.LoadFiles(mpq.Streams))
					.ContinueWith(x =>
					{
						if (x.Result.Count > 0)
							new ErrorReport(x.Result).ShowDialog(this);

						LoadFiles(mpq.Streams.Keys);
						ProgressBarHandle(false);
					}, TaskScheduler.FromCurrentSynchronizationContext());
				}
			}
		}

		private void saveToolStripMenuItem_Click(object sender, EventArgs e)
		{
			if (!IsLoaded) return;
			SaveFile(false);
		}

		private void saveAsToolStripMenuItem_Click(object sender, EventArgs e)
		{
			if (!IsLoaded) return;
			SaveFile();
		}

		private void saveAllToolStripMenuItem_Click(object sender, EventArgs e)
		{
			SaveAll();
		}

		private void editDefinitionsToolStripMenuItem_Click(object sender, EventArgs e)
		{
			new EditDefinition().ShowDialog(this);
		}

		private void findToolStripMenuItem_Click(object sender, EventArgs e)
		{
			Find();
		}

		private void replaceToolStripMenuItem_Click(object sender, EventArgs e)
		{
			Replace();
		}

		private void reloadToolStripMenuItem_Click(object sender, EventArgs e)
		{
			Reload();
		}

		private void closeToolStripMenuItem_Click(object sender, EventArgs e)
		{
			CloseFile();
		}

		private void closeAllToolStripMenuItem_Click(object sender, EventArgs e)
		{
			CloseAllFiles();
		}

		private void undoToolStripMenuItem_Click(object sender, EventArgs e)
		{
			Undo();
		}

		private void redoToolStripMenuItem_Click(object sender, EventArgs e)
		{
			Redo();
		}

		private void aboutToolStripMenuItem_Click(object sender, EventArgs e)
		{
			new About().ShowDialog(this);
		}

		private void helpToolStripMenuItem1_Click(object sender, EventArgs e)
		{
			using (var helpForm = new Forms.ModernHelp())
			{
				helpForm.ShowDialog(this);
			}
		}

		private void insertToolStripMenuItem_Click(object sender, EventArgs e)
		{
			InsertLine();
		}

		private void newLineToolStripMenuItem_Click(object sender, EventArgs e)
		{
			NewLine();
		}

		private void playerLocationRecorderToolStripMenuItem_Click(object sender, EventArgs e)
		{
			FormHandler.Show<PlayerLocation>();
		}

		private void colourPickerToolStripMenuItem_Click(object sender, EventArgs e)
		{
			FormHandler.Show<ColourConverter>();
		}

		private void enhancedCSVViewerToolStripMenuItem_Click(object sender, EventArgs e)
		{
			using (var openDialog = new OpenFileDialog())
			{
				openDialog.Filter = "CSV files (*.csv)|*.csv|Text files (*.txt)|*.txt|All files (*.*)|*.*";
				openDialog.Title = "Open CSV File";
				
				if (openDialog.ShowDialog() == DialogResult.OK)
				{
					using (var csvViewer = new Forms.EnhancedCSVViewer())
					{
						csvViewer.LoadCSVFile(openDialog.FileName);
						csvViewer.ShowDialog(this);
					}
				}
			}
		}

		#endregion

	#region Custom UI Setup
	private void SetupCustomUI()
	{
		// Use standard Windows title bar - no custom title bar
		FormBorderStyle = FormBorderStyle.Sizable;
		StartPosition = FormStartPosition.CenterScreen;
		Text = "WDBX Editor - Dark Mode";
		
		// Apply dark theme to the menu strip
		menuStrip.BackColor = DarkTheme.MenuBackground;
		menuStrip.ForeColor = DarkTheme.Text;
		menuStrip.RenderMode = ToolStripRenderMode.ManagerRenderMode;
		
		// Apply dark theme to all menu items
		ApplyDarkThemeToMenuStrip(menuStrip);
		
		// Apply dark theme to column controls
		ApplyDarkThemeToColumnControls();
	}

	private void ApplyDarkThemeToColumnControls()
	{
		// Apply dark theme to column mode dropdown
		if (cbColumnMode != null)
		{
			cbColumnMode.BackColor = DarkTheme.Surface;
			cbColumnMode.ForeColor = DarkTheme.Text;
			cbColumnMode.FlatStyle = FlatStyle.Flat;
		}
		
		// Apply dark theme to column filter dropdown
		if (columnFilter != null)
		{
			columnFilter.BackColor = DarkTheme.Surface;
			columnFilter.ForeColor = DarkTheme.Text;
		}
		
		// Apply dark theme to column labels
		if (label8 != null) // "Columns Mode:" label
		{
			label8.BackColor = DarkTheme.MenuBackground;
			label8.ForeColor = DarkTheme.Text;
		}
		
		if (label3 != null) // "Columns:" label
		{
			label3.BackColor = DarkTheme.MenuBackground;
			label3.ForeColor = DarkTheme.Text;
		}
		
		// Apply dark theme to Reset button
		if (btnReset != null)
		{
			btnReset.BackColor = DarkTheme.Surface;
			btnReset.ForeColor = DarkTheme.Text;
			btnReset.UseVisualStyleBackColor = false;
		}
	}

	private void ApplyAdditionalButtonTheming()
	{
		// Apply theming to all buttons in the form
		foreach (Control control in this.Controls)
		{
			ApplyButtonThemingRecursive(control);
		}
	}

	private void ApplyButtonThemingRecursive(Control control)
	{
		if (control is Button button)
		{
			button.BackColor = DarkTheme.Surface;
			button.ForeColor = DarkTheme.Text;
			button.UseVisualStyleBackColor = false;
			button.FlatStyle = FlatStyle.Flat;
			button.FlatAppearance.BorderColor = DarkTheme.Border;
			button.FlatAppearance.MouseOverBackColor = DarkTheme.SurfaceVariant;
			button.FlatAppearance.MouseDownBackColor = DarkTheme.PrimaryVariant;
			button.Invalidate();
		}
		
		// Recursively apply to child controls
		foreach (Control child in control.Controls)
		{
			ApplyButtonThemingRecursive(child);
		}
	}

		private void ApplyDarkThemeToMenuStrip(ToolStrip menuStrip)
		{
			// Set menu strip renderer to custom renderer for better control
			menuStrip.Renderer = new DarkMenuStripRenderer();
			
			// Remove icon spacing from the menu strip itself
			menuStrip.ImageScalingSize = new Size(0, 0);
			
			foreach (ToolStripItem item in menuStrip.Items)
			{
				item.BackColor = DarkTheme.MenuBackground;
				item.ForeColor = DarkTheme.Text;
				
				if (item is ToolStripMenuItem menuItem)
				{
					ApplyDarkThemeToMenuItem(menuItem);
				}
			}
		}

		private void ApplyDarkThemeToMenuItem(ToolStripMenuItem menuItem)
		{
			menuItem.BackColor = DarkTheme.MenuBackground;
			menuItem.ForeColor = DarkTheme.Text;
			
			// Remove all icons for modern look
			menuItem.Image = null;
			menuItem.ImageScaling = ToolStripItemImageScaling.None;
			menuItem.ImageTransparentColor = Color.Transparent;
			
			// Remove icon spacing
			menuItem.Padding = new Padding(8, 2, 8, 2);
			
			foreach (ToolStripItem subItem in menuItem.DropDownItems)
			{
				subItem.BackColor = DarkTheme.MenuBackground;
				subItem.ForeColor = DarkTheme.Text;
				
				// Remove all icons for modern look
				subItem.Image = null;
				subItem.ImageScaling = ToolStripItemImageScaling.None;
				subItem.ImageTransparentColor = Color.Transparent;
				
				// Remove icon spacing
				subItem.Padding = new Padding(8, 2, 8, 2);
				
				if (subItem is ToolStripMenuItem subMenuItem)
				{
					ApplyDarkThemeToMenuItem(subMenuItem);
				}
			}
		}
		
		// Custom renderer for dark menu strip with modern styling
		private class DarkMenuStripRenderer : ToolStripProfessionalRenderer
		{
			public DarkMenuStripRenderer() : base(new DarkColorTable())
			{
			}
			
			protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
			{
				// Always use dark theme colors for selection
				if (e.Item.Selected)
				{
					using (SolidBrush brush = new SolidBrush(DarkTheme.MenuHover))
					{
						e.Graphics.FillRectangle(brush, e.Item.ContentRectangle);
					}
				}
				else if (e.Item.Pressed)
				{
					using (SolidBrush brush = new SolidBrush(DarkTheme.MenuPressed))
					{
						e.Graphics.FillRectangle(brush, e.Item.ContentRectangle);
					}
				}
				else
				{
					// Ensure background is always dark theme
					using (SolidBrush brush = new SolidBrush(DarkTheme.MenuBackground))
					{
						e.Graphics.FillRectangle(brush, e.Item.ContentRectangle);
					}
				}
			}
			
			protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
			{
				// Ensure text is always white for readability
				e.TextColor = DarkTheme.Text;
				
				// Adjust text position to remove icon spacing
				Rectangle textRect = e.TextRectangle;
				textRect.X = 8; // Start text closer to the left edge
				e.TextRectangle = textRect;
				
				base.OnRenderItemText(e);
			}
			
			protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e)
			{
				// Don't render any images - modern iconless menu
				// This ensures no icons are displayed even if they exist
			}
			
			protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
			{
				// Custom arrow rendering to avoid icon spacing issues
				base.OnRenderArrow(e);
			}
		}
		
		// Custom color table for dark theme
		private class DarkColorTable : ProfessionalColorTable
		{
			public override Color MenuItemSelected => DarkTheme.MenuHover;
			public override Color MenuItemSelectedGradientBegin => DarkTheme.MenuHover;
			public override Color MenuItemSelectedGradientEnd => DarkTheme.MenuHover;
			public override Color MenuItemPressedGradientBegin => DarkTheme.MenuPressed;
			public override Color MenuItemPressedGradientEnd => DarkTheme.MenuPressed;
			public override Color MenuItemBorder => DarkTheme.MenuBorder;
			public override Color MenuBorder => DarkTheme.MenuBorder;
			public override Color MenuStripGradientBegin => DarkTheme.MenuBackground;
			public override Color MenuStripGradientEnd => DarkTheme.MenuBackground;
			public override Color ToolStripDropDownBackground => DarkTheme.MenuBackground;
		}


		
		#endregion

		#region Export Menu Items
		private void toSQLToolStripMenuItem_Click(object sender, EventArgs e)
		{
			if (!IsLoaded) return;

			using (var sql = new LoadSQL() { Entry = LoadedEntry, ConnectionOnly = true })
			{
				// Force dark theme on the SQL form
				DarkTheme.ForceWhiteText(sql);
				if (sql.ShowDialog(this) == DialogResult.OK)
				{
					ProgressBarHandle(true, "Exporting to SQL...");
					Task.Factory.StartNew(() => { LoadedEntry.ToSQLTable(sql.ConnectionString); })
					.ContinueWith(x =>
					{
						if (x.IsFaulted)
							MessageBox.Show("An error occured exporting to SQL.");
						else
							MessageBox.Show("Sucessfully exported to SQL.");

						ProgressBarHandle(false);
					}, TaskScheduler.FromCurrentSynchronizationContext());
				}
			}
		}

		private void toSQLFileToolStripMenuItem_Click(object sender, EventArgs e)
		{
			if (!IsLoaded) return;

			using (var sfd = new SaveFileDialog() { FileName = LoadedEntry.TableStructure.Name + ".sql", Filter = "SQL Files|*.sql" })
			{
				if (sfd.ShowDialog(this) == DialogResult.OK)
				{
					ProgressBarHandle(true, "Exporting to SQL file...");
					Task.Factory.StartNew(() =>
					{
						using (FileStream fs = new FileStream(sfd.FileName, FileMode.Create))
						{
							string sql = LoadedEntry.ToSQL();
							byte[] data = Encoding.UTF8.GetBytes(sql);
							fs.Write(data, 0, data.Length);
						}
					})
					.ContinueWith(x =>
					{
						ProgressBarHandle(false);

						if (x.IsFaulted)
							MessageBox.Show($"Error generating SQL file {x.Exception.Message}");
						else
							MessageBox.Show($"File successfully exported to {sfd.FileName}");

					}, TaskScheduler.FromCurrentSynchronizationContext());
				}
			}
		}

		private void toCSVToolStripMenuItem_Click(object sender, EventArgs e)
		{
			if (!IsLoaded) return;

			using (var sfd = new SaveFileDialog())
			{
				sfd.FileName = LoadedEntry.TableStructure.Name + ".csv";
				sfd.Filter = "CSV files (*.csv)|*.csv|Text files (*.txt)|*.txt";

				if (sfd.ShowDialog(this) == DialogResult.OK)
				{
					ProgressBarHandle(true, "Exporting to CSV...");
					Task.Factory.StartNew(() =>
					{
						using (FileStream fs = new FileStream(sfd.FileName, FileMode.Create))
						{
							string sql = LoadedEntry.ToCSV();
							byte[] data = Encoding.UTF8.GetBytes(sql);
							fs.Write(data, 0, data.Length);
						}
					})
					.ContinueWith(x =>
					{
						ProgressBarHandle(false);

						if (x.IsFaulted)
							MessageBox.Show($"Error generating CSV file {x.Exception.Message}");
						else
							MessageBox.Show($"File successfully exported to {sfd.FileName}");

					}, TaskScheduler.FromCurrentSynchronizationContext());
				}
			}
		}

		private void toMPQToolStripMenuItem_Click(object sender, EventArgs e)
		{
			if (!IsLoaded) return;

			using (var sfd = new SaveFileDialog())
			{
				sfd.InitialDirectory = Path.GetDirectoryName(LoadedEntry.FilePath);
				sfd.OverwritePrompt = false;
				sfd.CheckFileExists = false;

				switch (Path.GetExtension(LoadedEntry.FilePath).ToLower().TrimStart('.'))
				{
					case "dbc":
					case "db2":
						sfd.FileName = LoadedEntry.TableStructure.Name + ".mpq";
						sfd.Filter = "MPQ Files|*.mpq";
						break;
					default:
						MessageBox.Show("Only DBC and DB2 files can be saved to MPQ.");
						return;
				}

				if (sfd.ShowDialog(this) == DialogResult.OK)
					LoadedEntry.ToMPQ(sfd.FileName);
			}
		}

		private void toJSONToolStripMenuItem_Click(object sender, EventArgs e)
		{
			if (!IsLoaded) return;

			using (var sfd = new SaveFileDialog())
			{
				sfd.FileName = LoadedEntry.TableStructure.Name + ".json";
				sfd.Filter = "JSON files (*.json)|*.json|Text files (*.txt)|*.txt";

				if (sfd.ShowDialog(this) == DialogResult.OK)
				{
					ProgressBarHandle(true, "Exporting to JSON...");
					Task.Factory.StartNew(() =>
					{
						using (FileStream fs = new FileStream(sfd.FileName, FileMode.Create))
						{
							string sql = LoadedEntry.ToJSON();
							byte[] data = Encoding.UTF8.GetBytes(sql);
							fs.Write(data, 0, data.Length);
						}
					})
					.ContinueWith(x =>
					{
						ProgressBarHandle(false);

						if (x.IsFaulted)
							MessageBox.Show($"Error generating JSON file {x.Exception.Message}");
						else
							MessageBox.Show($"File successfully exported to {sfd.FileName}");

					}, TaskScheduler.FromCurrentSynchronizationContext());
				}
			}
		}

		#endregion

		#region Import Menu Items
		private void fromCSVToolStripMenuItem_Click(object sender, EventArgs e)
		{
			if (!IsLoaded) return;

			using (var loadCsv = new LoadCSV() { Entry = LoadedEntry })
			{
				switch (loadCsv.ShowDialog(this))
				{
					case DialogResult.OK:
						SetSource(GetEntry(), false);
						advancedDataGridView.CacheData();
						MessageBox.Show("CSV import succeeded.");
						break;
					case DialogResult.Abort:
						ProgressBarHandle(false);
						if (!string.IsNullOrWhiteSpace(loadCsv.ErrorMessage))
							MessageBox.Show("CSV import failed: " + loadCsv.ErrorMessage);
						else
							MessageBox.Show("CSV import failed due to incorrect file format.");
						break;
				}

				ProgressBarHandle(false);
			}
		}

		private void fromSQLToolStripMenuItem_Click(object sender, EventArgs e)
		{
			if (!IsLoaded) return;

			using (var importSql = new LoadSQL() { Entry = LoadedEntry })
			{
				// Force dark theme on the SQL form
				DarkTheme.ForceWhiteText(importSql);
				switch (importSql.ShowDialog(this))
				{
					case DialogResult.OK:
						SetSource(GetEntry(), false);
						advancedDataGridView.CacheData();
						MessageBox.Show("SQL import succeeded.");
						break;
					case DialogResult.Abort:
						if (!string.IsNullOrWhiteSpace(importSql.ErrorMessage))
							MessageBox.Show(importSql.ErrorMessage);
						else
							MessageBox.Show("SQL import failed due to incorrect file format.");
						break;
				}

				ProgressBarHandle(false);
			}
		}

		#endregion

		#region Tool Menu Items
		private void wotLKItemFixToolStripMenuItem_Click(object sender, EventArgs e)
		{
			using (var itemfix = new WotLKItemFix())
			{
				itemfix.Entry = LoadedEntry;
				if (itemfix.ShowDialog(this) == DialogResult.OK)
					SetSource(LoadedEntry);
			}
		}

		private void legionToolStripMenuItem_Click(object sender, EventArgs e)
		{
			new LegionParser().ShowDialog(this);
		}
		#endregion

		#region File ListView
		private void closeToolStripMenuItem1_Click(object sender, EventArgs e)
		{
			DBEntry selection = (DBEntry)((DataRowView)lbFiles.SelectedItem)["Key"];
			if (LoadedEntry == selection)
				CloseFile();
			else
			{
				Database.Entries.Remove(selection);
				Database.Entries.TrimExcess();
				UpdateListBox();
			}
		}

		private void editToolStripMenuItem1_Click(object sender, EventArgs e)
		{
			DBEntry selection = (DBEntry)((DataRowView)lbFiles.SelectedItem)["Key"];
			if (LoadedEntry != selection)
				SetSource(selection);
		}

		private void lbFiles_MouseDown(object sender, MouseEventArgs e)
		{
			if (e.Button == MouseButtons.Right)
			{
				int index = lbFiles.IndexFromPoint(e.Location);
				if (index != ListBox.NoMatches)
				{
					lbFiles.SelectedIndex = index;
					filecontextMenuStrip.Show(Cursor.Position);
				}
			}
		}

		private void lbFiles_MouseDoubleClick(object sender, MouseEventArgs e)
		{
			int index = lbFiles.IndexFromPoint(e.Location);
			if (index != ListBox.NoMatches)
			{
				DBEntry entry = (DBEntry)((DataRowView)lbFiles.Items[index])["Key"];
				txtCurEntry.Text = entry.FileName;
				txtCurDefinition.Text = entry.BuildName;

				SetSource(GetEntry());
			}
		}

		#endregion

		#region Command Actions
		private void LoadFiles(IEnumerable<string> fileNames)
		{
			UpdateListBox();

			if (lbFiles.Items.Count == 0)
				return;

			//Refresh the data if the file was reloaded
			if (LoadedEntry != null && fileNames.Any(x => x.Equals(LoadedEntry.FileName, IGNORECASE)))
			{
				var entry = (DBEntry)lbFiles.SelectedValue;
				txtCurEntry.Text = entry.FileName;
				txtCurDefinition.Text = entry.BuildName;
				txtStats.Text = $"{entry.Data.Columns.Count} fields, {entry.Data.Rows.Count} rows";

				SetSource(GetEntry());
			}

			//Current file is no longer open
			if (GetEntry() == null)
			{
				LoadedEntry = null;
				SetSource(null);
			}

			//Load the first item if no data exists
			if (LoadedEntry == null && lbFiles.Items.Count > 0)
			{
				lbFiles.SetSelected(0, true);

				var entry = (DBEntry)lbFiles.SelectedValue;
				txtCurEntry.Text = entry.FileName;
				txtCurDefinition.Text = entry.BuildName;
				txtStats.Text = $"{entry.Data.Columns.Count} fields, {entry.Data.Rows.Count} rows";

				SetSource(GetEntry());
			}

			//Preset options
			if (LoadedEntry != null)
				txtCurDefinition.Text = LoadedEntry.BuildName;
		}

		private void SaveFile(bool saveas = true)
		{
			if (!IsLoaded) return;
			bool save = !saveas;

 if save as
			if (saveas)
			{
				using (var sfd = new SaveFileDialog())
				{
					sfd.InitialDirectory = Path.GetDirectoryName(LoadedEntry.SavePath);
					sfd.FileName = LoadedEntry.SavePath;

					string ext = Path.GetExtension(LoadedEntry.FilePath).TrimStart('.');
					switch (ext.ToLower())
					{
						case "dbc":
							sfd.Filter = "DBC Files|*.dbc";
							break;
						case "db2":
							sfd.Filter = "DB2 Files|*.db2";
							break;
						case "adb":
							sfd.Filter = "ADB Files|*.adb";
							break;
						case "wdb":
						case "bin":
							MessageBox.Show($"Saving is not implemented for {ext.ToUpper()} files.");
							return;
					}

					if (sfd.ShowDialog(this) == DialogResult.OK)
					{
						save = true;
						LoadedEntry.SavePath = sfd.FileName;
					}
				}
			}

			if (save)
			{
				ProgressBarHandle(true, "Saving file...");
				Task.Factory.StartNew(() => new DBReader().Write(LoadedEntry, LoadedEntry.SavePath))
				.ContinueWith(x =>
				{
					ProgressBarHandle(false);
					LoadedEntry.Changed = false;
					UpdateListBox();

					if (x.IsFaulted)
						MessageBox.Show($"Error exporting to file {x.Exception.Message}");

				}, TaskScheduler.FromCurrentSynchronizationContext());
			}
		}

		private void SaveAll()
		{
			using (var fbd = new FolderBrowserDialog())
			{
				if (fbd.ShowDialog(this) == DialogResult.OK)
				{
					ProgressBarHandle(true, "Saving files...");

					Task.Run(() => Database.SaveFiles(fbd.SelectedPath))
						.ContinueWith(x =>
						{
							if (x.Result.Count > 0)
								new ErrorReport(x.Result).ShowDialog(this);

							ProgressBarHandle(false);
						}, TaskScheduler.FromCurrentSynchronizationContext());
				}
			}
		}

		private void GotoLine()
		{
			if (!IsLoaded) return;

			int id = 0;
			string res = "";
			if (ShowInputDialog("Id:", "Go to Id", 0.ToString(), ref res) == DialogResult.OK)
			{
				if (int.TryParse(res, out id)) //Ensure the result is an integer
				{
					int index = _bindingsource.Find(LoadedEntry.Key, id); //See if the Id exists
					if (index >= 0)
						advancedDataGridView.SelectRow(index);
					else
						MessageBox.Show($"Id {id} doesn't exist.");
				}
				else
					MessageBox.Show($"Invalid Id.");
			}
		}

		private void Find()
		{
			if (IsLoaded)
				FormHandler.Show<FindReplace>(false);
		}

		private void Replace()
		{
			if (IsLoaded)
				FormHandler.Show<FindReplace>(true);
		}

		private void Reload()
		{
			if (!IsLoaded) return;

			ProgressBarHandle(true, "Reloading file...");
			Task.Run(() => Database.LoadFiles(new string[] { LoadedEntry.FilePath }))
			.ContinueWith(x =>
			{
				if (x.Result.Count > 0)
					new ErrorReport(x.Result).ShowDialog(this);

				LoadFiles(openFileDialog.FileNames);
				ProgressBarHandle(false);

			}, TaskScheduler.FromCurrentSynchronizationContext());
		}

		private void CloseFile()
		{
			if (!string.IsNullOrWhiteSpace(_bindingsource.Filter))
				_bindingsource.RemoveFilter();

			if (_bindingsource.IsSorted)
				_bindingsource.RemoveSort();

			if (LoadedEntry != null)
			{
				LoadedEntry.Dispose();
				Database.Entries.Remove(LoadedEntry);
				Database.Entries.TrimExcess();
			}

			SetSource(null);
			UpdateListBox();
		}

		private void CloseAllFiles()
		{
			if (!string.IsNullOrWhiteSpace(_bindingsource.Filter))
				_bindingsource.RemoveFilter();

			if (_bindingsource.IsSorted)
				_bindingsource.RemoveSort();

			for (int i = 0; i < Database.Entries.Count; i++)
				Database.Entries[i].Dispose();

			Database.Entries.Clear();
			Database.Entries.TrimExcess();

			SetSource(null);
			UpdateListBox();
		}

		private void Undo()
		{
			advancedDataGridView.Undo();
		}

		private void Redo()
		{
			advancedDataGridView.Redo();
		}

		private void InsertLine()
		{
			if (!IsLoaded) return;

			string res = "";
			if (ShowInputDialog("Id:", "Id to insert", "1", ref res) == DialogResult.OK)
			{
				int keyIndex = advancedDataGridView.Columns[LoadedEntry.Key].Index;

				if (!int.TryParse(res, out int id) || id < 0 /*|| !advancedDataGridView.ValidValue(keyIndex, id)*/)
				{
					MessageBox.Show($"Invalid Id. Out of range of the column min/max value.");
				}
				else
				{
					int index = _bindingsource.Find(LoadedEntry.Key, id); //See if the Id exists
					if (index < 0)
					{
						index = NewLine();
						advancedDataGridView.Rows[index].Cells[LoadedEntry.Key].Value = id;
						DefaultRowValues(index);

						advancedDataGridView.OnUserAddedRow(advancedDataGridView.Rows[index]);

						if (!LoadedEntry.Changed)
						{
							LoadedEntry.Changed = true;
							UpdateListBox();
						}
					}

					advancedDataGridView.SelectRow(index);
				}
			}
		}

		private void InsertLineWHD()
		{
			if (!IsLoaded) return;

			// Ask user for the ID of the row to copy data from
			string sourceIdRes = _lastUsedSourceId; // Auto-fill with last used source ID
			if (ShowInputDialog("Source ID:", "ID of the row to copy data from", _lastUsedSourceId, ref sourceIdRes) != DialogResult.OK)
				return;

			if (!int.TryParse(sourceIdRes, out int sourceId) || sourceId < 0)
			{
				MessageBox.Show("Invalid source ID. Please enter a valid number.");
				return;
			}

			// Find the source row
			int sourceIndex = _bindingsource.Find(LoadedEntry.Key, sourceId);
			if (sourceIndex < 0)
			{
				MessageBox.Show($"Row with ID {sourceId} not found.");
				return;
			}

			DataRowView sourceRowView = (DataRowView)_bindingsource[sourceIndex];
			if (sourceRowView?.Row == null)
			{
				MessageBox.Show("Could not access source row data.");
				return;
			}

			// Ask user for the new ID - suggest next sequential ID if we have a previous one
			string suggestedNewId = _lastUsedNewId;
			if (!string.IsNullOrEmpty(_lastUsedNewId) && int.TryParse(_lastUsedNewId, out int lastId))
			{
				suggestedNewId = (lastId + 1).ToString(); // Suggest next sequential ID
			}
			
			string newIdRes = suggestedNewId;
			if (ShowInputDialog("New ID:", "ID for the new row", suggestedNewId, ref newIdRes) != DialogResult.OK)
				return;

			if (!int.TryParse(newIdRes, out int newId) || newId < 0)
			{
				MessageBox.Show("Invalid new ID. Please enter a valid number.");
				return;
			}

			// Check if new ID already exists
			int existingIndex = _bindingsource.Find(LoadedEntry.Key, newId);
			if (existingIndex >= 0)
			{
				MessageBox.Show($"Row with ID {newId} already exists.");
				return;
			}

			// Create new row manually to avoid DefaultRowValues() override
			var newRow = LoadedEntry.Data.NewRow();
			LoadedEntry.Data.Rows.Add(newRow);
			int newRowIndex = _bindingsource.Find(LoadedEntry.Key, newRow[LoadedEntry.Key]);
			
			// Set the new ID
			newRow[LoadedEntry.Key] = newId;

			// Copy data from source row (except the ID column)
			DataRow sourceRow = sourceRowView.Row;

			System.Diagnostics.Debug.WriteLine($"Copying data from source row {sourceId} to new row {newId}");

			for (int i = 0; i < LoadedEntry.Data.Columns.Count; i++)
			{
				if (LoadedEntry.Data.Columns[i].ColumnName == LoadedEntry.Key)
					continue; // Skip ID column

				// Get the source value
				object sourceValue = sourceRow[i];
				System.Diagnostics.Debug.WriteLine($"Column {i} ({LoadedEntry.Data.Columns[i].ColumnName}): Source = {sourceValue} (Type: {sourceValue?.GetType()})");

				// Copy the value from the source row
				if (sourceValue != null && sourceValue != DBNull.Value)
				{
					newRow[i] = sourceValue;
					System.Diagnostics.Debug.WriteLine($"  -> Copied to target: {newRow[i]}");
				}
				else
				{
					// If source is null, set to default value for the column type
					newRow[i] = LoadedEntry.Data.Columns[i].DefaultValue;
					System.Diagnostics.Debug.WriteLine($"  -> Set to default: {newRow[i]}");
				}
			}

			// Update the binding source to reflect the new row
			_bindingsource.Position = newRowIndex;
			advancedDataGridView.OnUserAddedRow(advancedDataGridView.Rows[newRowIndex]);

			if (!LoadedEntry.Changed)
			{
				LoadedEntry.Changed = true;
				UpdateListBox();
			}

			advancedDataGridView.SelectRow(newRowIndex);
			advancedDataGridView.Refresh();
			
			// Remember both IDs for next time
			_lastUsedSourceId = sourceIdRes;
			_lastUsedNewId = newIdRes;
		}

		private void DefaultRowValues(int index = -1)
		{
			if (!IsLoaded)
				return;

			if (advancedDataGridView.SelectedRows.Count == 1)
				index = advancedDataGridView.CurrentRow.Index;
			else if (advancedDataGridView.SelectedCells.Count == 1)
				index = advancedDataGridView.CurrentCell.OwningRow.Index;

			if (index == -1)
				return;

			for (int i = 0; i < advancedDataGridView.Columns.Count; i++)
			{
				if (advancedDataGridView.Columns[i].Name == LoadedEntry.Key)
					continue;

				advancedDataGridView.Rows[index].Cells[i].Value = advancedDataGridView.Columns[i].ValueType.DefaultValue();

				if (!LoadedEntry.Changed)
				{
					LoadedEntry.Changed = true;
					UpdateListBox();
				}
			}
		}

		private int NewLine()
		{
			if (!IsLoaded) return 0;

			var row = LoadedEntry.Data.NewRow();
			LoadedEntry.Data.Rows.Add(row);
			int index = _bindingsource.Find(LoadedEntry.Key, row[LoadedEntry.Key]);
			DefaultRowValues(index);
			advancedDataGridView.SelectRow(index);
			return index;
		}
		#endregion

		#region File Filter
		private void LoadBuilds()
		{
			var tables = lbFiles.Items.Cast<DataRowView>()
							.Select(x => ((DBEntry)x["Key"]).TableStructure)
							.OrderBy(x => x.Build)
							.Select(x => x.BuildText).Distinct();

			cbBuild.Items.Clear();
			cbBuild.Items.Add("");
			cbBuild.Items.AddRange(tables.ToArray());
		}

		private void txtFilter_TextChanged(object sender, EventArgs e)
		{
			((BindingSource)lbFiles.DataSource).Filter = $"([Value] LIKE '%{txtFilter.Text}%') AND [Value] LIKE '%{cbBuild.Text}%'";
		}

		private void cbBuild_SelectedIndexChanged(object sender, EventArgs e)
		{
			((BindingSource)lbFiles.DataSource).Filter = $"([Value] LIKE '%{txtFilter.Text}%') AND [Value] LIKE '%{cbBuild.Text}%'";
		}

		private void btnReset_Click(object sender, EventArgs e)
		{
			txtFilter.Text = "";
			cbBuild.Text = "";
		}
		#endregion

		private void LoadColumnSizeDropdown()
		{
			cbColumnMode.Items.Add(new KeyValuePair<string, DataGridViewAutoSizeColumnsMode>("None", DataGridViewAutoSizeColumnsMode.None));
			cbColumnMode.Items.Add(new KeyValuePair<string, DataGridViewAutoSizeColumnsMode>("Column Header", DataGridViewAutoSizeColumnsMode.ColumnHeader));
			cbColumnMode.Items.Add(new KeyValuePair<string, DataGridViewAutoSizeColumnsMode>("Displayed Cells", DataGridViewAutoSizeColumnsMode.DisplayedCells));
			cbColumnMode.Items.Add(new KeyValuePair<string, DataGridViewAutoSizeColumnsMode>("Displayed Cells Except Header", DataGridViewAutoSizeColumnsMode.DisplayedCellsExceptHeader));

			cbColumnMode.ValueMember = "Value";
			cbColumnMode.DisplayMember = "Key";
			cbColumnMode.SelectedIndex = 0;
		}

		private void UpdateListBox()
		{
			DataTable dt = new DataTable();
			dt.Columns.Add("Key", typeof(DBEntry));
			dt.Columns.Add("Value", typeof(string));

			var entries = Database.Entries.OrderBy(x => x.Build).ThenBy(x => x.FileName);
			foreach (var entry in entries)
				dt.Rows.Add(entry, $"{entry.FileName} - {entry.BuildName}{(entry.Changed ? "*" : "")}");

			lbFiles.BeginUpdate();
			lbFiles.DataSource = new BindingSource(dt, null);

			if (Database.Entries.Count > 0)
			{
				lbFiles.ValueMember = "Key";
				lbFiles.DisplayMember = "Value";
			}
			else
			{
				((BindingSource)lbFiles.DataSource).DataSource = null;
				((BindingSource)lbFiles.DataSource).Clear();
			}

			lbFiles.EndUpdate();

			LoadBuilds();
		}

		private void KeyDownEvent(object sender, KeyEventArgs e)
		{
			if (e.Control && e.KeyCode == Keys.S) //Save
				SaveFile(false);
			else if (e.Control && e.KeyCode == Keys.G) //Goto
				GotoLine();
			else if (e.Control && e.Shift && e.KeyCode == Keys.S) //Save All
				SaveAll();
			else if (e.Control && e.KeyCode == Keys.F) //Find
				Find();
			else if (e.Control && e.KeyCode == Keys.H) //Replace
				Replace();
			else if (e.Control && e.KeyCode == Keys.R) //Reload
				Reload();
			else if (e.Control && e.KeyCode == Keys.W) //Close
				CloseFile();
			else if (e.Control && e.KeyCode == Keys.Z) //Undo
				Undo();
			else if ((e.Control && e.Shift && e.KeyCode == Keys.Z) || (e.Control && e.KeyCode == Keys.Y)) //Redo
				Redo();
			else if (e.Control && e.KeyCode == Keys.N) //Newline
				NewLine();
			else if (e.Control && e.KeyCode == Keys.I) //Insert
				InsertLine();
			else if (e.KeyCode == Keys.F12) //Save As
				SaveFile();
			else if (e.Control && e.Shift && e.KeyCode == Keys.W) //Close All
				CloseAllFiles();
		}

		public void ProgressBarHandle(bool start, string currentTask = "", bool clear = true)
		{
			if (start)
				progressBar.Start();
			else
				progressBar.Stop(clear);

			lblCurrentProcess.Text = currentTask;
			lblCurrentProcess.Visible = !string.IsNullOrWhiteSpace(currentTask) && start;

			menuStrip.Enabled = !start;
			columnFilter.Enabled = !start;
			gbSettings.Enabled = !start;
			gbFilter.Enabled = !start;
			advancedDataGridView.ReadOnly = start;
			advancedDataGridView.Refresh();
		}

		private void AutoRun()
		{
			if (InstanceManager.AutoRun.Any(x => File.Exists(x)))
			{
				//Dequeue all stored files
				IEnumerable<string> filenames = InstanceManager.GetFilesToOpen();

				//See if we can use an existing LoadDefinition
				var loaddef = FormHandler.GetForm<LoadDefinition>();
				if (loaddef != null)
				{
					loaddef.UpdateFiles(filenames);
					return;
				}

				//Load definition picker
				using (var loaddefs = new LoadDefinition())
				{
					loaddefs.Files = filenames;
					if (loaddefs.ShowDialog(this) != DialogResult.OK)
						return;
					else
						filenames = loaddefs.Files;
				}

				//Load the files
				ProgressBarHandle(true, "Loading files...");
				Task.Run(() => Database.LoadFiles(filenames))
				.ContinueWith(x =>
				{
					if (x.Result.Count > 0)
						new ErrorReport(x.Result).ShowDialog(this);

					LoadFiles(filenames);
					ProgressBarHandle(false);

				}, TaskScheduler.FromCurrentSynchronizationContext());
			}
		}

		private void Watcher()
		{
			watcher = new FileSystemWatcher
			{
				Path = Path.GetDirectoryName(DEFINITION_DIR),
				NotifyFilter = NotifyFilters.LastWrite,
				Filter = "*.xml",
				EnableRaisingEvents = true
			};
			watcher.Changed += delegate { Task.Run(() => Database.LoadDefinitions()); };
		}

		private void LoadRecentList()
		{
			recentToolStripMenuItem.DropDownItems.Clear();

			// Apply dark theme to the recent files menu item itself
			recentToolStripMenuItem.BackColor = DarkTheme.MenuBackground;
			recentToolStripMenuItem.ForeColor = DarkTheme.Text;

			// create
			if (Properties.Settings.Default.RecentFiles == null)
			{
				Properties.Settings.Default.RecentFiles = new System.Collections.Specialized.StringCollection();
				Properties.Settings.Default.Save();
				recentToolStripMenuItem.Visible = false;
				return;
			}

			recentToolStripMenuItem.Visible = Properties.Settings.Default.RecentFiles.Count > 0;

			foreach (var recent in Properties.Settings.Default.RecentFiles)
			{
				if (!File.Exists(recent))
					continue;

				ToolStripMenuItem menuItem = new ToolStripMenuItem(recent, null, loadRecentFilesToolStripMenuItem_Click)
				{
					Tag = recent,
					DisplayStyle = ToolStripItemDisplayStyle.Text,
					ForeColor = DarkTheme.Text,
					BackColor = DarkTheme.MenuBackground
				};
				recentToolStripMenuItem.DropDownItems.Add(menuItem);
			}
		}

		private void UpdateRecentList(string[] files)
		{
			// create list of all recent files. newest first
			string[] recentTmp = files;
			Array.Resize(ref recentTmp, Properties.Settings.Default.RecentFiles.Count + recentTmp.Length);
			Properties.Settings.Default.RecentFiles.CopyTo(recentTmp, files.Length);

			// distinct and remove non-existant, take first 10
			var recentFiles = recentTmp.Distinct().Where(x => File.Exists(x)).Take(10);

			// take 10 most recent files
			Properties.Settings.Default.RecentFiles.Clear();
			Properties.Settings.Default.RecentFiles.AddRange(recentFiles.ToArray());

			LoadRecentList();
		}

		#region Enhanced Editing Features
		
		private void InitializeEnhancedEditing()
		{
			if (advancedDataGridView != null)
			{
				// Enable multi-selection and cell selection
				advancedDataGridView.SelectionMode = DataGridViewSelectionMode.RowHeaderSelect;
				advancedDataGridView.MultiSelect = true;
				advancedDataGridView.AllowUserToAddRows = true;
				advancedDataGridView.AllowUserToDeleteRows = true;
				
				// Add event handlers for enhanced editing
				advancedDataGridView.MouseDown += AdvancedDataGridView_MouseDown;
				advancedDataGridView.MouseMove += AdvancedDataGridView_MouseMove;
				advancedDataGridView.MouseUp += AdvancedDataGridView_MouseUp;
				advancedDataGridView.KeyDown += AdvancedDataGridView_KeyDown;
				advancedDataGridView.CellMouseDown += AdvancedDataGridView_CellMouseDown;
				advancedDataGridView.SelectionChanged += AdvancedDataGridView_SelectionChanged;
				advancedDataGridView.DragDrop += AdvancedDataGridView_DragDrop;
				advancedDataGridView.DragEnter += AdvancedDataGridView_DragEnter;
				advancedDataGridView.AllowDrop = true;
			}
		}

		private void AdvancedDataGridView_MouseDown(object sender, MouseEventArgs e)
		{
			if (e.Button == MouseButtons.Left)
			{
				// Only start drag if there are selected rows
				if (_selectedRows.Count > 0)
				{
					_dragStartPoint = e.Location;
				}
				else
				{
					_dragStartPoint = Point.Empty;
				}
			}
		}

		private void AdvancedDataGridView_MouseMove(object sender, MouseEventArgs e)
		{
			if (e.Button == MouseButtons.Left && _dragStartPoint != Point.Empty)
			{
				int distance = Math.Abs(e.X - _dragStartPoint.X) + Math.Abs(e.Y - _dragStartPoint.Y);
				if (distance > 5)
				{
					DataTable dragData = GetSelectedRowsData();
					if (dragData != null)
					{
						advancedDataGridView.DoDragDrop(dragData, DragDropEffects.Copy | DragDropEffects.Move);
					}
					else
					{
						// Reset drag state if no valid data to drag
						_dragStartPoint = Point.Empty;
					}
				}
			}
		}

		private void AdvancedDataGridView_MouseUp(object sender, MouseEventArgs e)
		{
			_dragStartPoint = Point.Empty;
		}

		private void AdvancedDataGridView_CellMouseDown(object sender, DataGridViewCellMouseEventArgs e)
		{
			if (e.RowIndex >= 0)
			{
				// Check if clicking on a cell (not row header)
				if (e.ColumnIndex >= 0)
				{
					// Cell selection mode
					_isCellSelectionMode = true;
					
					// Clear previous selection if not using modifier keys
					if (Control.ModifierKeys == Keys.None)
					{
						_selectedRows.Clear();
						_selectedColumns.Clear();
					}
					
					if (Control.ModifierKeys == Keys.Control)
					{
						// Multi-select cells with Ctrl
						if (_selectedRows.Contains(e.RowIndex) && _selectedColumns.Contains(e.ColumnIndex))
						{
							_selectedRows.Remove(e.RowIndex);
							_selectedColumns.Remove(e.ColumnIndex);
						}
						else
						{
							_selectedRows.Add(e.RowIndex);
							_selectedColumns.Add(e.ColumnIndex);
						}
					}
					else if (Control.ModifierKeys == Keys.Shift)
					{
						// Range select cells with Shift
						if (_selectedRows.Count > 0 && _selectedColumns.Count > 0)
						{
							int startRow = _selectedRows.Min();
							int endRow = _selectedRows.Max();
							int startCol = _selectedColumns.Min();
							int endCol = _selectedColumns.Max();
							
							_selectedRows.Clear();
							_selectedColumns.Clear();
							
							for (int i = Math.Min(startRow, e.RowIndex); i <= Math.Max(endRow, e.RowIndex); i++)
							{
								for (int j = Math.Min(startCol, e.ColumnIndex); j <= Math.Max(endCol, e.ColumnIndex); j++)
								{
									_selectedRows.Add(i);
									_selectedColumns.Add(j);
								}
							}
						}
						else
						{
							_selectedRows.Add(e.RowIndex);
							_selectedColumns.Add(e.ColumnIndex);
						}
					}
					else
					{
						// Single cell select
						_selectedRows.Clear();
						_selectedColumns.Clear();
						_selectedRows.Add(e.RowIndex);
						_selectedColumns.Add(e.ColumnIndex);
					}
				}
				else
				{
					// Row selection mode (clicking on row header)
					_isCellSelectionMode = false;
					
					// Clear previous selection if not using modifier keys
					if (Control.ModifierKeys == Keys.None)
					{
						_selectedRows.Clear();
						_selectedColumns.Clear();
					}
					
					if (Control.ModifierKeys == Keys.Control)
					{
						// Multi-select rows with Ctrl
						if (_selectedRows.Contains(e.RowIndex))
							_selectedRows.Remove(e.RowIndex);
						else
							_selectedRows.Add(e.RowIndex);
					}
					else if (Control.ModifierKeys == Keys.Shift)
					{
						// Range select rows with Shift
						if (_selectedRows.Count > 0)
						{
							int startRow = _selectedRows.Min();
							int endRow = _selectedRows.Max();
							_selectedRows.Clear();
							
							for (int i = Math.Min(startRow, e.RowIndex); i <= Math.Max(endRow, e.RowIndex); i++)
							{
								_selectedRows.Add(i);
							}
						}
						else
						{
							_selectedRows.Add(e.RowIndex);
						}
					}
					else
					{
						// Single row select
						_selectedRows.Clear();
						_selectedRows.Add(e.RowIndex);
					}
				}
				
				UpdateSelection();
			}
		}

		private void AdvancedDataGridView_SelectionChanged(object sender, EventArgs e)
		{
			// Update our internal selection tracking
			_selectedRows.Clear();
			_selectedColumns.Clear();
			
			// Create a copy of selected cells to avoid modification during enumeration
			var selectedCells = new List<DataGridViewCell>();
			foreach (DataGridViewCell cell in advancedDataGridView.SelectedCells)
			{
				selectedCells.Add(cell);
			}
			
			// First, collect all selected rows and columns
			foreach (DataGridViewCell cell in selectedCells)
			{
				if (cell.RowIndex >= 0 && !_selectedRows.Contains(cell.RowIndex))
					_selectedRows.Add(cell.RowIndex);
				if (cell.ColumnIndex >= 0 && !_selectedColumns.Contains(cell.ColumnIndex))
					_selectedColumns.Add(cell.ColumnIndex);
			}
			
			// Determine if we're in cell selection mode based on the selection pattern
			// If we have cells selected but not all cells in the selected rows/columns, it's cell selection
			int totalPossibleCells = _selectedRows.Count * _selectedColumns.Count;
			_isCellSelectionMode = selectedCells.Count > 0 && selectedCells.Count < totalPossibleCells;
		}

		private void AdvancedDataGridView_KeyDown(object sender, KeyEventArgs e)
		{
			switch (e.KeyCode)
			{
				case Keys.C when e.Control:
					CopySelectedRows();
					e.Handled = true;
					break;
					
				case Keys.V when e.Control:
					PasteRows();
					e.Handled = true;
					break;
					
				case Keys.X when e.Control:
					CutSelectedRows();
					e.Handled = true;
					break;
					
				case Keys.Delete:
					DeleteSelectedRows();
					e.Handled = true;
					break;
					
				case Keys.A when e.Control:
					SelectAllRows();
					e.Handled = true;
					break;
					
				case Keys.D when e.Control:
					DuplicateSelectedRows();
					e.Handled = true;
					break;
			}
		}

		private DataTable GetSelectedRowsData()
		{
			if (LoadedEntry?.Data == null)
			{
				System.Diagnostics.Debug.WriteLine("Copy Debug: LoadedEntry.Data is null");
				return null;
			}
			
			if (_selectedRows.Count == 0)
			{
				System.Diagnostics.Debug.WriteLine("Copy Debug: No rows selected (_selectedRows.Count == 0)");
				return null;
			}
			
			// Debug output to understand what's being copied
			System.Diagnostics.Debug.WriteLine($"Copy Debug: _isCellSelectionMode={_isCellSelectionMode}, _selectedRows.Count={_selectedRows.Count}, _selectedColumns.Count={_selectedColumns.Count}");
			
			DataTable selectedData = LoadedEntry.Data.Clone();
			
			if (_isCellSelectionMode && _selectedColumns.Count > 0)
			{
				// Cell-based selection - create a table with the exact selected cells and their positions
				DataTable cellData = new DataTable();
				
				// Add columns to store the cell values and their original positions
				cellData.Columns.Add("Value", typeof(object));
				cellData.Columns.Add("OriginalRow", typeof(int));
				cellData.Columns.Add("OriginalCol", typeof(int));
				
				// Get the exact cells that are currently selected
				var selectedCells = new List<DataGridViewCell>();
				foreach (DataGridViewCell cell in advancedDataGridView.SelectedCells)
				{
					if (cell.RowIndex >= 0 && cell.ColumnIndex >= 0)
					{
						selectedCells.Add(cell);
					}
				}
				
				System.Diagnostics.Debug.WriteLine($"Copy Debug: Found {selectedCells.Count} selected cells");
				
				// Sort the selected cells to ensure consistent copy order
				selectedCells.Sort((a, b) => a.RowIndex.CompareTo(b.RowIndex) != 0 ? a.RowIndex.CompareTo(b.RowIndex) : a.ColumnIndex.CompareTo(b.ColumnIndex));
				
				// Add one row for each selected cell with their original positions
				foreach (DataGridViewCell cell in selectedCells)
				{
					if (cell.RowIndex < LoadedEntry.Data.Rows.Count && cell.ColumnIndex < LoadedEntry.Data.Columns.Count)
					{
						DataRow newRow = cellData.NewRow();
						DataRow sourceRow = LoadedEntry.Data.Rows[cell.RowIndex];
						object cellValue = sourceRow[cell.ColumnIndex];
						newRow["Value"] = cellValue;
						newRow["OriginalRow"] = cell.RowIndex;
						newRow["OriginalCol"] = cell.ColumnIndex;
						cellData.Rows.Add(newRow);
						System.Diagnostics.Debug.WriteLine($"Copy Debug: Copied cell at row {cell.RowIndex}, col {cell.ColumnIndex} with value: {cellValue}");
					}
				}
				
				System.Diagnostics.Debug.WriteLine($"Copy Debug: cellData created with {cellData.Rows.Count} rows (one per selected cell) and {cellData.Columns.Count} columns");
				return cellData;
			}
			else
			{
				// Row-based selection - copy entire rows
				foreach (int rowIndex in _selectedRows.OrderBy(x => x))
				{
					if (rowIndex < LoadedEntry.Data.Rows.Count)
					{
						selectedData.ImportRow(LoadedEntry.Data.Rows[rowIndex]);
					}
				}
				System.Diagnostics.Debug.WriteLine($"Copy Debug: selectedData created with {selectedData.Rows.Count} rows and {selectedData.Columns.Count} columns");
			}
			
			return selectedData;
		}

		private void CopySelectedRows()
		{
			if (_selectedRows.Count == 0 || LoadedEntry?.Data == null) return;
			
			_clipboardData = GetSelectedRowsData();
			if (_clipboardData == null) return;
			
			// Also copy to system clipboard as CSV
			StringBuilder csv = new StringBuilder();
			foreach (DataRow row in _clipboardData.Rows)
			{
				csv.AppendLine(string.Join(",", row.ItemArray.Select(x => $"\"{x}\"")));
			}
			
			Clipboard.SetText(csv.ToString());
		}

		private void CutSelectedRows()
		{
			CopySelectedRows();
			// Mark rows for deletion (don't actually delete until paste)
		}

		private void PasteRows()
		{
			if (_clipboardData == null) return;
			
			// Determine starting position for pasting
			int startRow = _selectedRows.Count > 0 ? _selectedRows.Min() : LoadedEntry.Data.Rows.Count;
			int startCol = _selectedColumns.Count > 0 ? _selectedColumns.Min() : 0;
			
			// Calculate how many rows and columns to paste (exact amount copied)
			int rowsToPaste = _clipboardData.Rows.Count;
			int colsToPaste = _clipboardData.Columns.Count;
			
			// Debug output to understand what's being pasted
			System.Diagnostics.Debug.WriteLine($"Paste Debug: rowsToPaste={rowsToPaste}, colsToPaste={colsToPaste}");
			System.Diagnostics.Debug.WriteLine($"Paste Debug: _isCellSelectionMode={_isCellSelectionMode}, _selectedRows.Count={_selectedRows.Count}, _selectedColumns.Count={_selectedColumns.Count}");
			
			// If we're in cell selection mode, paste to the current selection starting from the first selected cell
			if (_isCellSelectionMode && _selectedRows.Count > 0 && _selectedColumns.Count > 0)
			{
				// Get the first selected cell as the starting point for pasting
				DataGridViewCell firstCell = null;
				foreach (DataGridViewCell cell in advancedDataGridView.SelectedCells)
				{
					if (cell.RowIndex >= 0 && cell.ColumnIndex >= 0)
					{
						firstCell = cell;
						break;
					}
				}
				
				if (firstCell != null)
				{
					// Get the first cell's position as the paste starting point
					int pasteStartRow = firstCell.RowIndex;
					int pasteStartCol = firstCell.ColumnIndex;
					
					// Find the minimum row and column from the original selection to calculate offsets
					int minOriginalRow = int.MaxValue;
					int minOriginalCol = int.MaxValue;
					
					foreach (DataRow row in _clipboardData.Rows)
					{
						int originalRow = (int)row["OriginalRow"];
						int originalCol = (int)row["OriginalCol"];
						if (originalRow < minOriginalRow) minOriginalRow = originalRow;
						if (originalCol < minOriginalCol) minOriginalCol = originalCol;
					}
					
					// Paste each cell preserving the original layout
					foreach (DataRow sourceRow in _clipboardData.Rows)
					{
						int originalRow = (int)sourceRow["OriginalRow"];
						int originalCol = (int)sourceRow["OriginalCol"];
						object value = sourceRow["Value"];
						
						// Calculate the target position based on the original layout
						int targetRow = pasteStartRow + (originalRow - minOriginalRow);
						int targetCol = pasteStartCol + (originalCol - minOriginalCol);
						
						// Check bounds and paste the value
						if (targetRow >= 0 && targetRow < LoadedEntry.Data.Rows.Count && 
						    targetCol >= 0 && targetCol < LoadedEntry.Data.Columns.Count)
						{
							// Skip ID columns (unique constraints) - don't override them
							if (!LoadedEntry.Data.Columns[targetCol].Unique)
							{
								DataRow targetDataRow = LoadedEntry.Data.Rows[targetRow];
								targetDataRow[targetCol] = value;
								System.Diagnostics.Debug.WriteLine($"Paste Debug: Pasted value {value} to row {targetRow}, col {targetCol}");
							}
						}
					}
				}
			}
			else
			{
				// Row-based pasting - insert new rows
				// Only paste the exact number of rows that were copied
				int insertIndex = startRow;
				
				for (int i = 0; i < rowsToPaste; i++)
				{
					DataRow sourceRow = _clipboardData.Rows[i];
					DataRow newRow = LoadedEntry.Data.NewRow();
					
					// Copy all values except skip ID columns (unique constraints)
					for (int j = 0; j < sourceRow.ItemArray.Length; j++)
					{
						object value = sourceRow.ItemArray[j];
						
						// Skip ID columns (unique constraints) - let them keep their default values
						if (LoadedEntry.Data.Columns[j].Unique)
						{
							// Skip this column - leave it as default value
							continue;
						}
						
						newRow[j] = value;
					}
					
					LoadedEntry.Data.Rows.InsertAt(newRow, insertIndex++);
				}
			}
			
			// Refresh the grid
			advancedDataGridView.Refresh();
		}

		private void DeleteSelectedRows()
		{
			if (_selectedRows.Count == 0) return;
			
			// Delete in reverse order to maintain indices
			foreach (int rowIndex in _selectedRows.OrderByDescending(x => x))
			{
				if (rowIndex < LoadedEntry.Data.Rows.Count)
				{
					LoadedEntry.Data.Rows.RemoveAt(rowIndex);
				}
			}
			
			_selectedRows.Clear();
			advancedDataGridView.Refresh();
		}

		private void SelectAllRows()
		{
			_selectedRows.Clear();
			for (int i = 0; i < LoadedEntry.Data.Rows.Count; i++)
			{
				_selectedRows.Add(i);
			}
			UpdateSelection();
		}

		private void DuplicateSelectedRows()
		{
			if (_selectedRows.Count == 0) return;
			
			DataTable duplicateData = GetSelectedRowsData();
			int insertIndex = _selectedRows.Max() + 1;
			
			foreach (DataRow sourceRow in duplicateData.Rows)
			{
				DataRow newRow = LoadedEntry.Data.NewRow();
				
				// Copy all values except skip ID columns (unique constraints)
				for (int i = 0; i < sourceRow.ItemArray.Length; i++)
				{
					object value = sourceRow.ItemArray[i];
					
					// Skip ID columns (unique constraints) - let them keep their default values
					if (LoadedEntry.Data.Columns[i].Unique)
					{
						// Skip this column - leave it as default value
						continue;
					}
					
					newRow[i] = value;
				}
				
				LoadedEntry.Data.Rows.InsertAt(newRow, insertIndex++);
			}
			
			advancedDataGridView.Refresh();
		}

		private void UpdateSelection()
		{
			// Temporarily disable selection change events to prevent recursion
			advancedDataGridView.SelectionChanged -= AdvancedDataGridView_SelectionChanged;
			
			try
			{
				advancedDataGridView.ClearSelection();
				
				if (_isCellSelectionMode && _selectedColumns.Count > 0)
				{
					// Cell-based selection - create copies to avoid modification during enumeration
					var rowsToSelect = new List<int>(_selectedRows);
					var colsToSelect = new List<int>(_selectedColumns);
					
					foreach (int rowIndex in rowsToSelect)
					{
						foreach (int colIndex in colsToSelect)
						{
							if (rowIndex >= 0 && rowIndex < advancedDataGridView.Rows.Count && 
							    colIndex >= 0 && colIndex < advancedDataGridView.Columns.Count)
							{
								advancedDataGridView[colIndex, rowIndex].Selected = true;
							}
						}
					}
				}
				else if (_selectedRows.Count > 0)
				{
					// Row-based selection - create copy to avoid modification during enumeration
					var rowsToSelect = new List<int>(_selectedRows);
					
					foreach (int rowIndex in rowsToSelect)
					{
						if (rowIndex >= 0 && rowIndex < advancedDataGridView.Rows.Count)
						{
							advancedDataGridView.Rows[rowIndex].Selected = true;
						}
					}
				}
			}
			finally
			{
				// Re-enable selection change events
				advancedDataGridView.SelectionChanged += AdvancedDataGridView_SelectionChanged;
				
				// Force visual refresh
				advancedDataGridView.Invalidate();
			}
		}

		private void ApplyNumberPattern(DataTable data, int startRow, int count)
		{
			if (data.Rows.Count < 2) return;
			
			// Look for number patterns in the first column
			var firstColumn = data.Columns[0];
			if (firstColumn.DataType == typeof(int) || firstColumn.DataType == typeof(long))
			{
				var numbers = data.Rows.Cast<DataRow>().Select(r => Convert.ToInt64(r[0])).ToList();
				
				if (numbers.Count >= 2)
				{
					long difference = numbers[1] - numbers[0];
					
					// Apply pattern
					for (int i = 0; i < count; i++)
					{
						if (startRow + i < LoadedEntry.Data.Rows.Count)
						{
							long newValue = numbers[0] + (difference * i);
							LoadedEntry.Data.Rows[startRow + i][0] = newValue;
						}
					}
				}
			}
		}

		private void AdvancedDataGridView_DragDrop(object sender, DragEventArgs e)
		{
			if (e.Data.GetDataPresent(typeof(DataTable)))
			{
				DataTable draggedData = (DataTable)e.Data.GetData(typeof(DataTable));
				Point clientPoint = advancedDataGridView.PointToClient(new Point(e.X, e.Y));
				DataGridView.HitTestInfo hitTest = advancedDataGridView.HitTest(clientPoint.X, clientPoint.Y);
				
				if (hitTest.RowIndex >= 0)
				{
					int insertIndex = hitTest.RowIndex;
					
					// Insert dragged data
					foreach (DataRow sourceRow in draggedData.Rows)
					{
						DataRow newRow = LoadedEntry.Data.NewRow();
						
						// Copy all values except skip ID columns (unique constraints)
						for (int i = 0; i < sourceRow.ItemArray.Length; i++)
						{
							object value = sourceRow.ItemArray[i];
							
							// Skip ID columns (unique constraints) - let them keep their default values
							if (LoadedEntry.Data.Columns[i].Unique)
							{
								// Skip this column - leave it as default value
								continue;
							}
							
							newRow[i] = value;
						}
						
						LoadedEntry.Data.Rows.InsertAt(newRow, insertIndex++);
					}
					
					// Apply number patterns if detected
					ApplyNumberPattern(draggedData, insertIndex - draggedData.Rows.Count, draggedData.Rows.Count);
					
					advancedDataGridView.Refresh();
				}
			}
		}

		private void AdvancedDataGridView_DragEnter(object sender, DragEventArgs e)
		{
			if (e.Data.GetDataPresent(typeof(DataTable)))
			{
				e.Effect = DragDropEffects.Copy;
			}
		}

		private object GenerateUniqueValue(DataTable table, int columnIndex, object originalValue)
		{
			var column = table.Columns[columnIndex];
			var dataType = column.DataType;
			
			// Get all existing values in this column
			var existingValues = table.Rows.Cast<DataRow>()
				.Select(row => row[columnIndex])
				.Where(val => val != null && val != DBNull.Value)
				.ToList();
			
			// Try to find a unique value
			if (dataType == typeof(int) || dataType == typeof(long))
			{
				long originalNum = Convert.ToInt64(originalValue);
				long newValue = originalNum;
				
				// Find the next available number
				while (existingValues.Contains(newValue))
				{
					newValue++;
				}
				
				return Convert.ChangeType(newValue, dataType);
			}
			else if (dataType == typeof(string))
			{
				string originalStr = originalValue.ToString();
				string newValue = originalStr;
				int counter = 1;
				
				// Find a unique string
				while (existingValues.Contains(newValue))
				{
					newValue = $"{originalStr}_{counter}";
					counter++;
				}
				
				return newValue;
			}
			else
			{
				// For other types, try to append a timestamp
				return $"{originalValue}_{DateTime.Now.Ticks}";
			}
		}

		#endregion
	}
}
