using System;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace NotDefteri
{
    public class DocumentManager
    {
        public string? CurrentPath { get; private set; }
        public bool IsDirty { get; private set; }
        public string Title => string.IsNullOrWhiteSpace(CurrentPath)
            ? "Adsız - Not Defteri"
            : $"{Path.GetFileName(CurrentPath)} - Not Defteri";

        private readonly RichTextBox _editor;

        public DocumentManager(RichTextBox editor)
        {
            _editor = editor;
            MarkClean();
        }

        public void MarkDirty() => IsDirty = true;
        public void MarkClean() => IsDirty = false;

        public bool NewWithPromptIfDirty(Form owner)
        {
            if (!PromptSaveIfDirty(owner)) return false;
            _editor.Clear();
            CurrentPath = null;
            MarkClean();
            return true;
        }

        public bool OpenWithPrompt(Form owner)
        {
            if (!PromptSaveIfDirty(owner)) return false;

            using var ofd = new OpenFileDialog
            {
                Title = "Dosya Aç",
                Filter = "RTF Dosyaları (*.rtf)|*.rtf|Metin Dosyaları (*.txt)|*.txt|Tüm Dosyalar (*.*)|*.*",
                CheckFileExists = true
            };
            if (ofd.ShowDialog(owner) == DialogResult.OK)
            {
                var ext = Path.GetExtension(ofd.FileName).ToLowerInvariant();
                if (ext == ".rtf")
                    _editor.LoadFile(ofd.FileName, RichTextBoxStreamType.RichText);
                else
                    _editor.Text = File.ReadAllText(ofd.FileName, DetectEncoding(ofd.FileName));

                CurrentPath = ofd.FileName;
                MarkClean();
                return true;
            }
            return false;
        }

        public bool Save(Form owner)
        {
            if (string.IsNullOrWhiteSpace(CurrentPath))
                return SaveAs(owner);

            var ext = Path.GetExtension(CurrentPath!).ToLowerInvariant();
            if (ext == ".rtf")
                _editor.SaveFile(CurrentPath!, RichTextBoxStreamType.RichText);
            else
                File.WriteAllText(CurrentPath!, _editor.Text, new UTF8Encoding(false));

            MarkClean();
            return true;
        }

        public bool SaveAs(Form owner)
        {
            using var sfd = new SaveFileDialog
            {
                Title = "Farklı Kaydet",
                Filter = "RTF Dosyaları (*.rtf)|*.rtf|Metin Dosyaları (*.txt)|*.txt|Tüm Dosyalar (*.*)|*.*",
                AddExtension = true,
                DefaultExt = "txt",
                OverwritePrompt = true
            };
            if (!string.IsNullOrWhiteSpace(CurrentPath))
            {
                sfd.InitialDirectory = Path.GetDirectoryName(CurrentPath);
                sfd.FileName = Path.GetFileName(CurrentPath);
            }
            if (sfd.ShowDialog(owner) == DialogResult.OK)
            {
                var ext = Path.GetExtension(sfd.FileName).ToLowerInvariant();
                if (ext == ".rtf")
                    _editor.SaveFile(sfd.FileName, RichTextBoxStreamType.RichText);
                else
                    File.WriteAllText(sfd.FileName, _editor.Text, new UTF8Encoding(false));

                CurrentPath = sfd.FileName;
                MarkClean();
                return true;
            }
            return false;
        }

        public bool PromptSaveIfDirty(Form owner)
        {
            if (!IsDirty) return true;
            var dr = MessageBox.Show(owner,
                "Kaydedilmemiş değişiklikler var. Kaydetmek ister misiniz?",
                "Onay", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);

            if (dr == DialogResult.Cancel) return false;
            if (dr == DialogResult.Yes) return Save(owner);
            return true;
        }

        private static Encoding DetectEncoding(string path)
        {
            // Basit yaklaşım: UTF-8 (BOM'suz); BOM varsa .NET zaten algılar.
            return new UTF8Encoding(false);
        }
    }
}
