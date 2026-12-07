using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace FilmArsivi
{
    // Sadece yöneticilerin açabildiği ekran: filmleri ekleme, güncelleme ve silme (CRUD).
    public class YoneticiForm : Form
    {
        private int seciliId = 0; // 0 ise yeni film ekleniyor, değilse o film düzenleniyor

        private TextBox txtAra;
        private ListView lvFilmler;
        private Label lblMod;
        private TextBox txtBaslik;
        private TextBox txtYonetmen;
        private TextBox txtYil;
        private TextBox txtSure;
        private TextBox txtAfis;
        private TextBox txtKonu;
        private CheckedListBox clbTurler;
        private Button btnSil;

        public YoneticiForm()
        {
            Text = "Film Arşivi - Yönetici Paneli";
            ClientSize = new Size(900, 550);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Font = new Font("Segoe UI", 10);
            Tema.Uygula(this);
            // ---------- Sol taraf: film listesi ----------
            var lblBaslik = new Label
            {
                Text = "Yönetici Paneli",
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(18, 12)
            };

            var lblAra = new Label { Text = "Ara:", AutoSize = true, Location = new Point(20, 53) };
            txtAra = new TextBox { Location = new Point(60, 50), Width = 290 };

            lvFilmler = new ListView
            {
                Location = new Point(20, 85),
                Size = new Size(330, 395),
                View = View.Details,
                FullRowSelect = true,
                GridLines = true,
                MultiSelect = false,
                HideSelection = false
            };
            lvFilmler.Columns.Add("Başlık", 180);
            lvFilmler.Columns.Add("Yıl", 55);
            lvFilmler.Columns.Add("Yönetmen", 90);

            var btnTmdb = new Button { Text = "TMDB'den Film Ekle", Location = new Point(20, 492), Size = new Size(330, 40) };

            // ---------- Sağ taraf: film bilgileri ----------
            lblMod = new Label { Font = new Font("Segoe UI", 12, FontStyle.Bold), AutoSize = true, Location = new Point(368, 15) };

            txtBaslik = AlanEkle("Başlık:", 52, 410);
            txtYonetmen = AlanEkle("Yönetmen:", 90, 410);
            txtYil = AlanEkle("Yıl:", 128, 80);

            var lblSure = new Label { Text = "Süre (dk):", AutoSize = true, Location = new Point(580, 131) };
            txtSure = new TextBox { Location = new Point(660, 128), Width = 80 };

            txtAfis = AlanEkle("Afiş yolu:", 166, 410);

            var lblKonu = new Label { Text = "Konu:", AutoSize = true, Location = new Point(370, 207) };
            txtKonu = new TextBox
            {
                Location = new Point(470, 204),
                Size = new Size(410, 100),
                Multiline = true,
                ScrollBars = ScrollBars.Vertical
            };

            var lblTurler = new Label { Text = "Türler:", AutoSize = true, Location = new Point(370, 318) };
            clbTurler = new CheckedListBox
            {
                Location = new Point(470, 315),
                Size = new Size(410, 165),
                CheckOnClick = true,
                MultiColumn = true,
                ColumnWidth = 135
            };

            var btnYeni = new Button { Text = "Yeni", Location = new Point(470, 492), Size = new Size(120, 40) };
            var btnKaydet = new Button { Text = "Kaydet", Location = new Point(600, 492), Size = new Size(130, 40) };
            btnSil = new Button { Text = "Sil", Location = new Point(740, 492), Size = new Size(140, 40) };

            // ---------- Olaylar ----------
            txtAra.TextChanged += (s, e) => FilmleriYukle();

            lvFilmler.SelectedIndexChanged += (s, e) =>
            {
                if (lvFilmler.SelectedItems.Count > 0)
                    FilmSec((int)lvFilmler.SelectedItems[0].Tag);
            };

            btnYeni.Click += (s, e) => Temizle();
            btnKaydet.Click += (s, e) => Kaydet();
            btnSil.Click += (s, e) => Sil();

            btnTmdb.Click += (s, e) =>
            {
                using (var tmdb = new TmdbAraForm())
                {
                    tmdb.ShowDialog();
                    if (tmdb.FilmEklendi)
                        FilmleriYukle();
                }
            };

            Controls.AddRange(new Control[]
            {
                lblBaslik, lblAra, txtAra, lvFilmler, btnTmdb, lblMod,
                lblSure, txtSure, lblKonu, txtKonu, lblTurler, clbTurler,
                btnYeni, btnKaydet, btnSil
            });

            Load += (s, e) =>
            {
                TurleriYukle();
                FilmleriYukle();
                Temizle();
            };
        }

        // Sağ tarafa bir etiket ve yazı kutusu ekler
        private TextBox AlanEkle(string etiket, int y, int genislik)
        {
            var lbl = new Label { Text = etiket, AutoSize = true, Location = new Point(370, y + 3) };
            var txt = new TextBox { Location = new Point(470, y), Width = genislik };
            Controls.Add(lbl);
            Controls.Add(txt);
            return txt;
        }

        // Boş yazıyı veritabanına NULL olarak gönderir
        private static object Deger(string yazi)
        {
            return string.IsNullOrWhiteSpace(yazi) ? (object)DBNull.Value : yazi.Trim();
        }

        private static object SayiDegeri(string yazi)
        {
            return string.IsNullOrWhiteSpace(yazi) ? (object)DBNull.Value : int.Parse(yazi.Trim());
        }

        // ---------------- READ: listeleme ----------------

        private void TurleriYukle()
        {
            try
            {
                using (var baglanti = Veritabani.BaglantiAc())
                using (var komut = new MySqlCommand("SELECT id, ad FROM turler ORDER BY ad", baglanti))
                using (var okuyucu = komut.ExecuteReader())
                {
                    clbTurler.Items.Clear();
                    while (okuyucu.Read())
                        clbTurler.Items.Add(new ListeOge(okuyucu.GetInt32("id"), okuyucu.GetString("ad")));
                }
            }
            catch (Exception ex)
            {
                Yardimci.Hata(ex);
            }
        }

        private void FilmleriYukle()
        {
            try
            {
                using (var baglanti = Veritabani.BaglantiAc())
                using (var komut = new MySqlCommand(
                    "SELECT id, baslik, yil, yonetmen FROM filmler WHERE baslik LIKE @ara ORDER BY baslik", baglanti))
                {
                    komut.Parameters.AddWithValue("@ara", "%" + txtAra.Text.Trim() + "%");

                    using (var okuyucu = komut.ExecuteReader())
                    {
                        lvFilmler.BeginUpdate();
                        lvFilmler.Items.Clear();
                        while (okuyucu.Read())
                        {
                            var satir = new ListViewItem(Yardimci.Yazi(okuyucu, "baslik"));
                            satir.SubItems.Add(Yardimci.Yazi(okuyucu, "yil"));
                            satir.SubItems.Add(Yardimci.Yazi(okuyucu, "yonetmen"));
                            satir.Tag = okuyucu.GetInt32("id");
                            lvFilmler.Items.Add(satir);
                        }
                        lvFilmler.EndUpdate();
                    }
                }
            }
            catch (Exception ex)
            {
                Yardimci.Hata(ex);
            }
        }

        // Listeden seçilen filmin bilgilerini sağ taraftaki kutulara doldurur
        private void FilmSec(int filmId)
        {
            try
            {
                using (var baglanti = Veritabani.BaglantiAc())
                {
                    using (var komut = new MySqlCommand(
                        "SELECT baslik, yonetmen, yil, sure_dk, konu, afis_yolu FROM filmler WHERE id = @id", baglanti))
                    {
                        komut.Parameters.AddWithValue("@id", filmId);
                        using (var okuyucu = komut.ExecuteReader())
                        {
                            if (!okuyucu.Read()) return;

                            txtBaslik.Text = Yardimci.Yazi(okuyucu, "baslik");
                            txtYonetmen.Text = Yardimci.Yazi(okuyucu, "yonetmen");
                            txtYil.Text = Yardimci.Yazi(okuyucu, "yil");
                            txtSure.Text = Yardimci.Yazi(okuyucu, "sure_dk");
                            txtKonu.Text = Yardimci.Yazi(okuyucu, "konu");
                            txtAfis.Text = Yardimci.Yazi(okuyucu, "afis_yolu");
                        }
                    }

                    // Filmin türlerini işaretle
                    var turIdleri = new HashSet<int>();
                    using (var komut = new MySqlCommand("SELECT tur_id FROM film_turleri WHERE film_id = @id", baglanti))
                    {
                        komut.Parameters.AddWithValue("@id", filmId);
                        using (var okuyucu = komut.ExecuteReader())
                            while (okuyucu.Read())
                                turIdleri.Add(okuyucu.GetInt32("tur_id"));
                    }

                    for (int i = 0; i < clbTurler.Items.Count; i++)
                        clbTurler.SetItemChecked(i, turIdleri.Contains(((ListeOge)clbTurler.Items[i]).Id));
                }

                seciliId = filmId;
                lblMod.Text = "Düzenleniyor: " + txtBaslik.Text;
                btnSil.Enabled = true;
            }
            catch (Exception ex)
            {
                Yardimci.Hata(ex);
            }
        }

        // Kutuları boşaltır, yeni film ekleme moduna geçer
        private void Temizle()
        {
            seciliId = 0;
            txtBaslik.Clear();
            txtYonetmen.Clear();
            txtYil.Clear();
            txtSure.Clear();
            txtAfis.Clear();
            txtKonu.Clear();
            for (int i = 0; i < clbTurler.Items.Count; i++)
                clbTurler.SetItemChecked(i, false);

            lvFilmler.SelectedItems.Clear();
            lblMod.Text = "Yeni film ekleniyor";
            btnSil.Enabled = false;
            txtBaslik.Focus();
        }

        // ---------------- CREATE / UPDATE: kaydetme ----------------

        private void Kaydet()
        {
            // Kontroller
            if (txtBaslik.Text.Trim() == "")
            {
                Yardimci.Uyar("Film başlığı boş bırakılamaz.");
                return;
            }

            int sayi;
            if (txtYil.Text.Trim() != "" &&
                (!int.TryParse(txtYil.Text.Trim(), out sayi) || sayi < 1888 || sayi > 2100))
            {
                Yardimci.Uyar("Yıl geçerli bir sayı olmalı (örn: 2010).");
                return;
            }
            if (txtSure.Text.Trim() != "" &&
                (!int.TryParse(txtSure.Text.Trim(), out sayi) || sayi <= 0))
            {
                Yardimci.Uyar("Süre dakika cinsinden pozitif bir sayı olmalı.");
                return;
            }

            bool yeniMi = seciliId == 0;

            try
            {
                using (var baglanti = Veritabani.BaglantiAc())
                using (var islem = baglanti.BeginTransaction()) // Ya hepsi kaydedilir ya hiçbiri
                {
                    string sql = yeniMi
                        ? "INSERT INTO filmler (baslik, yonetmen, yil, sure_dk, konu, afis_yolu) " +
                          "VALUES (@baslik, @yonetmen, @yil, @sure, @konu, @afis)"
                        : "UPDATE filmler SET baslik = @baslik, yonetmen = @yonetmen, yil = @yil, " +
                          "sure_dk = @sure, konu = @konu, afis_yolu = @afis WHERE id = @id";

                    long filmId = seciliId;

                    using (var komut = new MySqlCommand(sql, baglanti, islem))
                    {
                        komut.Parameters.AddWithValue("@baslik", txtBaslik.Text.Trim());
                        komut.Parameters.AddWithValue("@yonetmen", Deger(txtYonetmen.Text));
                        komut.Parameters.AddWithValue("@yil", SayiDegeri(txtYil.Text));
                        komut.Parameters.AddWithValue("@sure", SayiDegeri(txtSure.Text));
                        komut.Parameters.AddWithValue("@konu", Deger(txtKonu.Text));
                        komut.Parameters.AddWithValue("@afis", Deger(txtAfis.Text));
                        if (!yeniMi)
                            komut.Parameters.AddWithValue("@id", seciliId);

                        komut.ExecuteNonQuery();

                        if (yeniMi)
                            filmId = komut.LastInsertedId; // Yeni eklenen filmin numarası
                    }

                    // Türleri baştan yaz: önce eskileri sil, sonra işaretli olanları ekle
                    using (var komut = new MySqlCommand("DELETE FROM film_turleri WHERE film_id = @f", baglanti, islem))
                    {
                        komut.Parameters.AddWithValue("@f", filmId);
                        komut.ExecuteNonQuery();
                    }

                    foreach (ListeOge tur in clbTurler.CheckedItems)
                    {
                        using (var komut = new MySqlCommand("INSERT INTO film_turleri (film_id, tur_id) VALUES (@f, @t)", baglanti, islem))
                        {
                            komut.Parameters.AddWithValue("@f", filmId);
                            komut.Parameters.AddWithValue("@t", tur.Id);
                            komut.ExecuteNonQuery();
                        }
                    }

                    islem.Commit();
                }

                MessageBox.Show(yeniMi ? "Film eklendi." : "Film güncellendi.", "Başarılı",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);

                FilmleriYukle();
                Temizle();
            }
            catch (Exception ex)
            {
                Yardimci.Hata(ex);
            }
        }

        // ---------------- DELETE: silme ----------------

        private void Sil()
        {
            if (seciliId == 0) return;

            var cevap = MessageBox.Show(
                "\"" + txtBaslik.Text + "\" filmini silmek istediğinize emin misiniz?\n" +
                "Bu filme verilen puanlar ve listelerdeki kayıtları da silinecek.",
                "Silme onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (cevap != DialogResult.Yes) return;

            try
            {
                using (var baglanti = Veritabani.BaglantiAc())
                using (var komut = new MySqlCommand("DELETE FROM filmler WHERE id = @id", baglanti))
                {
                    // Puanlar, listeler ve türler ON DELETE CASCADE ile otomatik silinir
                    komut.Parameters.AddWithValue("@id", seciliId);
                    komut.ExecuteNonQuery();
                }

                FilmleriYukle();
                Temizle();
            }
            catch (Exception ex)
            {
                Yardimci.Hata(ex);
            }
        }
    }
}
