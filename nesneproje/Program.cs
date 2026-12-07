namespace nesneproje
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            // Ekran ölçeklendirmesi (%125 vb.) yüzünden yazýlarýn taþmamasý için
            Application.SetHighDpiMode(HighDpiMode.DpiUnaware);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // MySQL'e baðlan, veritabaný yoksa kur. Olmazsa program kapanýr.
            if (!FilmArsivi.Kurulum.Hazirla())
                return;

            Application.Run(new FilmArsivi.GirisForm());
        }
    }
}