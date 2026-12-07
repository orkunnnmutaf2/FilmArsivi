using System;
using System.Drawing;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace FilmArsivi
{
    // Bir filme yapılan yorumları gösterir; kullanıcı yeni yorum yazabilir ve kendi yorumunu silebilir.
    // Yönetici herkesin yorumunu silebilir.
    public class YorumlarForm : Form
    {
        private const int MaksimumUzunluk = 1000;

        private readonly int filmId;
        private FlowLayoutPanel pnlYorumlar;
        private TextBox txtYorum;
        private Label lblKarakter;

        public YorumlarForm(int filmId, string filmBasligi)
        {
            this.filmId = filmId;

            Text = "Film Arşivi - Yorumlar";
            ClientSize = new Size(600, 560);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Font = new Font("Segoe UI", 10);
            Tema.Uygula(this);
            var lblBaslik = new Label
            {
                Text = "Yorumlar - " + filmBasligi,
                Font = new Font("Segoe UI", 13, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(18, 12)
            };

            // Yorumlar alt alta kartlar halinde, kaydırılabilir bir alanda gösterilir
            pnlYorumlar = new FlowLayoutPanel
            {
                Location = new Point(20, 50),
                Size = new Size(560, 340),
                AutoScroll = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.White
            };

            var lblYeni = new Label { Text = "Yorumunuz:", AutoSize = true, Location = new Point(20, 402) };
            txtYorum = new TextBox
            {
                Location = new Point(20, 427),
                Size = new Size(560, 75),
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                MaxLength = MaksimumUzunluk
            };

            lblKarakter = new Label
            {
                Text = "0 / " + MaksimumUzunluk,
                ForeColor = Color.Gray,
                AutoSize = true,
                Location = new Point(20, 514)
            };

            var btnGonder = new Button { Text = "Yorum Yap", Location = new Point(440, 510), Size = new Size(140, 36) };

            txtYorum.TextChanged += (s, e) => lblKarakter.Text = txtYorum.TextLength + " / " + MaksimumUzunluk;
            btnGonder.Click += (s, e) => YorumYap();

            Controls.AddRange(new Control[] { lblBaslik, pnlYorumlar, lblYeni, txtYorum, lblKarakter, btnGonder });

            Load += (s, e) => YorumlariYukle();
        }

        // ---------------- Listeleme ----------------

        private void YorumlariYukle()
        {
            try
            {
                pnlYorumlar.SuspendLayout();

                // Eski kartları temizle
                while (pnlYorumlar.Controls.Count > 0)
                    pnlYorumlar.Controls[0].Dispose();

                using (var baglanti = Veritabani.BaglantiAc())
                using (var komut = new MySqlCommand(
                    "SELECT y.id, y.kullanici_id, y.metin, y.tarih, k.ad, k.soyad " +
                    "FROM yorumlar y JOIN kullanicilar k ON k.id = y.kullanici_id " +
                    "WHERE y.film_id = @f ORDER BY y.tarih DESC", baglanti))
                {
                    komut.Parameters.AddWithValue("@f", filmId);

                    using (var okuyucu = komut.ExecuteReader())
                    {
                        while (okuyucu.Read())
                        {
                            pnlYorumlar.Controls.Add(YorumKarti(
                                okuyucu.GetInt32("id"),
                                okuyucu.GetInt32("kullanici_id"),
                                okuyucu.GetString("ad") + " " + okuyucu.GetString("soyad"),
                                okuyucu.GetDateTime("tarih"),
                                okuyucu.GetString("metin")));
                        }
                    }
                }

                if (pnlYorumlar.Controls.Count == 0)
                {
                    pnlYorumlar.Controls.Add(new Label
                    {
                        Text = "Henüz yorum yok. İlk yorumu siz yapın!",
                        ForeColor = Color.Gray,
                        AutoSize = true,
                        Margin = new Padding(10)
                    });
                }
            }
            catch (Exception ex)
            {
                Yardimci.Hata(ex);
            }
            finally
            {
                pnlYorumlar.ResumeLayout();
            }
        }

        // Tek bir yorumu gösteren kart: üstte isim ve tarih, altında yorum
        private Control YorumKarti(int yorumId, int yazanId, string adSoyad, DateTime tarih, string metin)
        {
            int genislik = pnlYorumlar.ClientSize.Width - 30;
            int metinGenisligi = genislik - 16;

            var kart = new Panel
            {
                Width = genislik,
                Margin = new Padding(6),
                BackColor = Color.FromArgb(243, 243, 243)
            };

            var lblUst = new Label
            {
                Text = adSoyad + "   •   " + tarih.ToString("dd.MM.yyyy HH:mm"),
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(8, 8)
            };

            // Yorumun kaç satır tutacağını hesaplayıp etiketi ona göre boyutlandır
            int metinYuksekligi = TextRenderer.MeasureText(metin, Font, new Size(metinGenisligi, 0),
                TextFormatFlags.WordBreak).Height;

            var lblMetin = new Label
            {
                Text = metin,
                Location = new Point(8, 30),
                Size = new Size(metinGenisligi, metinYuksekligi)
            };

            kart.Controls.Add(lblUst);
            kart.Controls.Add(lblMetin);

            // Kendi yorumunu herkes, tüm yorumları yönetici silebilir
            if (yazanId == Oturum.KullaniciId || Oturum.YoneticiMi)
            {
                var lnkSil = new LinkLabel { Text = "Sil", AutoSize = true, Location = new Point(genislik - 35, 8) };
                lnkSil.LinkClicked += (s, e) => YorumSil(yorumId);
                kart.Controls.Add(lnkSil);
            }

            kart.Height = lblMetin.Bottom + 10;
            return kart;
        }

        // ---------------- Ekleme ----------------

        private void YorumYap()
        {
            string metin = txtYorum.Text.Trim();
            if (metin == "")
            {
                Yardimci.Uyar("Boş yorum gönderilemez.");
                return;
            }

            try
            {
                using (var baglanti = Veritabani.BaglantiAc())
                using (var komut = new MySqlCommand(
                    "INSERT INTO yorumlar (kullanici_id, film_id, metin) VALUES (@k, @f, @m)", baglanti))
                {
                    komut.Parameters.AddWithValue("@k", Oturum.KullaniciId);
                    komut.Parameters.AddWithValue("@f", filmId);
                    komut.Parameters.AddWithValue("@m", metin);
                    komut.ExecuteNonQuery();
                }

                txtYorum.Clear();
                YorumlariYukle();
            }
            catch (Exception ex)
            {
                Yardimci.Hata(ex);
            }
        }

        // ---------------- Silme ----------------

        private void YorumSil(int yorumId)
        {
            var cevap = MessageBox.Show("Bu yorumu silmek istediğinize emin misiniz?", "Silme onayı",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (cevap != DialogResult.Yes) return;

            try
            {
                using (var baglanti = Veritabani.BaglantiAc())
                using (var komut = new MySqlCommand(
                    // Sorguda da kontrol: sadece kendi yorumu ya da yönetici
                    "DELETE FROM yorumlar WHERE id = @id AND (kullanici_id = @k OR @yonetici = 1)", baglanti))
                {
                    komut.Parameters.AddWithValue("@id", yorumId);
                    komut.Parameters.AddWithValue("@k", Oturum.KullaniciId);
                    komut.Parameters.AddWithValue("@yonetici", Oturum.YoneticiMi ? 1 : 0);
                    komut.ExecuteNonQuery();
                }

                YorumlariYukle();
            }
            catch (Exception ex)
            {
                Yardimci.Hata(ex);
            }
        }
    }
}
