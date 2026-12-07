using System;
using System.Drawing;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace FilmArsivi
{
    // Uygulama açılınca ilk görünen ekran: e-posta ve şifreyle giriş.
    public class GirisForm : Form
    {
        private TextBox txtEposta;
        private TextBox txtSifre;

        public GirisForm()
        {
            // Pencere ayarları
            Text = "Film Arşivi - Giriş";
            ClientSize = new Size(370, 230);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            Font = new Font("Segoe UI", 10);
            Tema.Uygula(this);

            // Ekrandaki öğeler
            var lblBaslik = new Label
            {
                Text = "Film Arşivi",
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(125, 15)
            };

            var lblEposta = new Label { Text = "E-posta:", AutoSize = true, Location = new Point(30, 78) };
            txtEposta = new TextBox { Location = new Point(110, 75), Width = 220 };

            var lblSifre = new Label { Text = "Şifre:", AutoSize = true, Location = new Point(30, 118) };
            txtSifre = new TextBox { Location = new Point(110, 115), Width = 220, UseSystemPasswordChar = true };

            var btnGiris = new Button { Text = "Giriş Yap", Location = new Point(110, 165), Size = new Size(105, 35) };
            var btnKayit = new Button { Text = "Kayıt Ol", Location = new Point(225, 165), Size = new Size(105, 35) };

            // Butonlara tıklanınca ne olacağı
            btnGiris.Click += BtnGiris_Click;
            btnKayit.Click += BtnKayit_Click;
            AcceptButton = btnGiris; // Enter tuşu giriş yapar

            Controls.AddRange(new Control[] { lblBaslik, lblEposta, txtEposta, lblSifre, txtSifre, btnGiris, btnKayit });
        }

        private void BtnGiris_Click(object sender, EventArgs e)
        {
            string eposta = txtEposta.Text.Trim();
            string sifre = txtSifre.Text;

            if (eposta == "" || sifre == "")
            {
                MessageBox.Show("E-posta ve şifre boş bırakılamaz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (var baglanti = Veritabani.BaglantiAc())
                {
                    // @eposta ve @sifre parametre olarak verilir; bu, SQL injection saldırısını önler.
                    string sql = "SELECT id, ad, soyad, rol FROM kullanicilar WHERE eposta = @eposta AND sifre_hash = @sifre";

                    using (var komut = new MySqlCommand(sql, baglanti))
                    {
                        komut.Parameters.AddWithValue("@eposta", eposta);
                        komut.Parameters.AddWithValue("@sifre", Veritabani.SifreHashle(sifre));

                        using (var okuyucu = komut.ExecuteReader())
                        {
                            if (okuyucu.Read())
                            {
                                // Kullanıcı bulundu: bilgilerini oturuma kaydet
                                Oturum.KullaniciId = okuyucu.GetInt32("id");
                                Oturum.Ad = okuyucu.GetString("ad");
                                Oturum.Soyad = okuyucu.GetString("soyad");
                                Oturum.Rol = okuyucu.GetString("rol");

                                // Giriş ekranını gizle, profil sayfasını aç.
                                // Profil kapanınca (Çıkış Yap) giriş ekranı tekrar görünür.
                                txtSifre.Clear();
                                Hide();
                                var profil = new ProfilForm();
                                profil.FormClosed += (s, a) => Show();
                                profil.Show();
                            }
                            else
                            {
                                MessageBox.Show("E-posta veya şifre hatalı.", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Veritabanına bağlanılamadı:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnKayit_Click(object sender, EventArgs e)
        {
            using (var kayitForm = new KayitForm())
            {
                // Kayıt başarılı olursa e-postayı giriş kutusuna yaz
                if (kayitForm.ShowDialog() == DialogResult.OK)
                {
                    txtEposta.Text = kayitForm.KayitliEposta;
                    txtSifre.Clear();
                    txtSifre.Focus();
                }
            }
        }
    }
}
