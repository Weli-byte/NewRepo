using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace NotDefteri
{
    public class MainForm : Form
    {
        private readonly RichTextBox editor = new()
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.None,
            Multiline = true,
            AcceptsTab = true,
            HideSelection = false,
            WordWrap = true,
            DetectUrls = false
        };

        private readonly MenuStrip menu = new();
        private readonly StatusStrip status = new();
        private readonly ToolStripStatusLabel lblPos = new("Satır 1, Sütun 1");
        private readonly ToolStripStatusLabel lblZoom = new("%100");
        private readonly ToolStripStatusLabel spring = new() { Spring = true };

        private readonly DocumentManager doc;
        private float zoom = 1.0f;

        // --- MRU (Son Dosyalar) ---
        private readonly ToolStripMenuItem recentMenu = new("Son Dosyalar");
        private readonly string mruFile =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NotDefteri", "recent.txt");
        private readonly int mruMax = 10;

        // --- Otomatik Kaydet ---
        private readonly Timer autoSaveTimer = new() { Interval = 2 * 60 * 1000 }; // 2 dk
        private ToolStripMenuItem? miAutoSave;

        // --- Tema ---
        private bool darkTheme = false;
        private ToolStripMenuItem? miDark;

        public MainForm()
        {
            Text = "Adsız - Not Defteri";
            Width = 1000; Height = 700;

            doc = new DocumentManager(editor);

            BuildMenu();
            status.Items.AddRange(new ToolStripItem[] { lblPos, spring, lblZoom });

            editor.TextChanged += (s, e) => { doc.MarkDirty(); UpdateTitle(); };
            editor.SelectionChanged += (s, e) => UpdateCaretInfo();
            editor.KeyDown += Editor_KeyDown_Zoom;

            FormClosing += (s, e) =>
            {
                if (!doc.PromptSaveIfDirty(this)) e.Cancel = true;
                SaveMru();
            };

            autoSaveTimer.Tick += (_, __) =>
            {
                if (!string.IsNullOrWhiteSpace(doc.CurrentPath) && doc.IsDirty) doc.Save(this);
            };

            Controls.Add(editor);
            Controls.Add(status);
            Controls.Add(menu);
            MainMenuStrip = menu;

            LoadMru();
            UpdateCaretInfo();
            UpdateTitle();
        }

        private void BuildMenu()
        {
            // DOSYA
            var mFile = new ToolStripMenuItem("Dosya(&D)");
            var miNew = new ToolStripMenuItem("Yeni", null, (_, __) => { if (doc.NewWithPromptIfDirty(this)) UpdateTitle(); })
            { ShortcutKeys = Keys.Control | Keys.N };

            var miOpen = new ToolStripMenuItem("Aç...", null, (_, __) =>
            {
                if (doc.OpenWithPrompt(this))
                {
                    AddToMru(doc.CurrentPath!);
                    UpdateTitle(); UpdateCaretInfo();
                }
            })
            { ShortcutKeys = Keys.Control | Keys.O };

            var miSave = new ToolStripMenuItem("Kaydet", null, (_, __) =>
            {
                if (doc.Save(this)) { AddToMru(doc.CurrentPath!); UpdateTitle(); }
            })
            { ShortcutKeys = Keys.Control | Keys.S };

            var miSaveAs = new ToolStripMenuItem("Farklı Kaydet...", null, (_, __) =>
            {
                if (doc.SaveAs(this)) { AddToMru(doc.CurrentPath!); UpdateTitle(); }
            })
            { ShortcutKeys = Keys.Control | Keys.Shift | Keys.S };

            miAutoSave = new ToolStripMenuItem("Otomatik Kaydet (2 dk)") { CheckOnClick = true };
            miAutoSave.CheckedChanged += (_, __) => autoSaveTimer.Enabled = miAutoSave.Checked;

            var miExit = new ToolStripMenuItem("Çıkış", null, (_, __) => Close())
            { ShortcutKeys = Keys.Alt | Keys.F4 };

            // recent menu doldurma başlangıçta boş; LoadMru çağırınca dolacak
            mFile.DropDownItems.AddRange(new ToolStripItem[] {
                miNew, miOpen, new ToolStripSeparator(),
                miSave, miSaveAs, new ToolStripSeparator(),
                recentMenu, new ToolStripSeparator(),
                miAutoSave, new ToolStripSeparator(),
                miExit
            });

            // DÜZEN
            var mEdit = new ToolStripMenuItem("Düzen(&Z)");
            var miUndo = new ToolStripMenuItem("Geri Al", null, (_, __) => editor.Undo()) { ShortcutKeys = Keys.Control | Keys.Z };
            var miRedo = new ToolStripMenuItem("İleri Al", null, (_, __) => editor.Redo()) { ShortcutKeys = Keys.Control | Keys.Y };
            var miCut = new ToolStripMenuItem("Kes", null, (_, __) => editor.Cut()) { ShortcutKeys = Keys.Control | Keys.X };
            var miCopy = new ToolStripMenuItem("Kopyala", null, (_, __) => editor.Copy()) { ShortcutKeys = Keys.Control | Keys.C };
            var miPaste = new ToolStripMenuItem("Yapıştır", null, (_, __) => editor.Paste()) { ShortcutKeys = Keys.Control | Keys.V };
            var miDelete = new ToolStripMenuItem("Sil", null, (_, __) => editor.SelectedText = string.Empty) { ShortcutKeys = Keys.Delete };
            var miSelectAll = new ToolStripMenuItem("Tümünü Seç", null, (_, __) => editor.SelectAll()) { ShortcutKeys = Keys.Control | Keys.A };
            var miTimeDate = new ToolStripMenuItem("Saat/Tarih Ekle", null, (_, __) => editor.SelectedText = DateTime.Now.ToString()) { ShortcutKeys = Keys.F5 };
            var miFindReplace = new ToolStripMenuItem("Bul/Değiştir...", null, (_, __) => ShowFindReplace()) { ShortcutKeys = Keys.Control | Keys.F };

            mEdit.DropDownItems.AddRange(new ToolStripItem[]
            {
                miUndo, miRedo, new ToolStripSeparator(), miCut, miCopy, miPaste, miDelete,
                new ToolStripSeparator(), miSelectAll, new ToolStripSeparator(), miFindReplace, new ToolStripSeparator(), miTimeDate
            });

            // BİÇİM
            var mFormat = new ToolStripMenuItem("Biçim(&B)");
            var miWordWrap = new ToolStripMenuItem("Sözcük Kaydırmayı Aç/Kapat", null, (_, __) => { editor.WordWrap = !editor.WordWrap; })
            { Checked = true, CheckOnClick = true };
            var miFont = new ToolStripMenuItem("Yazı Tipi...", null, (_, __) => ChangeFont());
            mFormat.DropDownItems.AddRange(new ToolStripItem[] { miWordWrap, miFont });

            // GÖRÜNÜM
            var mView = new ToolStripMenuItem("Görünüm(&G)");
            var miZoomIn = new ToolStripMenuItem("Yakınlaştır", null, (_, __) => SetZoom(zoom + 0.1f)) { ShortcutKeys = Keys.Control | Keys.Add };
            var miZoomOut = new ToolStripMenuItem("Uzaklaştır", null, (_, __) => SetZoom(Math.Max(0.2f, zoom - 0.1f))) { ShortcutKeys = Keys.Control | Keys.Subtract };
            var miZoomReset = new ToolStripMenuItem("%100'e Sıfırla", null, (_, __) => SetZoom(1.0f)) { ShortcutKeys = Keys.Control | Keys.D0 };
            var miStatusBar = new ToolStripMenuItem("Durum Çubuğu", null, (_, __) => { status.Visible = !status.Visible; }) { Checked = true, CheckOnClick = true };
            miDark = new ToolStripMenuItem("Karanlık Tema") { CheckOnClick = true };
            miDark.CheckedChanged += (_, __) => { darkTheme = miDark.Checked; ApplyTheme(); };

            mView.DropDownItems.AddRange(new ToolStripItem[] { miZoomIn, miZoomOut, miZoomReset, new ToolStripSeparator(), miStatusBar, miDark });

            // YARDIM
            var mHelp = new ToolStripMenuItem("Yardım(&Y)");
            var miAbout = new ToolStripMenuItem("Hakkında", null, (_, __) =>
                MessageBox.Show(this, "Basit Not Defteri — C# WinForms\nVeli için hazırlandı\n© 2025", "Hakkında",
                MessageBoxButtons.OK, MessageBoxIcon.Information));
            mHelp.DropDownItems.Add(miAbout);

            menu.Items.AddRange(new ToolStripItem[] { mFile, mEdit, mFormat, mView, mHelp });
        }

        private void UpdateTitle() => Text = (doc.IsDirty ? "* " : string.Empty) + doc.Title;

        private void UpdateCaretInfo()
        {
            int index = editor.SelectionStart;
            int line = editor.GetLineFromCharIndex(index);
            int col = index - editor.GetFirstCharIndexFromLine(line);
            lblPos.Text = $"Satır {line + 1}, Sütun {col + 1}";
            lblZoom.Text = $"%{(int)(zoom * 100)}";
        }

        private void ChangeFont()
        {
            using var fd = new FontDialog { Font = editor.Font, ShowEffects = true };
            if (fd.ShowDialog(this) == DialogResult.OK) editor.Font = fd.Font;
        }

        private void SetZoom(float factor)
        {
            zoom = factor;
            try { editor.ZoomFactor = zoom; } catch { }
            UpdateCaretInfo();
        }

        private void ShowFindReplace()
        {
            using var dlg = new FindReplaceForm();
            dlg.FindNextClicked += (s, e) => FindNext(dlg.FoundText, dlg.MatchCase);
            dlg.ReplaceClicked += (s, e) => ReplaceOne(dlg.FoundText, dlg.ReplaceText, dlg.MatchCase);
            dlg.ReplaceAllClicked += (s, e) => ReplaceAll(dlg.FoundText, dlg.ReplaceText, dlg.MatchCase);
            dlg.ShowDialog(this);
        }

        private void FindNext(string query, bool matchCase)
        {
            if (string.IsNullOrEmpty(query)) return;
            var opts = matchCase ? RichTextBoxFinds.MatchCase : RichTextBoxFinds.None;
            int start = editor.SelectionStart + editor.SelectionLength;
            int idx = editor.Find(query, start, opts);
            if (idx < 0) idx = editor.Find(query, 0, opts);
            if (idx < 0) MessageBox.Show(this, "Bulunamadı.", "Bul", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void ReplaceOne(string find, string replace, bool matchCase)
        {
            if (string.IsNullOrEmpty(find)) return;
            if (editor.SelectedText.Length > 0 &&
                string.Equals(editor.SelectedText, find, matchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase))
            {
                editor.SelectedText = replace;
            }
            FindNext(find, matchCase);
        }

        private void ReplaceAll(string find, string replace, bool matchCase)
        {
            if (string.IsNullOrEmpty(find)) return;
            var comparison = matchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
            string text = editor.Text;
            int count = 0;
            int idx = text.IndexOf(find, 0, comparison);
            while (idx >= 0)
            {
                text = text.Remove(idx, find.Length).Insert(idx, replace);
                count++;
                idx = text.IndexOf(find, idx + replace.Length, comparison);
            }
            editor.Text = text;
            MessageBox.Show(this, $"{count} adet değiştirildi.", "Değiştir", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void Editor_KeyDown_Zoom(object? sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.Oemplus) { SetZoom(zoom + 0.1f); e.SuppressKeyPress = true; }
            else if (e.Control && e.KeyCode == Keys.OemMinus) { SetZoom(Math.Max(0.2f, zoom - 0.1f)); e.SuppressKeyPress = true; }
            else if (e.Control && e.KeyCode == Keys.D0) { SetZoom(1.0f); e.SuppressKeyPress = true; }
        }

        // ===== MRU (Son Dosyalar) =====
        private void LoadMru()
        {
            recentMenu.DropDownItems.Clear();
            try
            {
                if (File.Exists(mruFile))
                {
                    foreach (var line in File.ReadAllLines(mruFile))
                        AddToMru(line, save: false);
                }
            }
            catch { /* önemsemiyoruz */ }

            if (recentMenu.DropDownItems.Count == 0)
            {
                var empty = new ToolStripMenuItem("(boş)") { Enabled = false };
                recentMenu.DropDownItems.Add(empty);
            }
        }

        private void SaveMru()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(mruFile)!);
                using var sw = new StreamWriter(mruFile, false, new UTF8Encoding(false));
                int count = 0;
                foreach (ToolStripItem it in recentMenu.DropDownItems)
                {
                    if (it.Tag is string p)
                    {
                        sw.WriteLine(p);
                        if (++count >= mruMax) break;
                    }
                }
            }
            catch { }
        }

        private void AddToMru(string path, bool save = true)
        {
            // (boş) satırını temizle
            if (recentMenu.DropDownItems.Count == 1 && recentMenu.DropDownItems[0].Tag == null)
                recentMenu.DropDownItems.Clear();

            // varsa silip başa ekle
            foreach (ToolStripItem it in recentMenu.DropDownItems)
            {
                if (it.Tag as string == path) { recentMenu.DropDownItems.Remove(it); break; }
            }

            var item = new ToolStripMenuItem(path) { Tag = path, ToolTipText = path };
            item.Click += (_, __) =>
            {
                try
                {
                    var ext = Path.GetExtension(path).ToLowerInvariant();
                    if (ext == ".rtf")
                        editor.LoadFile(path, RichTextBoxStreamType.RichText);
                    else
                        editor.Text = File.ReadAllText(path);

                    doc.GetType().GetMethod("MarkClean")!.Invoke(doc, null); // temiz
                    typeof(DocumentManager).GetProperty("CurrentPath")!.SetValue(doc, path);
                    UpdateTitle();
                    AddToMru(path);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, $"Açılamadı:\n{ex.Message}");
                }
            };

            recentMenu.DropDownItems.Insert(0, item);

            // sınırla
            while (recentMenu.DropDownItems.Count > mruMax)
                recentMenu.DropDownItems.RemoveAt(recentMenu.DropDownItems.Count - 1);

            if (save) SaveMru();
        }

        // ===== Tema =====
        private void ApplyTheme()
        {
            if (darkTheme)
            {
                var bg = Color.FromArgb(18, 18, 18);
                var fg = Color.Gainsboro;
                BackColor = bg;
                ForeColor = fg;
                editor.BackColor = Color.FromArgb(24, 24, 24);
                editor.ForeColor = fg;
                menu.BackColor = bg; menu.ForeColor = fg;
                status.BackColor = bg; status.ForeColor = fg;
            }
            else
            {
                BackColor = SystemColors.Control;
                ForeColor = SystemColors.ControlText;
                editor.BackColor = Color.White;
                editor.ForeColor = Color.Black;
                menu.BackColor = SystemColors.Control; menu.ForeColor = SystemColors.ControlText;
                status.BackColor = SystemColors.Control; status.ForeColor = SystemColors.ControlText;
            }
        }
    }
}
