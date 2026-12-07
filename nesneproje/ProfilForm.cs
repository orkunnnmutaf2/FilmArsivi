using System;
using System.Drawing;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace FilmArsivi
{
    // Giriş yaptıktan sonra açılan sayfa: kullanıcının bilgileri ve listeleri.
    public class ProfilForm : Form
    {
        private ListBox lstIzlediklerim;
        private ListBox lstIzleyeceklerim;
        private ListBox lstEnIyiler;

        public ProfilForm()
        {
            Text = "Film Arşivi - Profilim";
            ClientSize = new Size(780, 460);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            Font = new Font("Segoe UI", 10);
            Tema.Uygula(this);

            var lblBaslik = new Label
            {
                Text = "Hoş geldin, " + Oturum.Ad + " " + Oturum.Soyad,
                Font = new Font("Segoe UI", 15, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(18, 12)
            };

            var lblRol = new Label
            {
                Text = Oturum.YoneticiMi ? "Yönetici hesabı" : "Kullanıcı hesabı",
                ForeColor = Color.Gray,
                AutoSize = true,
                Location = new Point(21, 48)
            };

            // Üç liste yan yana
            lstIzlediklerim = ListeKutusuEkle("İzlediklerim", 20);
            lstIzleyeceklerim = ListeKutusuEkle("İzleyeceklerim", 270);
            lstEnIyiler = ListeKutusuEkle("En Yüksek Puan Verdiklerim", 520);

            var lblIpucu = new Label
            {
                Text = "Bir filmin detayını görmek için listede üzerine çift tıklayın.",
                ForeColor = Color.Gray,
                AutoSize = true,
                Location = new Point(20, 382)
            };

            var btnKesfet = new Button { Text = "Filmleri Keşfet", Location = new Point(20, 410), Size = new Size(160, 36) };
            var btnYonetici = new Button { Text = "Yönetici Paneli", Location = new Point(190, 410), Size = new Size(160, 36) };
            var btnCikis = new Button { Text = "Çıkış Yap", Location = new Point(620, 410), Size = new Size(140, 36) };

            // Yönetici paneli butonu sadece yöneticilere görünür
            btnYonetici.Visible = Oturum.YoneticiMi;

            btnKesfet.Click += (s, e) =>
            {
                using (var turler = new TurlerForm())
                    turler.ShowDialog();
                ListeleriYenile(); // Keşfederken listeye eklenen filmler görünsün
            };

            btnYonetici.Click += (s, e) =>
            {
                using (var yonetici = new YoneticiForm())
                    yonetici.ShowDialog();
                ListeleriYenile();
            };

            btnCikis.Click += (s, e) => Close(); // Kapanınca giriş ekranı tekrar açılır

            Controls.AddRange(new Control[] { lblBaslik, lblRol, lblIpucu, btnKesfet, btnYonetici, btnCikis });

            Load += (s, e) => ListeleriYenile();
        }

        // Başlıklı bir kutu içinde liste oluşturur
        private ListBox ListeKutusuEkle(string baslik, int x)
        {
            var grup = new GroupBox { Text = baslik, Location = new Point(x, 80), Size = new Size(240, 295) };
            var liste = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false };

            liste.DoubleClick += (s, e) =>
            {
                if (liste.SelectedItem is ListeOge film)
                    FilmDetayAc(film.Id);
            };

            grup.Controls.Add(liste);
            Controls.Add(grup);
            return liste;
        }

        private void FilmDetayAc(int filmId)
        {
            using (var detay = new FilmDetayForm(filmId))
                detay.ShowDialog();
            ListeleriYenile(); // Detayda yapılan değişiklikler (puan, liste) yansısın
        }

        private void ListeleriYenile()
        {
            try
            {
                using (var baglanti = Veritabani.BaglantiAc())
                {
                    Doldur(lstIzlediklerim, baglanti,
                        "SELECT f.id, f.baslik, f.yil FROM izleme_listesi l " +
                        "JOIN filmler f ON f.id = l.film_id " +
                        "WHERE l.kullanici_id = @k AND l.durum = 'izledim' " +
                        "ORDER BY l.eklenme_tarihi DESC",
                        Yardimci.BaslikVeYil);

                    Doldur(lstIzleyeceklerim, baglanti,
                        "SELECT f.id, f.baslik, f.yil FROM izleme_listesi l " +
                        "JOIN filmler f ON f.id = l.film_id " +
                        "WHERE l.kullanici_id = @k AND l.durum = 'izleyecegim' " +
                        "ORDER BY l.eklenme_tarihi DESC",
                        Yardimci.BaslikVeYil);

                    Doldur(lstEnIyiler, baglanti,
                        "SELECT f.id, f.baslik, p.puan FROM puanlar p " +
                        "JOIN filmler f ON f.id = p.film_id " +
                        "WHERE p.kullanici_id = @k " +
                        "ORDER BY p.puan DESC, f.baslik LIMIT 5",
                        r => Yardimci.Yazi(r, "puan") + "/10  -  " + Yardimci.Yazi(r, "baslik"));
                }
            }
            catch (Exception ex)
            {
                Yardimci.Hata(ex);
            }
        }

        // Verilen sorgunun sonuçlarını listeye doldurur
        private void Doldur(ListBox liste, MySqlConnection baglanti, string sql, Func<MySqlDataReader, string> metin)
        {
            liste.Items.Clear();

            using (var komut = new MySqlCommand(sql, baglanti))
            {
                komut.Parameters.AddWithValue("@k", Oturum.KullaniciId);
                using (var okuyucu = komut.ExecuteReader())
                {
                    while (okuyucu.Read())
                        liste.Items.Add(new ListeOge(okuyucu.GetInt32("id"), metin(okuyucu)));
                }
            }

            if (liste.Items.Count == 0)
                liste.Items.Add("(henüz film yok)");
        }
    }
}
