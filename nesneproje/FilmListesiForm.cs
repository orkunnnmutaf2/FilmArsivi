using System;
using System.Drawing;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace FilmArsivi
{
    // Seçilen türdeki filmlerin listelendiği sayfa: arama ve sıralama içerir.
    public class FilmListesiForm : Form
    {
        private readonly int turId;
        private TextBox txtAra;
        private ComboBox cmbSirala;
        private ListView lvFilmler;

        public FilmListesiForm(int turId, string turAd)
        {
            this.turId = turId;

            Text = "Film Arşivi - " + turAd + " Filmleri";
            ClientSize = new Size(700, 460);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            Font = new Font("Segoe UI", 10);
            Tema.Uygula(this);
            var lblBaslik = new Label
            {
                Text = turAd + " Filmleri",
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(18, 12)
            };

            var lblAra = new Label { Text = "Ara:", AutoSize = true, Location = new Point(20, 61) };
            txtAra = new TextBox { Location = new Point(60, 58), Width = 250 };

            var lblSirala = new Label { Text = "Sırala:", AutoSize = true, Location = new Point(340, 61) };
            cmbSirala = new ComboBox { Location = new Point(395, 58), Width = 200, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbSirala.Items.AddRange(new object[] { "Başlığa göre (A-Z)", "Yıla göre (en yeni)", "Puana göre (en yüksek)" });
            cmbSirala.SelectedIndex = 0;

            // Tablo görünümünde film listesi
            lvFilmler = new ListView
            {
                Location = new Point(20, 98),
                Size = new Size(660, 300),
                View = View.Details,
                FullRowSelect = true,
                GridLines = true,
                MultiSelect = false
            };
            lvFilmler.Columns.Add("Başlık", 260);
            lvFilmler.Columns.Add("Yıl", 70);
            lvFilmler.Columns.Add("Yönetmen", 200);
            lvFilmler.Columns.Add("Ort. Puan", 100);

            var btnDetay = new Button { Text = "Detayları Gör", Location = new Point(20, 410), Size = new Size(150, 36) };
            var lblIpucu = new Label
            {
                Text = "Filme çift tıklayarak da açabilirsiniz.",
                ForeColor = Color.Gray,
                AutoSize = true,
                Location = new Point(185, 419)
            };

            // Arama kutusuna yazdıkça ve sıralama değişince liste yenilenir
            txtAra.TextChanged += (s, e) => FilmleriYukle();
            cmbSirala.SelectedIndexChanged += (s, e) => FilmleriYukle();
            lvFilmler.DoubleClick += (s, e) => SecileniAc();
            btnDetay.Click += (s, e) => SecileniAc();

            Controls.AddRange(new Control[] { lblBaslik, lblAra, txtAra, lblSirala, cmbSirala, lvFilmler, btnDetay, lblIpucu });

            Load += (s, e) => FilmleriYukle();
        }

        private void FilmleriYukle()
        {
            // Sıralama SQL'e parametre olarak verilemez; bu yüzden sabit seçeneklerden biri seçilir.
            string siralama;
            switch (cmbSirala.SelectedIndex)
            {
                case 1: siralama = "f.yil DESC"; break;
                case 2: siralama = "ort DESC"; break;
                default: siralama = "f.baslik"; break;
            }

            string sql =
                "SELECT f.id, f.baslik, f.yil, f.yonetmen, ROUND(AVG(p.puan), 1) AS ort " +
                "FROM filmler f " +
                "JOIN film_turleri ft ON ft.film_id = f.id " +
                "LEFT JOIN puanlar p ON p.film_id = f.id " +
                "WHERE ft.tur_id = @tur AND f.baslik LIKE @ara " +
                "GROUP BY f.id, f.baslik, f.yil, f.yonetmen " +
                "ORDER BY " + siralama;

            try
            {
                using (var baglanti = Veritabani.BaglantiAc())
                using (var komut = new MySqlCommand(sql, baglanti))
                {
                    komut.Parameters.AddWithValue("@tur", turId);
                    komut.Parameters.AddWithValue("@ara", "%" + txtAra.Text.Trim() + "%");

                    using (var okuyucu = komut.ExecuteReader())
                    {
                        lvFilmler.BeginUpdate();
                        lvFilmler.Items.Clear();

                        while (okuyucu.Read())
                        {
                            string ort = Yardimci.Yazi(okuyucu, "ort");

                            var satir = new ListViewItem(Yardimci.Yazi(okuyucu, "baslik"));
                            satir.SubItems.Add(Yardimci.Yazi(okuyucu, "yil"));
                            satir.SubItems.Add(Yardimci.Yazi(okuyucu, "yonetmen"));
                            satir.SubItems.Add(ort == "" ? "-" : ort);
                            satir.Tag = okuyucu.GetInt32("id"); // Film numarası arkada saklanır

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

        private void SecileniAc()
        {
            if (lvFilmler.SelectedItems.Count == 0)
            {
                Yardimci.Uyar("Lütfen listeden bir film seçin.");
                return;
            }

            int filmId = (int)lvFilmler.SelectedItems[0].Tag;

            using (var detay = new FilmDetayForm(filmId))
                detay.ShowDialog();

            FilmleriYukle(); // Verilen puan ortalamaya yansısın
        }
    }
}
