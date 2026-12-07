using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace FilmArsivi
{
    // Veritabanı bağlantısı ve şifre işlemleri burada toplanır.
    public static class Veritabani
    {
        // MySQL root şifresi programın yanındaki bu dosyada saklanır.
        // Dosya yoksa ya da şifre yanlışsa, program açılışta şifreyi sorar ve buraya kaydeder.
        private static readonly string SifreDosyasi = Path.Combine(Application.StartupPath, "mysql_sifre.txt");

        public static string MysqlSifresi = SifreyiOku();

        private static string SifreyiOku()
        {
            try
            {
                return File.Exists(SifreDosyasi) ? File.ReadAllText(SifreDosyasi).Trim() : "";
            }
            catch
            {
                return "";
            }
        }

        public static void SifreyiKaydet(string sifre)
        {
            MysqlSifresi = sifre;
            try
            {
                File.WriteAllText(SifreDosyasi, sifre);
            }
            catch
            {
                // Klasöre yazılamazsa şifre sadece bu açılış için kullanılır
            }
        }

        // veritabaniAdiyla = false ise sadece MySQL sunucusuna bağlanır (kurulum için)
        private static string BaglantiCumlesi(bool veritabaniAdiyla)
        {
            var b = new MySqlConnectionStringBuilder
            {
                Server = "localhost",
                Port = 3306,
                UserID = "root",
                Password = MysqlSifresi,
                CharacterSet = "utf8mb4"
            };
            if (veritabaniAdiyla)
                b.Database = "film_arsivi";
            return b.ConnectionString;
        }

        // Açık bir bağlantı döndürür. Kullanırken "using" ile açın ki iş bitince kapansın.
        public static MySqlConnection BaglantiAc()
        {
            var baglanti = new MySqlConnection(BaglantiCumlesi(true));
            baglanti.Open();
            return baglanti;
        }

        // Veritabanı seçmeden sadece MySQL'e bağlanır (veritabanı henüz yokken kullanılır)
        public static MySqlConnection SunucuyaBaglan()
        {
            var baglanti = new MySqlConnection(BaglantiCumlesi(false));
            baglanti.Open();
            return baglanti;
        }

        // Şifreyi veritabanına düz yazı olarak değil, SHA-256 ile şifrelenmiş olarak kaydederiz.
        public static string SifreHashle(string sifre)
        {
            using (var sha = SHA256.Create())
            {
                byte[] baytlar = sha.ComputeHash(Encoding.UTF8.GetBytes(sifre));
                var sb = new StringBuilder();
                foreach (byte b in baytlar)
                    sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }
    }

    // Giriş yapan kullanıcının bilgileri program boyunca burada tutulur.
    public static class Oturum
    {
        public static int KullaniciId;
        public static string Ad;
        public static string Soyad;
        public static string Rol;

        public static bool YoneticiMi
        {
            get { return Rol == "yonetici"; }
        }
    }
}