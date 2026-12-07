using System;
using System.Drawing;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace FilmArsivi
{
    // Bir filmin tüm bilgileri; kullanıcı burada puan verir ve filmi listelerine ekler.
    public class FilmDetayForm : Form
    {
        // TMDB afişlerinin adresi (afis_yolu bu adresin sonuna eklenir)
        private const string AfisAdresi = "https://image.tmdb.org/t/p/w342";

        private readonly int filmId;

        private PictureBox picAfis;
        private Label lblAfisYok;
        private Label lblBaslik;
        private Label lblBilgi;
        private Label lblPuan;
        private TextBox txtKonu;

        private NumericUpDown numPuan;
        private Button btnPuanSil;
        private Label lblDurum;
        private Button btnCikar;

        public FilmDetayForm(int filmId)
        {
            this.filmId = filmId;

            Text = "Film Arşivi - Film Detayı";
            ClientSize = new Size(720, 500);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Font = new Font("Segoe UI", 10);
            Tema.Uygula(this);
            // Sol: afiş
            picAfis = new PictureBox
            {
                Location = new Point(20, 20),
                Size = new Size(200, 300),
                SizeMode = PictureBoxSizeMode.Zoom,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.Gainsboro
            };
            lblAfisYok = new Label { Text = "Afiş yok", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.Gray };
            picAfis.Controls.Add(lblAfisYok);
            picAfis.LoadCompleted += (s, e) => lblAfisYok.Visible = e.Error != null; // Afiş yüklenemezse yazı görünür

            // Sağ: film bilgileri
            lblBaslik = new Label { Location = new Point(240, 20), Size = new Size(460, 60), Font = new Font("Segoe UI", 16, FontStyle.Bold) };
            lblBilgi = new Label { Location = new Point(240, 85), Size = new Size(460, 82) };
            lblPuan = new Label { Location = new Point(240, 170), Size = new Size(460, 25), Font = new Font("Segoe UI", 11, FontStyle.Bold) };
            var lblKonuBaslik = new Label { Text = "Konu", Font = new Font("Segoe UI", 10, FontStyle.Bold), AutoSize = true, Location = new Point(240, 200) };
            txtKonu = new TextBox
            {
                Location = new Point(240, 225),
                Size = new Size(460, 95),
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                TabStop = false
            };

            // Alt sol: puan verme
            var grpPuan = new GroupBox { Text = "Puanınız", Location = new Point(20, 340), Size = new Size(330, 140) };
            numPuan = new NumericUpDown { Minimum = 1, Maximum = 10, Value = 5, Location = new Point(20, 42), Width = 70 };
            var btnPuanVer = new Button { Text = "Puan Ver", Location = new Point(110, 37), Size = new Size(120, 34) };
            btnPuanSil = new Button { Text = "Puanı Sil", Location = new Point(110, 82), Size = new Size(120, 34) };
            grpPuan.Controls.AddRange(new Control[] { numPuan, btnPuanVer, btnPuanSil });

            // Alt sağ: izleme listeleri
            var grpListe = new GroupBox { Text = "Listelerim", Location = new Point(370, 340), Size = new Size(330, 140) };
            lblDurum = new Label { Location = new Point(15, 27), Size = new Size(305, 22) };
            var btnIzledim = new Button { Text = "İzlediklerime Ekle", Location = new Point(15, 55), Size = new Size(150, 34) };
            var btnIzleyecegim = new Button { Text = "İzleyeceklerime Ekle", Location = new Point(170, 55), Size = new Size(150, 34) };
            btnCikar = new Button { Text = "Listeden Çıkar", Location = new Point(15, 95), Size = new Size(150, 34) };
            grpListe.Controls.AddRange(new Control[] { lblDurum, btnIzledim, btnIzleyecegim, btnCikar });

            // Butonların yaptığı işler (her biri veritabanında bir değişiklik yapar)
            btnPuanVer.Click += (s, e) => Calistir(
                "INSERT INTO puanlar (kullanici_id, film_id, puan) VALUES (@k, @f, @p) " +
                "ON DUPLICATE KEY UPDATE puan = @p"); // Daha önce puan verdiyse günceller

            btnPuanSil.Click += (s, e) => Calistir(
                "DELETE FROM puanlar WHERE kullanici_id = @k AND film_id = @f");

            btnIzledim.Click += (s, e) => Calistir(
                "INSERT INTO izleme_listesi (kullanici_id, film_id, durum) VALUES (@k, @f, @d) " +
                "ON DUPLICATE KEY UPDATE durum = @d, eklenme_tarihi = CURRENT_TIMESTAMP", "izledim");

            btnIzleyecegim.Click += (s, e) => Calistir(
                "INSERT INTO izleme_listesi (kullanici_id, film_id, durum) VALUES (@k, @f, @d) " +
                "ON DUPLICATE KEY UPDATE durum = @d, eklenme_tarihi = CURRENT_TIMESTAMP", "izleyecegim");

            btnCikar.Click += (s, e) => Calistir(
                "DELETE FROM izleme_listesi WHERE kullanici_id = @k AND film_id = @f");

            Controls.AddRange(new Control[] { picAfis, lblBaslik, lblBilgi, lblPuan, lblKonuBaslik, txtKonu, grpPuan, grpListe });

            // Yorumlar penceresini açan buton
            var btnYorumlar = new Button { Text = "Yorumlar", Location = new Point(600, 192), Size = new Size(100, 30) };
            btnYorumlar.Click += (s, e) =>
            {
                using (var yorumlar = new YorumlarForm(filmId, lblBaslik.Text))
                    yorumlar.ShowDialog();
            };
            Controls.Add(btnYorumlar);
            btnYorumlar.BringToFront(); // Diğer öğelerin arkasında kalmasın

            Load += (s, e) => BilgileriYukle();
        }

        private void BilgileriYukle()
        {
            // Film bilgileri, türleri, ortalama puanı ve bu kullanıcının puanı/listesi tek sorguda alınır
            string sql =
                "SELECT f.baslik, f.yonetmen, f.yil, f.sure_dk, f.konu, f.afis_yolu, " +
                "(SELECT GROUP_CONCAT(t.ad ORDER BY t.ad SEPARATOR ', ') FROM film_turleri ft " +
                "   JOIN turler t ON t.id = ft.tur_id WHERE ft.film_id = f.id) AS turler, " +
                "(SELECT ROUND(AVG(puan), 1) FROM puanlar WHERE film_id = f.id) AS ort, " +
                "(SELECT COUNT(*) FROM puanlar WHERE film_id = f.id) AS oy_sayisi, " +
                "(SELECT puan FROM puanlar WHERE film_id = f.id AND kullanici_id = @k) AS benim_puanim, " +
                "(SELECT durum FROM izleme_listesi WHERE film_id = f.id AND kullanici_id = @k) AS durum " +
                "FROM filmler f WHERE f.id = @f";

            try
            {
                using (var baglanti = Veritabani.BaglantiAc())
                using (var komut = new MySqlCommand(sql, baglanti))
                {
                    komut.Parameters.AddWithValue("@k", Oturum.KullaniciId);
                    komut.Parameters.AddWithValue("@f", filmId);

                    using (var okuyucu = komut.ExecuteReader())
                    {
                        if (!okuyucu.Read())
                        {
                            Yardimci.Uyar("Film bulunamadı.");
                            BeginInvoke(new Action(Close));
                            return;
                        }

                        string baslik = Yardimci.Yazi(okuyucu, "baslik");
                        string yonetmen = Yardimci.Yazi(okuyucu, "yonetmen");
                        string yil = Yardimci.Yazi(okuyucu, "yil");
                        string sure = Yardimci.Yazi(okuyucu, "sure_dk");
                        string turler = Yardimci.Yazi(okuyucu, "turler");
                        string konu = Yardimci.Yazi(okuyucu, "konu");
                        string afis = Yardimci.Yazi(okuyucu, "afis_yolu");
                        string ort = Yardimci.Yazi(okuyucu, "ort");
                        string oySayisi = Yardimci.Yazi(okuyucu, "oy_sayisi");
                        string benimPuanim = Yardimci.Yazi(okuyucu, "benim_puanim");
                        string durum = Yardimci.Yazi(okuyucu, "durum");

                        Text = "Film Arşivi - " + baslik;
                        lblBaslik.Text = baslik;

                        lblBilgi.Text =
                            "Yönetmen: " + (yonetmen == "" ? "-" : yonetmen) + "\n" +
                            "Yıl: " + (yil == "" ? "-" : yil) + "\n" +
                            "Süre: " + (sure == "" ? "-" : sure + " dk") + "\n" +
                            "Tür: " + (turler == "" ? "-" : turler);

                        lblPuan.Text = oySayisi == "0"
                            ? "Henüz puan verilmedi"
                            : "Ortalama puan: " + ort + " / 10   (" + oySayisi + " oy)";

                        txtKonu.Text = konu == "" ? "Konu bilgisi yok." : konu;

                        // Afiş varsa internetten yüklenir
                        if (afis != "")
                        {
                            lblAfisYok.Visible = false;
                            picAfis.LoadAsync(AfisAdresi + afis);
                        }
                        else
                        {
                            picAfis.Image = null;
                            lblAfisYok.Visible = true;
                        }

                        // Kullanıcının bu filme verdiği puan
                        if (benimPuanim != "")
                        {
                            numPuan.Value = int.Parse(benimPuanim);
                            btnPuanSil.Enabled = true;
                        }
                        else
                        {
                            btnPuanSil.Enabled = false;
                        }

                        // Film kullanıcının hangi listesinde
                        if (durum == "izledim")
                            lblDurum.Text = "Bu film İzlediklerim listenizde.";
                        else if (durum == "izleyecegim")
                            lblDurum.Text = "Bu film İzleyeceklerim listenizde.";
                        else
                            lblDurum.Text = "Bu film listelerinizde değil.";

                        btnCikar.Enabled = durum != "";
                    }
                }
            }
            catch (Exception ex)
            {
                Yardimci.Hata(ex);
            }
        }

        // Ekleme, güncelleme ve silme sorgularını çalıştırır, sonra ekranı yeniler
        private void Calistir(string sql, string durum = null)
        {
            try
            {
                using (var baglanti = Veritabani.BaglantiAc())
                using (var komut = new MySqlCommand(sql, baglanti))
                {
                    komut.Parameters.AddWithValue("@k", Oturum.KullaniciId);
                    komut.Parameters.AddWithValue("@f", filmId);

                    if (sql.Contains("@p"))
                        komut.Parameters.AddWithValue("@p", (int)numPuan.Value);
                    if (durum != null)
                        komut.Parameters.AddWithValue("@d", durum);

                    komut.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                Yardimci.Hata(ex);
            }

            BilgileriYukle();
        }
    }
}