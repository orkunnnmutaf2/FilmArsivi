using System;
using System.Drawing;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace FilmArsivi
{
    // Üyeliği olmayan kullanıcının yeni hesap oluşturduğu ekran.
    public class KayitForm : Form
    {
        private TextBox txtAd;
        private TextBox txtSoyad;
        private TextBox txtEposta;
        private TextBox txtSifre;
        private TextBox txtSifreTekrar;

        // Kayıt başarılı olunca giriş ekranı bu e-postayı kullanır
        public string KayitliEposta { get; private set; }

        public KayitForm()
        {
            Text = "Film Arşivi - Kayıt Ol";
            ClientSize = new Size(390, 330);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Font = new Font("Segoe UI", 10);
            Tema.Uygula(this);
            var lblBaslik = new Label
            {
                Text = "Yeni Hesap",
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(135, 15)
            };

            // Her satır: etiket + kutu
            txtAd = KutuEkle("Ad:", 65, false);
            txtSoyad = KutuEkle("Soyad:", 105, false);
            txtEposta = KutuEkle("E-posta:", 145, false);
            txtSifre = KutuEkle("Şifre:", 185, true);
            txtSifreTekrar = KutuEkle("Şifre (tekrar):", 225, true);

            var btnKaydet = new Button { Text = "Kayıt Ol", Location = new Point(140, 275), Size = new Size(105, 35) };
            var btnIptal = new Button { Text = "İptal", Location = new Point(255, 275), Size = new Size(105, 35) };

            btnKaydet.Click += BtnKaydet_Click;
            btnIptal.Click += (s, e) => Close();
            AcceptButton = btnKaydet;
            CancelButton = btnIptal; // Esc tuşu pencereyi kapatır

            Controls.AddRange(new Control[] { lblBaslik, btnKaydet, btnIptal });
        }

        // Bir etiket ve yanına bir yazı kutusu ekler
        private TextBox KutuEkle(string etiket, int y, bool sifreMi)
        {
            var lbl = new Label { Text = etiket, AutoSize = true, Location = new Point(30, y + 3) };
            var txt = new TextBox { Location = new Point(140, y), Width = 220, UseSystemPasswordChar = sifreMi };
            Controls.Add(lbl);
            Controls.Add(txt);
            return txt;
        }

        private void BtnKaydet_Click(object sender, EventArgs e)
        {
            string ad = txtAd.Text.Trim();
            string soyad = txtSoyad.Text.Trim();
            string eposta = txtEposta.Text.Trim();
            string sifre = txtSifre.Text;

            // Kontroller
            if (ad == "" || soyad == "" || eposta == "" || sifre == "")
            {
                Uyar("Lütfen tüm alanları doldurun.");
                return;
            }
            if (!eposta.Contains("@") || !eposta.Contains("."))
            {
                Uyar("Geçerli bir e-posta adresi girin.");
                return;
            }
            if (sifre.Length < 6)
            {
                Uyar("Şifre en az 6 karakter olmalı.");
                return;
            }
            if (sifre != txtSifreTekrar.Text)
            {
                Uyar("Şifreler birbiriyle aynı değil.");
                return;
            }

            try
            {
                using (var baglanti = Veritabani.BaglantiAc())
                {
                    string sql = "INSERT INTO kullanicilar (ad, soyad, eposta, sifre_hash) VALUES (@ad, @soyad, @eposta, @sifre)";

                    using (var komut = new MySqlCommand(sql, baglanti))
                    {
                        komut.Parameters.AddWithValue("@ad", ad);
                        komut.Parameters.AddWithValue("@soyad", soyad);
                        komut.Parameters.AddWithValue("@eposta", eposta);
                        komut.Parameters.AddWithValue("@sifre", Veritabani.SifreHashle(sifre));
                        komut.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("Kayıt başarılı! Şimdi giriş yapabilirsiniz.", "Başarılı",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);

                KayitliEposta = eposta;
                DialogResult = DialogResult.OK; // Pencereyi kapatır ve giriş ekranına döner
            }
            catch (MySqlException ex) when (ex.Number == 1062)
            {
                // 1062: aynı e-posta zaten kayıtlı (eposta sütunu UNIQUE)
                Uyar("Bu e-posta adresiyle zaten bir hesap var.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Kayıt sırasında hata oluştu:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Uyar(string mesaj)
        {
            MessageBox.Show(mesaj, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
