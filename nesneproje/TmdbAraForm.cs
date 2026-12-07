using System;
using System.Drawing;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace FilmArsivi
{
    // Yönetici TMDB'de film arar, seçtiği filmi bilgileriyle birlikte kendi veritabanına kaydeder.
    public class TmdbAraForm : Form
    {
        private const string ApiAdresi = "https://api.themoviedb.org/3";
        private static readonly HttpClient http = new HttpClient();

        private TextBox txtAra;
        private Button btnAra;
        private Button btnEkle;
        private ListView lvSonuclar;
        private Label lblDurum;

        // Yönetici paneli, film eklendiyse listesini yeniler
        public bool FilmEklendi { get; private set; }

        public TmdbAraForm()
        {
            Text = "Film Arşivi - TMDB'den Film Ekle";
            ClientSize = new Size(640, 480);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Font = new Font("Segoe UI", 10);
            Tema.Uygula(this);
            txtAra = new TextBox { Location = new Point(20, 22), Width = 450 };
            btnAra = new Button { Text = "TMDB'de Ara", Location = new Point(480, 18), Size = new Size(140, 32) };

            lvSonuclar = new ListView
            {
                Location = new Point(20, 62),
                Size = new Size(600, 348),
                View = View.Details,
                FullRowSelect = true,
                GridLines = true,
                MultiSelect = false
            };
            lvSonuclar.Columns.Add("Başlık", 320);
            lvSonuclar.Columns.Add("Yıl", 70);
            lvSonuclar.Columns.Add("Orijinal adı", 190);

            btnEkle = new Button { Text = "Seçileni Arşive Ekle", Location = new Point(20, 422), Size = new Size(200, 40) };
            lblDurum = new Label { AutoSize = true, Location = new Point(235, 432), ForeColor = Color.DimGray };

            btnAra.Click += async (s, e) => await Ara();
            btnEkle.Click += async (s, e) => await SecileniEkle();
            lvSonuclar.DoubleClick += async (s, e) => await SecileniEkle();
            AcceptButton = btnAra; // Enter tuşu arar

            Controls.AddRange(new Control[] { txtAra, btnAra, lvSonuclar, btnEkle, lblDurum });
        }

        // ---------------- TMDB'den veri alma ----------------

        private bool AnahtarVarMi()
        {
            if (string.IsNullOrWhiteSpace(TmdbAyar.ApiAnahtari) || TmdbAyar.ApiAnahtari == "ANAHTARINIZ")
            {
                Yardimci.Uyar("Önce TmdbAyar.cs dosyasına TMDB API anahtarınızı yazın.");
                return false;
            }
            return true;
        }

        // TMDB'ye istek gönderir ve gelen JSON cevabını döndürür
        private async Task<JsonDocument> Getir(string yol)
        {
            string adres = ApiAdresi + yol + (yol.Contains("?") ? "&" : "?") +
                           "api_key=" + TmdbAyar.ApiAnahtari + "&language=tr-TR";

            string json = await http.GetStringAsync(adres);
            return JsonDocument.Parse(json);
        }

        // JSON'dan güvenli şekilde yazı okur (alan yoksa veya boşsa "")
        private static string Yazi(JsonElement eleman, string alan)
        {
            JsonElement deger;
            return eleman.TryGetProperty(alan, out deger) && deger.ValueKind == JsonValueKind.String
                ? deger.GetString()
                : "";
        }

        private static int? Sayi(JsonElement eleman, string alan)
        {
            JsonElement deger;
            return eleman.TryGetProperty(alan, out deger) && deger.ValueKind == JsonValueKind.Number
                ? deger.GetInt32()
                : (int?)null;
        }

        // "2010-07-15" -> "2010"
        private static string YilAl(string tarih)
        {
            return tarih.Length >= 4 ? tarih.Substring(0, 4) : "";
        }

        private static object Deger(string yazi)
        {
            return string.IsNullOrWhiteSpace(yazi) ? (object)DBNull.Value : yazi.Trim();
        }

        private void Mesgul(bool mesgul, string mesaj)
        {
            btnAra.Enabled = !mesgul;
            btnEkle.Enabled = !mesgul;
            Cursor = mesgul ? Cursors.WaitCursor : Cursors.Default;
            if (mesaj != null)
                lblDurum.Text = mesaj;
        }

        // ---------------- Arama ----------------

        private async Task Ara()
        {
            string aranan = txtAra.Text.Trim();
            if (aranan == "")
            {
                Yardimci.Uyar("Aramak için bir film adı yazın.");
                return;
            }
            if (!AnahtarVarMi()) return;

            Mesgul(true, "Aranıyor...");
            try
            {
                using (var belge = await Getir("/search/movie?query=" + Uri.EscapeDataString(aranan)))
                {
                    lvSonuclar.Items.Clear();

                    foreach (var film in belge.RootElement.GetProperty("results").EnumerateArray())
                    {
                        var satir = new ListViewItem(Yazi(film, "title"));
                        satir.SubItems.Add(YilAl(Yazi(film, "release_date")));
                        satir.SubItems.Add(Yazi(film, "original_title"));
                        satir.Tag = film.GetProperty("id").GetInt32(); // TMDB film numarası
                        lvSonuclar.Items.Add(satir);
                    }

                    lblDurum.Text = lvSonuclar.Items.Count + " sonuç bulundu.";
                }
            }
            catch (HttpRequestException ex)
            {
                lblDurum.Text = "";
                MessageBox.Show("TMDB'ye bağlanılamadı. İnternet bağlantınızı ve API anahtarınızı kontrol edin.\n\n" + ex.Message,
                    "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                lblDurum.Text = "";
                Yardimci.Hata(ex);
            }
            finally
            {
                Mesgul(false, null);
            }
        }

        // ---------------- Seçilen filmi veritabanına ekleme ----------------

        private async Task SecileniEkle()
        {
            if (lvSonuclar.SelectedItems.Count == 0)
            {
                Yardimci.Uyar("Listeden bir film seçin.");
                return;
            }

            int tmdbId = (int)lvSonuclar.SelectedItems[0].Tag;
            Mesgul(true, "Film bilgileri alınıyor...");

            try
            {
                // Filmin detayları ve ekibi (yönetmeni bulmak için) tek istekte alınır
                using (var belge = await Getir("/movie/" + tmdbId + "?append_to_response=credits"))
                {
                    JsonElement film = belge.RootElement;

                    string baslik = Yazi(film, "title");
                    string yil = YilAl(Yazi(film, "release_date"));
                    int? sure = Sayi(film, "runtime");
                    if (sure == 0) sure = null;
                    string konu = Yazi(film, "overview");
                    string afis = Yazi(film, "poster_path");

                    // Ekip listesinden yönetmeni bul
                    string yonetmen = "";
                    JsonElement ekipBilgisi, ekip;
                    if (film.TryGetProperty("credits", out ekipBilgisi) && ekipBilgisi.TryGetProperty("crew", out ekip))
                    {
                        foreach (var kisi in ekip.EnumerateArray())
                        {
                            if (Yazi(kisi, "job") == "Director")
                            {
                                yonetmen = Yazi(kisi, "name");
                                break;
                            }
                        }
                    }

                    using (var baglanti = Veritabani.BaglantiAc())
                    using (var islem = baglanti.BeginTransaction())
                    {
                        long filmId;

                        using (var komut = new MySqlCommand(
                            "INSERT INTO filmler (tmdb_id, baslik, yonetmen, yil, sure_dk, konu, afis_yolu) " +
                            "VALUES (@tmdb, @baslik, @yonetmen, @yil, @sure, @konu, @afis)", baglanti, islem))
                        {
                            komut.Parameters.AddWithValue("@tmdb", tmdbId);
                            komut.Parameters.AddWithValue("@baslik", baslik);
                            komut.Parameters.AddWithValue("@yonetmen", Deger(yonetmen));
                            komut.Parameters.AddWithValue("@yil", yil == "" ? (object)DBNull.Value : int.Parse(yil));
                            komut.Parameters.AddWithValue("@sure", sure.HasValue ? (object)sure.Value : DBNull.Value);
                            komut.Parameters.AddWithValue("@konu", Deger(konu));
                            komut.Parameters.AddWithValue("@afis", Deger(afis));
                            komut.ExecuteNonQuery();
                            filmId = komut.LastInsertedId;
                        }

                        // Türleri eşleştir (TMDB tür numaraları turler tablosundaki tmdb_id ile aynı)
                        JsonElement turler;
                        if (film.TryGetProperty("genres", out turler))
                        {
                            foreach (var tur in turler.EnumerateArray())
                            {
                                int turTmdbId = tur.GetProperty("id").GetInt32();

                                // Veritabanında olmayan bir türse önce onu ekle
                                using (var komut = new MySqlCommand(
                                    "INSERT IGNORE INTO turler (ad, tmdb_id) VALUES (@ad, @t)", baglanti, islem))
                                {
                                    komut.Parameters.AddWithValue("@ad", Yazi(tur, "name"));
                                    komut.Parameters.AddWithValue("@t", turTmdbId);
                                    komut.ExecuteNonQuery();
                                }

                                using (var komut = new MySqlCommand(
                                    "INSERT IGNORE INTO film_turleri (film_id, tur_id) " +
                                    "SELECT @f, id FROM turler WHERE tmdb_id = @t", baglanti, islem))
                                {
                                    komut.Parameters.AddWithValue("@f", filmId);
                                    komut.Parameters.AddWithValue("@t", turTmdbId);
                                    komut.ExecuteNonQuery();
                                }
                            }
                        }

                        islem.Commit();
                    }

                    FilmEklendi = true;
                    lblDurum.Text = "\"" + baslik + "\" arşive eklendi.";
                }
            }
            catch (MySqlException ex) when (ex.Number == 1062)
            {
                // tmdb_id UNIQUE olduğu için aynı film ikinci kez eklenemez
                lblDurum.Text = "";
                Yardimci.Uyar("Bu film zaten arşivde var.");
            }
            catch (HttpRequestException ex)
            {
                lblDurum.Text = "";
                MessageBox.Show("TMDB'ye bağlanılamadı:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                lblDurum.Text = "";
                Yardimci.Hata(ex);
            }
            finally
            {
                Mesgul(false, null);
            }
        }
    }
}
