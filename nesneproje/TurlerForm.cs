using System;
using System.Drawing;
using System.Windows.Forms;

namespace FilmArsivi
{
    // "Filmleri Keşfet" butonuyla açılır: film türlerini listeler.
    public class TurlerForm : Form
    {
        private ListBox lstTurler;

        public TurlerForm()
        {
            Text = "Film Arşivi - Türler";
            ClientSize = new Size(320, 420);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Font = new Font("Segoe UI", 10);
            Tema.Uygula(this);
            var lblBaslik = new Label
            {
                Text = "Bir tür seçin:",
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(18, 12)
            };

            lstTurler = new ListBox { Location = new Point(20, 45), Size = new Size(280, 310), IntegralHeight = false };
            var btnGoster = new Button { Text = "Filmleri Göster", Location = new Point(20, 365), Size = new Size(280, 38) };

            btnGoster.Click += (s, e) => SecileniAc();
            lstTurler.DoubleClick += (s, e) => SecileniAc();
            AcceptButton = btnGoster;

            Controls.AddRange(new Control[] { lblBaslik, lstTurler, btnGoster });

            Load += (s, e) => TurleriYukle();
        }

        private void TurleriYukle()
        {
            try
            {
                using (var baglanti = Veritabani.BaglantiAc())
                {
                    // Her türün yanında kaç film olduğu da yazar: "Dram (3)"
                    string sql = "SELECT t.id, t.ad, COUNT(ft.film_id) AS sayi FROM turler t " +
                                 "LEFT JOIN film_turleri ft ON ft.tur_id = t.id " +
                                 "GROUP BY t.id, t.ad ORDER BY t.ad";

                    using (var komut = new MySql.Data.MySqlClient.MySqlCommand(sql, baglanti))
                    using (var okuyucu = komut.ExecuteReader())
                    {
                        lstTurler.Items.Clear();
                        while (okuyucu.Read())
                        {
                            string ad = okuyucu.GetString("ad");
                            string metin = ad + " (" + Yardimci.Yazi(okuyucu, "sayi") + ")";
                            lstTurler.Items.Add(new ListeOge(okuyucu.GetInt32("id"), metin) { Ad = ad });
                        }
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
            if (lstTurler.SelectedItem is ListeOge tur)
            {
                using (var filmler = new FilmListesiForm(tur.Id, tur.Ad))
                    filmler.ShowDialog();
                TurleriYukle();
            }
            else
            {
                Yardimci.Uyar("Lütfen listeden bir tür seçin.");
            }
        }
    }
}
