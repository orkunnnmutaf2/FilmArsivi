using System;
using System.Drawing;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace FilmArsivi
{
    // Program açılırken çalışır:
    // 1) MySQL'e bağlanmayı dener, şifre yanlışsa kullanıcıya sorar.
    // 2) Bu bilgisayardaki veritabanı, programa gömülü verilerden eskiyse (ya da hiç yoksa)
    //    veritabanını gömülü verilerle baştan kurar.
    // Böylece program hangi bilgisayarda açılırsa açılsın aynı filmler, kullanıcılar ve yorumlar görünür;
    // Workbench'te ya da komut satırında hiçbir şey yapmak gerekmez.
    public static class Kurulum
    {
        // Gömülü verileri güncellediğinizde bu sayıyı 1 artırın;
        // böylece diğer bilgisayarlar da yeni verileri yükler.
        private const int VeriSurumu = 2;

        public static bool Hazirla()
        {
            while (true)
            {
                try
                {
                    using (var baglanti = Veritabani.SunucuyaBaglan())
                    {
                        VeritabaniniKur(baglanti);
                        return true;
                    }
                }
                catch (MySqlException ex) when (ex.Number == 1045)
                {
                    // 1045: kullanıcı adı / şifre hatalı -> şifreyi sor
                    string sifre = SifreSor();
                    if (sifre == null) return false; // kullanıcı vazgeçti
                    Veritabani.SifreyiKaydet(sifre);
                }
                catch (MySqlException ex) when (ex.Number == 1042 || ex.Number == 0)
                {
                    MessageBox.Show(
                        "MySQL sunucusuna bağlanılamadı.\n\n" +
                        "Bu bilgisayarda MySQL Server kurulu ve çalışır durumda olmalı.\n" +
                        "(MySQL Installer ile kurabilirsiniz.)\n\nAyrıntı: " + ex.Message,
                        "MySQL bulunamadı", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return false;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Veritabanı hazırlanırken hata oluştu:\n" + ex.Message,
                        "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return false;
                }
            }
        }

        private static void VeritabaniniKur(MySqlConnection baglanti)
        {
            // Bu bilgisayardaki veritabanı hangi veri sürümüyle kurulmuş?
            int mevcutSurum = 0;
            using (var komut = new MySqlCommand(
                "SELECT COUNT(*) FROM information_schema.tables " +
                "WHERE table_schema = 'film_arsivi' AND table_name = 'kurulum_surumu'", baglanti))
            {
                if (Convert.ToInt32(komut.ExecuteScalar()) > 0)
                {
                    using (var komut2 = new MySqlCommand("SELECT IFNULL(MAX(surum), 0) FROM film_arsivi.kurulum_surumu", baglanti))
                        mevcutSurum = Convert.ToInt32(komut2.ExecuteScalar());
                }
            }

            if (mevcutSurum >= VeriSurumu)
                return; // Veritabanı güncel, dokunma

            // Veritabanını gömülü verilerle baştan kur (bu bilgisayardaki eski film_arsivi silinir)
            new MySqlScript(baglanti,
                "DROP DATABASE IF EXISTS film_arsivi;" +
                "CREATE DATABASE film_arsivi CHARACTER SET utf8mb4 COLLATE utf8mb4_turkish_ci;" +
                "USE film_arsivi;" +
                "SET NAMES utf8mb4;" +
                "SET FOREIGN_KEY_CHECKS = 0;" +
                GomuluVeriler +
                "SET FOREIGN_KEY_CHECKS = 1;" +
                "CREATE TABLE kurulum_surumu (surum INT NOT NULL);" +
                "INSERT INTO kurulum_surumu VALUES (" + VeriSurumu + ");").Execute();

            // Kaç kayıt yüklendiğini göster
            using (var komut = new MySqlCommand(
                "SELECT (SELECT COUNT(*) FROM film_arsivi.filmler), " +
                "(SELECT COUNT(*) FROM film_arsivi.kullanicilar)", baglanti))
            using (var okuyucu = komut.ExecuteReader())
            {
                okuyucu.Read();
                MessageBox.Show("Veriler yüklendi:\n" + okuyucu.GetInt64(0) + " film, " +
                    okuyucu.GetInt64(1) + " kullanıcı.", "Kurulum",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        // MySQL şifresini soran küçük pencere. Vazgeçilirse null döner.
        private static string SifreSor()
        {
            using (var form = new Form())
            {
                form.Text = "MySQL Şifresi";
                form.ClientSize = new Size(380, 175);
                form.StartPosition = FormStartPosition.CenterScreen;
                form.FormBorderStyle = FormBorderStyle.FixedDialog;
                form.MaximizeBox = false;
                form.MinimizeBox = false;
                form.Font = new Font("Segoe UI", 10);

                var lbl = new Label
                {
                    Text = "Bu bilgisayardaki MySQL root şifresini girin.\n(Bir kez girmeniz yeterli, program hatırlar.)",
                    Location = new Point(20, 15),
                    Size = new Size(340, 45)
                };
                var txt = new TextBox { Location = new Point(20, 70), Width = 340, UseSystemPasswordChar = true };
                var btnTamam = new Button { Text = "Bağlan", Location = new Point(150, 120), Size = new Size(100, 36), DialogResult = DialogResult.OK };
                var btnIptal = new Button { Text = "İptal", Location = new Point(260, 120), Size = new Size(100, 36), DialogResult = DialogResult.Cancel };

                form.Controls.AddRange(new Control[] { lbl, txt, btnTamam, btnIptal });
                form.AcceptButton = btnTamam;
                form.CancelButton = btnIptal;
                Tema.Uygula(form);

                return form.ShowDialog() == DialogResult.OK ? txt.Text : null;
            }
        }

        // Projenin verileri (tablolar, 19 film, kullanıcılar, puanlar, listeler, yorumlar).
        // Veritabanından mysqldump ile alınıp programa gömülmüştür.
        private const string GomuluVeriler = @"
DROP TABLE IF EXISTS `film_turleri`;

CREATE TABLE `film_turleri` (
  `film_id` int NOT NULL,
  `tur_id` int NOT NULL,
  PRIMARY KEY (`film_id`,`tur_id`),
  KEY `tur_id` (`tur_id`),
  CONSTRAINT `film_turleri_ibfk_1` FOREIGN KEY (`film_id`) REFERENCES `filmler` (`id`) ON DELETE CASCADE,
  CONSTRAINT `film_turleri_ibfk_2` FOREIGN KEY (`tur_id`) REFERENCES `turler` (`id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_turkish_ci;

INSERT INTO `film_turleri` VALUES (7,1),(8,1),(11,1),(16,1),(17,1),(18,1),(19,1),(20,1),(21,1),(22,1),(23,1),(24,1),(25,1),(26,1),(27,1),(28,1),(8,2),(11,2),(12,2),(14,2),(15,2),(19,2),(20,2),(21,2),(22,2),(23,2),(24,2),(26,2),(27,2),(28,2),(8,3),(16,3),(17,3),(18,3),(27,3),(28,3),(7,4),(8,4),(7,5),(8,8),(8,9),(16,9),(11,15),(12,15),(14,15),(15,15),(17,15),(18,15),(19,15),(20,15),(21,15),(22,15),(23,15),(24,15),(25,15),(26,15),(27,15),(28,15);

DROP TABLE IF EXISTS `filmler`;

CREATE TABLE `filmler` (
  `id` int NOT NULL AUTO_INCREMENT,
  `tmdb_id` int DEFAULT NULL,
  `baslik` varchar(200) CHARACTER SET utf8mb4 COLLATE utf8mb4_turkish_ci NOT NULL,
  `yonetmen` varchar(100) CHARACTER SET utf8mb4 COLLATE utf8mb4_turkish_ci DEFAULT NULL,
  `yil` int DEFAULT NULL,
  `sure_dk` int DEFAULT NULL,
  `konu` text CHARACTER SET utf8mb4 COLLATE utf8mb4_turkish_ci,
  `afis_yolu` varchar(255) CHARACTER SET utf8mb4 COLLATE utf8mb4_turkish_ci DEFAULT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `tmdb_id` (`tmdb_id`)
) ENGINE=InnoDB AUTO_INCREMENT=29 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_turkish_ci;

INSERT INTO `filmler` VALUES (7,280180,'Sosyete Polisi: Axel F','Mark Molloy',2024,118,'Detroitli polis Axel Foley, Beverly Hills\'teki unutulmaz ilk vakasından kırk yıl sonra, en iyi yaptığı işe yani suçları çözmeye ve kargaşa çıkarmaya geri döner.','/terKRgrDtrD6N8jhC0PyguGAT1u.jpg'),(8,1094448,'Tatlı İlaçlar Tüm Yıldızları İyileştir F','田中裕太',2023,73,'Pretty Cure All Stars F, bir Japon süper kahraman anime filmidir ve Pretty Cure serisinin bir parçasıdır.','/lIw2vkZJllnKvp9xuqZI1BaSVqK.jpg'),(11,1003596,'Avengers: Doomsday','Joe Russo',2026,151,'Thunderbolts* (2025) filmindeki olaylardan 14 ay sonra Yenilmezler, Wakandalılar, Fantastik Dörtlü, Yeni Yenilmezler ve orijinal X-Men,  3 farklı evrenden gelen sevilen kahramanlar, ölümcül bir çarpışma rotasına girer ve şimdiye kadar karşılaştıkları hiçbir şeye benzemeyen varoluşsal bir tehditle karşı karşıya kalarak Dr. Doom\'a karşı birleşirler.','/6G1pDOTBl1xN9YbYiZ3mlOZrGWQ.jpg'),(12,438631,'Dune: Çöl Gezegeni','Deni Vilenüv',2021,155,'Paul Atreides, kavrayışının ötesinde büyük bir kaderle dünyaya gelmiş zeki ve yetenekli bir gençtir. Paul, ailesinin ve halkının geleceğini güvence altına almak için evrendeki en tehlikeli gezegene gitmek zorunda kalır. İnsanlığın en büyük potansiyelini açığa çıkarma gücüne sahip, var olan en değerli maddenin tek kaynağı olan gezegenin üzerinde kötü niyetli güçler çatışmaya tutuşurken, yalnızca korkularını yenebilenler hayatta kalabilecektir.','/roeYIqWHyVHcjWDk6SOaepNEk0y.jpg'),(14,1170608,'Dune: Çöl Gezegeni - Bölüm Üç','Deni Vilenüv',2026,150,'Artık acımasız bir İmparator olan Paul; eski müttefikler geri dönerken, dehşet verici yeni tehditler belirirken ve ihanet her gölgede pusuya yatarken saltanatının getirdiği sonuçlarla yüzleşmek zorundadır. İmparatorluğun çöküşüne dair görülerle ve uzun süredir ayrı düştüğü aşkının yeniden belirmesiyle sarsılırken, merkezinde Chani\'nin yer aldığı, yavaş yavaş çözülen devasa bir komplonun içine çekilir. İsyan kazanları kaynarken ve düşmanlar çemberi daraltırken, gücün gerçek bedeliyle ve en çok sevdiklerinin kaderiyle hesaplaşmalıdır.','/sfAtwC0GSdcwVnstu62Mv3n0lbh.jpg'),(15,693134,'Dune: Çöl Gezegeni - Bölüm İki','Deni Vilenüv',2024,165,'Paul, Harkonnen ailesinin saldırısından kurtulduktan sonra Fremenler ile birlikte yaşamaya başlar. Fremenler\'in yardımı ile, Arrakis\'in kontrolüne yeniden sahip olmak ve evrenin kaderini değiştirmek için mücadele eder. Fremenler, Paul\'un liderliğinde Arrakis gezegenini özgürleştireceklerine ve galakside eşitlik ile adaleti sağlayacaklarına inanırlar.','/tihf8Trht9zP3scmUQfvGlAY9FU.jpg'),(16,28609,'Dragon Ball Z: Dead Zone','西尾大介',1989,41,'Garlic Jr., ölümsüzlüğü dilemek ve babasının intikamını almak için ejderha toplarını toplar ve bu süreçte Goku\'nun oğlu Gohan\'ı kaçırır. Goku, Kami, Piccolo ve Krillin, Gohan\'ı kurtarmak ve dünyayı ölü bir bölgeye sürüklenmekten kurtarmak için birleşir.','/9uRHXVUBLidWIBRpZQp4Ra14qzp.jpg'),(17,303857,'Dragon Ball Z Resurrection','Tadayoshi Yamamuro',2015,93,'Bir huzurlu bir gün yeryüzünde, Frieza ordusunun iki kalıntıları Şerbet ve Tagoma Frieza Canlandırıcı amacıyla Ejderha Toplar arıyor geliyor atadı. Onlar, Frieza Başarılı ve daha sonra Saiyans intikam istiyor.','/ySHbvH5BjIqqEPbPF7CfyTnQV5c.jpg'),(18,126963,'Dragon Ball Z: Tanrıların Savaşı','細田雅弘',2013,85,'Majin Buu ile olan son savaşın ardından galaksinin bir kısmı harap olur ve savaşın etkileri yıkım tanrısı Bills’i uzun uykusundan uyandırır. Bills evrendeki dengeyi korumak amacıyla yıkım yapan bir savaşçıdır. Uykusundan uyandığında kendisinden sonraki en büyük yıkımcı Frieza’nın bir Saiyan tarafından yenildiğini öğrenir. Bu durum ilgisini çektiği için dünyaya yönelerek Son Goku’ya meydan okuyacaktır.','/cN3i3wmGzhYag7pRglBn2cSGOeW.jpg'),(19,1417668,'Star Wars: Starfighter','Shawn Levy',2027,NULL,'Alaycı bir haydut gizemli geçmişi karşısına çıktığında, galaksinin dört bir yanına uzanan ve onu kaderiyle çarpışma rotasına sokan tehlikeli bir maceraya savrulur.','/rUK3Q0MvGoUHmqh2ARsmyEWJGZZ.jpg'),(20,181808,'Star Wars: Son Jedi','Rian Johnson',2017,145,'Rey, yeni keşfettiği yeteneklerini, yeteneklerinin fazla güçlü olmasından rahatsız olan Luke Skywalker\'ın rehberliğinde geliştirir.','/xen8Co12JmW5Qi5gkjjtUhP5gw8.jpg'),(21,181812,'Star Wars: Skywalker\'ın Yükselişi','J.J. Abrams',2019,136,'Star Wars: Skywalker\'ın Yükselişi ile izleyiciler uzak, çok uzak bir galakside destansı bir yolculuğa çıkarmak için bir kez daha güçlerini birleştiriyor. Çığır açan Skywalker destanının merakla beklenen ve yeni efsanelerin doğacağı sonunu ve yaşanacak son özgürlük savaşını izleyin.','/e1YcZy8HMEn4fNGf18losEWblCl.jpg'),(22,330459,'Rogue One: Bir Star Wars Hikayesi','Gareth Edwards',2016,134,'Lucasfilm\'den Star Wars bağımsız filmlerinin ilki geliyor. Rogue One: Bir Star Wars Hikayesi, destansı bir macera sunuyor. Savaş zamanında, bir grup alışılmadık kahraman İmparatorluğun son kitle imha silahı Ölüm Yıldızı\'nın planlarını çalmak için bir araya gelir. Star Wars tarihindeki bu önemli olay, sıradışı şeyler yapmayı seçen sıradan insanları bir araya getirir ve bunu yaparken kendilerinden daha büyük bir şeyin parçası olurlar.','/6HVSgUw3QkJH1WpwANqHWdzQ0yG.jpg'),(23,11,'Yıldız Savaşları: Yeni Umut','George Lucas',1977,125,'Yıldız Savaşları: Yeni Umut\'ta Luke Skywalker, galaksiyi değiştirecek bir yolculuğa çıkar. Luke, İmparatorluğun kuruluşundan 19 yıl sonra çöl gezegen Tatooine\'de yıllardır tek başına yaşayan Obi-Wan Kenobi ile karşılaşınca Asiler İttifakı mücadelesinin içine çekilir. Obi-Wan, Luke\'u Jedi olarak eğitmeye başlarken Luke da güzel Asi Prenses Leia\'yı Darth Vader ve kötü İmparatorluğun pençesinden kurtarmak için Obi-Wan ile zorlu bir göreve girişir.','/fT9pEpt2pd0m7ZC0shQo08E77xI.jpg'),(24,969681,'Örümcek-Adam: Yepyeni Bir Gün','Destin Daniel Cretton',2026,145,'Artık onu hatırlamayan bir dünyada tam zamanlı olarak Örümcek Adamlık yapmak ve eski arkadaşlarının hayatlarına o olmadan devam ettiklerini görmenin yarattığı baskı, Peter Parker\'da kontrol edemeyeceği bir değişimi tetikler. Ancak bu değişim; şehre ve sevdiklerine yönelik olan yeni bir tehdidi, yani kimsenin göremediği güçlü bir düşmanı durdurabilecek tek şey de olabilir.','/9r8kzuHQ4m9vvoyJO3fVH5nj8yC.jpg'),(25,557,'Örümcek Adam','Sam Raimi',2002,121,'Sıradan bir lise öğrencisi olan Peter Parker\'ın hayatı bir gün bir örümcek tarafından ısırılmasıyla tamamen değişir. Çünkü bu örümcek sıradan bir örümcek değildir, genetik olarak özelikle geliştirilmiş, bilimsel amaçlarla kullanılan bir denektir. Öte yandan olan olmuştur ve Parker\'da tuhaf değişiklikler başgöstermektedir.','/5FyIHcUTLFNSk4D5rfsGRTkSwie.jpg'),(26,429617,'Örümcek-Adam: Evden Uzakta','Jon Watts',2019,129,'Avengers: Endgame\'deki olayların ardından Peter Parker (Tom Holland), Spider-Man: Far From Home\'da geri döner. Dost canlısı mahallemiz Süper Kahraman, en iyi arkadaşları Ned, MJ ve çetenin geri kalanına bir Avrupa tatilinde katılmaya karar verir. Bununla birlikte, Peter\'ın süper kahramanları birkaç haftalığına geride bırakma planı, isteksizce Nick Fury\'ye (Samuel L. Jackson) birkaç temel yaratık saldırısının gizemini ortaya çıkarmasına yardım etmeyi kabul ettiğinde hızla rafa kaldırılır. Örümcek Adam ve Mysterio (Jake Gyllenhaal), kıtada ortaya çıkan tahribatla savaşmak için güçlerini birleştirir, ancak her şey göründüğü gibi değildir.','/4tRdNexuqCCVAlHdVyegWdDNZs2.jpg'),(27,569094,'Örümcek-Adam: Örümcek-Evrenine Geçiş','Kemp Powers',2023,140,'Spider-Man: Across the Spider-Verse, radyoaktif bir örümcek tarafından ısırılmasıyla bambaşka bir dünyaya adım atıp özel yeteneklerle donanan Miles Morales\'in maceralarını konu ediyor.','/2k49onFB4SnbMWgczIhf1JWl6Tr.jpg'),(28,324857,'Örümcek Adam: Örümcek Evreninde','Bob Persichetti',2018,117,'Brooklyn\'de yaşayan Miles Morales isimli siyahi bir gencin hikayesini izleyeceğimiz filmde, farklı bir evrende Spider-Man olmaya hazırlanan küçük bir çocuğun Peter Parker ile tanışması konu alınıyor.','/ii2MsmBmTL5kQuvBRCtKokUAF8v.jpg');

DROP TABLE IF EXISTS `izleme_listesi`;

CREATE TABLE `izleme_listesi` (
  `kullanici_id` int NOT NULL,
  `film_id` int NOT NULL,
  `durum` enum('izledim','izleyecegim') CHARACTER SET utf8mb4 COLLATE utf8mb4_turkish_ci NOT NULL,
  `eklenme_tarihi` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`kullanici_id`,`film_id`),
  KEY `film_id` (`film_id`),
  CONSTRAINT `izleme_listesi_ibfk_1` FOREIGN KEY (`kullanici_id`) REFERENCES `kullanicilar` (`id`) ON DELETE CASCADE,
  CONSTRAINT `izleme_listesi_ibfk_2` FOREIGN KEY (`film_id`) REFERENCES `filmler` (`id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_turkish_ci;

DROP TABLE IF EXISTS `kullanicilar`;

CREATE TABLE `kullanicilar` (
  `id` int NOT NULL AUTO_INCREMENT,
  `ad` varchar(50) CHARACTER SET utf8mb4 COLLATE utf8mb4_turkish_ci NOT NULL,
  `soyad` varchar(50) CHARACTER SET utf8mb4 COLLATE utf8mb4_turkish_ci NOT NULL,
  `eposta` varchar(100) CHARACTER SET utf8mb4 COLLATE utf8mb4_turkish_ci NOT NULL,
  `sifre_hash` char(64) CHARACTER SET utf8mb4 COLLATE utf8mb4_turkish_ci NOT NULL,
  `rol` enum('kullanici','yonetici') CHARACTER SET utf8mb4 COLLATE utf8mb4_turkish_ci NOT NULL DEFAULT 'kullanici',
  `kayit_tarihi` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`id`),
  UNIQUE KEY `eposta` (`eposta`)
) ENGINE=InnoDB AUTO_INCREMENT=6 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_turkish_ci;

INSERT INTO `kullanicilar` VALUES (1,'Yönetici','Hesabı','admin@filmarsivi.com','240be518fabd2724ddb6f04eeb1da5967448d7e831c08c8fa822809f74c720a9','yonetici','2026-12-02 01:19:28'),(2,'a','a','aa@filmarsivi.com','8d969eef6ecad3c29a3a629280e686cf0c3f5d5a86aff3ca12020c923adc6c92','kullanici','2026-12-02 01:56:28');

DROP TABLE IF EXISTS `puanlar`;

CREATE TABLE `puanlar` (
  `kullanici_id` int NOT NULL,
  `film_id` int NOT NULL,
  `puan` tinyint NOT NULL,
  PRIMARY KEY (`kullanici_id`,`film_id`),
  KEY `film_id` (`film_id`),
  CONSTRAINT `puanlar_ibfk_1` FOREIGN KEY (`kullanici_id`) REFERENCES `kullanicilar` (`id`) ON DELETE CASCADE,
  CONSTRAINT `puanlar_ibfk_2` FOREIGN KEY (`film_id`) REFERENCES `filmler` (`id`) ON DELETE CASCADE,
  CONSTRAINT `puanlar_chk_1` CHECK ((`puan` between 1 and 10))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_turkish_ci;

INSERT INTO `puanlar` VALUES (4,11,9);

DROP TABLE IF EXISTS `turler`;

CREATE TABLE `turler` (
  `id` int NOT NULL AUTO_INCREMENT,
  `ad` varchar(50) CHARACTER SET utf8mb4 COLLATE utf8mb4_turkish_ci NOT NULL,
  `tmdb_id` int DEFAULT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `ad` (`ad`),
  UNIQUE KEY `tmdb_id` (`tmdb_id`)
) ENGINE=InnoDB AUTO_INCREMENT=82 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_turkish_ci;

INSERT INTO `turler` VALUES (1,'Aksiyon',28),(2,'Macera',12),(3,'Animasyon',16),(4,'Komedi',35),(5,'Suç',80),(6,'Belgesel',99),(7,'Dram',18),(8,'Aile',10751),(9,'Fantastik',14),(10,'Tarih',36),(11,'Korku',27),(12,'Müzik',10402),(13,'Gizem',9648),(14,'Romantik',10749),(15,'Bilim Kurgu',878),(16,'Gerilim',53),(17,'Savaş',10752),(18,'Western',37);

DROP TABLE IF EXISTS `yorumlar`;

CREATE TABLE `yorumlar` (
  `id` int NOT NULL AUTO_INCREMENT,
  `kullanici_id` int NOT NULL,
  `film_id` int NOT NULL,
  `metin` varchar(1000) CHARACTER SET utf8mb4 COLLATE utf8mb4_turkish_ci NOT NULL,
  `tarih` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`id`),
  KEY `kullanici_id` (`kullanici_id`),
  KEY `film_id` (`film_id`),
  CONSTRAINT `yorumlar_ibfk_1` FOREIGN KEY (`kullanici_id`) REFERENCES `kullanicilar` (`id`) ON DELETE CASCADE,
  CONSTRAINT `yorumlar_ibfk_2` FOREIGN KEY (`film_id`) REFERENCES `filmler` (`id`) ON DELETE CASCADE
) ENGINE=InnoDB AUTO_INCREMENT=4 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_turkish_ci;

INSERT INTO `yorumlar` VALUES (2,1,15,'iyi','2026-12-02 15:48:45'),(3,4,11,'.','2026-12-02 15:49:38');

";
    }
}
