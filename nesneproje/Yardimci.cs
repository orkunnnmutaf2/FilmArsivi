using System;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace FilmArsivi
{
    // Listelerde görünen yazıyı gösterip arkada film/tür numarasını saklamak için.
    public class ListeOge
    {
        public int Id;
        public string Metin;
        public string Ad;

        public ListeOge(int id, string metin)
        {
            Id = id;
            Metin = metin;
        }

        // ListBox bu metni gösterir
        public override string ToString()
        {
            return Metin;
        }
    }

    // Birçok ekranda kullanılan küçük yardımcı işlemler
    public static class Yardimci
    {
        // Veritabanındaki değer boşsa (NULL) "" döndürür, değilse yazıya çevirir
        public static string Yazi(MySqlDataReader okuyucu, string sutun)
        {
            int i = okuyucu.GetOrdinal(sutun);
            return okuyucu.IsDBNull(i) ? "" : okuyucu.GetValue(i).ToString();
        }

        // "Başlangıç (2010)" gibi başlık ve yıl
        public static string BaslikVeYil(MySqlDataReader okuyucu)
        {
            string baslik = Yazi(okuyucu, "baslik");
            string yil = Yazi(okuyucu, "yil");
            return yil == "" ? baslik : baslik + " (" + yil + ")";
        }

        public static void Hata(Exception ex)
        {
            MessageBox.Show("Bir hata oluştu:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        public static void Uyar(string mesaj)
        {
            MessageBox.Show(mesaj, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
