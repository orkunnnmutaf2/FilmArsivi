using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace FilmArsivi
{
   
    // Her formun başında Tema.Uygula(this); çağrılır; o formdaki tüm öğeler
    // (sonradan eklenenler dahil) otomatik olarak boyanır.
    // Renkleri değiştirmek için sadece aşağıdaki değerleri değiştirmeniz yeterli.
    public static class Tema
    {
        // ---------------- Renkler ----------------
        public static readonly Color Arkaplan     = Color.FromArgb(20, 20, 20);    // pencere arka planı
        public static readonly Color Panel        = Color.FromArgb(32, 32, 32);    // listeler, kutular
        public static readonly Color Kart         = Color.FromArgb(40, 40, 40);    // yorum kartları
        public static readonly Color Giris        = Color.FromArgb(48, 48, 48);    // yazı kutuları
        public static readonly Color Yazi         = Color.White;
        public static readonly Color SolukYazi     = Color.FromArgb(165, 165, 165); // açıklama yazıları
        public static readonly Color Kirmizi      = Color.FromArgb(229, 9, 20);    // Netflix kırmızısı
        public static readonly Color KirmiziKoyu  = Color.FromArgb(184, 7, 16);    // fare üstündeyken
        public static readonly Color Gri          = Color.FromArgb(64, 64, 64);    // ikincil butonlar
        public static readonly Color GriAcik      = Color.FromArgb(88, 88, 88);
        public static readonly Color Pasif        = Color.FromArgb(45, 45, 45);    // tıklanamayan buton

        // Kırmızı değil gri görünecek butonlar (önemsiz / geri alma işlemleri)
        private static readonly HashSet<string> IkincilButonlar = new HashSet<string>
        {
            "İptal", "Çıkış Yap", "Yeni", "Listeden Çıkar", "Puanı Sil"
        };

        // Aynı öğe iki kez boyanmasın diye boyananlar burada tutulur
        private static readonly ConditionalWeakTable<Control, object> boyananlar = new ConditionalWeakTable<Control, object>();

        public static void Uygula(Form form)
        {
            form.BackColor = Arkaplan;
            form.ForeColor = Yazi;
            KoyuBaslikCubugu(form);
            Boya(form);
        }

        // Bir öğeyi ve içindeki tüm öğeleri boyar; sonradan eklenecekleri de takip eder
        private static void Boya(Control c)
        {
            object isaret;
            if (boyananlar.TryGetValue(c, out isaret)) return;
            boyananlar.Add(c, new object());

            if (c is Button)
                ButonBoya((Button)c);
            else if (c is TextBox)
            {
                var t = (TextBox)c;
                t.BackColor = Giris;
                t.ForeColor = Yazi;
                t.BorderStyle = BorderStyle.FixedSingle;
            }
            else if (c is ListView)
                ListeGorunumuBoya((ListView)c);
            else if (c is ListBox) // CheckedListBox da bir ListBox'tır
            {
                var l = (ListBox)c;
                l.BackColor = Panel;
                l.ForeColor = Yazi;
                l.BorderStyle = BorderStyle.FixedSingle;
            }
            else if (c is ComboBox)
            {
                var cb = (ComboBox)c;
                cb.BackColor = Giris;
                cb.ForeColor = Yazi;
                cb.FlatStyle = FlatStyle.Flat;
            }
            else if (c is NumericUpDown)
            {
                c.BackColor = Giris;
                c.ForeColor = Yazi;
            }
            else if (c is GroupBox)
            {
                c.ForeColor = SolukYazi; // kutu başlığı
            }
            else if (c is LinkLabel)
            {
                var ll = (LinkLabel)c;
                ll.LinkColor = Kirmizi;
                ll.ActiveLinkColor = KirmiziKoyu;
            }
            else if (c is Label)
            {
                // Gri açıklama yazıları koyu zeminde okunacak tonda olsun
                if (c.ForeColor == Color.Gray || c.ForeColor == Color.DimGray)
                    c.ForeColor = SolukYazi;
                else if (c.Parent is GroupBox)
                    c.ForeColor = Yazi;

                // Giriş ekranındaki "Film Arşivi" yazısı logo gibi kırmızı
                if (c.Text == "Film Arşivi")
                    c.ForeColor = Kirmizi;
            }
            else if (c is PictureBox)
            {
                c.BackColor = Giris;
            }
            else if (c is FlowLayoutPanel)
            {
                c.BackColor = Panel;
            }
            else if (c is Panel)
            {
                // Yorum kartları
                c.BackColor = Kart;
            }

            foreach (Control alt in c.Controls)
                Boya(alt);

            // Bu öğeye sonradan eklenen öğeler de boyansın (ör. yeni yorum kartları)
            c.ControlAdded += (s, e) => Boya(e.Control);
        }

        private static void ButonBoya(Button b)
        {
            bool ikincil = IkincilButonlar.Contains(b.Text);
            Color normal = ikincil ? Gri : Kirmizi;
            Color uzerinde = ikincil ? GriAcik : KirmiziKoyu;

            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = uzerinde;
            b.FlatAppearance.MouseDownBackColor = uzerinde;
            b.ForeColor = Yazi;
            b.Cursor = Cursors.Hand;

            // Tıklanamaz (Enabled = false) olunca soluk görünsün
            Action durumuGuncelle = () => b.BackColor = b.Enabled ? normal : Pasif;
            durumuGuncelle();
            b.EnabledChanged += (s, e) => durumuGuncelle();
        }

        // Tablo görünümlü listelerin başlık satırı da koyu çizilsin
        private static void ListeGorunumuBoya(ListView lv)
        {
            lv.BackColor = Panel;
            lv.ForeColor = Yazi;
            lv.BorderStyle = BorderStyle.FixedSingle;
            lv.GridLines = false;
            lv.OwnerDraw = true;

            lv.DrawColumnHeader += (s, e) =>
            {
                using (var zemin = new SolidBrush(Giris))
                    e.Graphics.FillRectangle(zemin, e.Bounds);

                var yaziAlani = new Rectangle(e.Bounds.X + 6, e.Bounds.Y, e.Bounds.Width - 6, e.Bounds.Height);
                TextRenderer.DrawText(e.Graphics, e.Header.Text, new Font(lv.Font, FontStyle.Bold), yaziAlani, Yazi,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);

                using (var cizgi = new Pen(Arkaplan))
                    e.Graphics.DrawLine(cizgi, e.Bounds.Right - 1, e.Bounds.Top, e.Bounds.Right - 1, e.Bounds.Bottom);
            };

            // Satırlar normal şekilde çizilsin
            lv.DrawItem += (s, e) => e.DrawDefault = true;
            lv.DrawSubItem += (s, e) => e.DrawDefault = true;
        }

        // ---------------- Pencerenin üst çubuğunu koyu yapma ----------------

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr pencere, int ozellik, ref int deger, int boyut);

        private static void KoyuBaslikCubugu(Form form)
        {
            Action uygula = () =>
            {
                try
                {
                    int acik = 1;
                    DwmSetWindowAttribute(form.Handle, 20, ref acik, sizeof(int));
                }
                catch
                {
                    
                }
            };

            if (form.IsHandleCreated) uygula();
            else form.HandleCreated += (s, e) => uygula();
        }
    }
}
